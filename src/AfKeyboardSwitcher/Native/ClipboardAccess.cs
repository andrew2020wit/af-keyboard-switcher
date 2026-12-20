using System.Text;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Memory;
using Windows.Win32.System.Ole;

namespace AfKeyboardSwitcher.Native;

/// <summary>A copy of the clipboard contents. No items mean that the clipboard was empty.</summary>
internal sealed record ClipboardSnapshot(IReadOnlyList<(uint Format, byte[] Data)> Items);

/// <summary>Reads and writes the clipboard. Has to be used on the thread of the owner window.</summary>
internal sealed class ClipboardAccess(HWND owner)
{
    private const int OpenAttempts = 20;
    private const int OpenRetryDelayMs = 10;
    private const int MaxSnapshotSize = 64 * 1024 * 1024;
    private const uint UnicodeText = (uint)CLIPBOARD_FORMAT.CF_UNICODETEXT;

    // Put by password managers, and by this application on everything it writes.
    private static readonly uint ExcludeFromMonitors = Register("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint IgnoreInViewers = Register("Clipboard Viewer Ignore");
    private static readonly uint IncludeInHistory = Register("CanIncludeInClipboardHistory");
    private static readonly uint UploadToCloud = Register("CanUploadToCloudClipboard");

    private static readonly uint ChromiumData = Register("Chromium Web Custom MIME Data Format");
    private static readonly uint VisualStudioLine = Register("MSDEVLineSelect");

    private static readonly HashSet<uint> BitmapFormats =
        [(uint)CLIPBOARD_FORMAT.CF_DIB, (uint)CLIPBOARD_FORMAT.CF_DIBV5];

    private static readonly HashSet<uint> SnapshotFormats =
    [
        UnicodeText,
        (uint)CLIPBOARD_FORMAT.CF_HDROP,
        .. BitmapFormats,
        Register("HTML Format"),
        Register("Rich Text Format"),
        Register("PNG"),
        Register("Csv"),
        Register("Preferred DropEffect"),
        ChromiumData,
    ];

    public static uint SequenceNumber => PInvoke.GetClipboardSequenceNumber();

    public static ClipboardSnapshot CreateTextSnapshot(string text) => new([(UnicodeText, EncodeText(text))]);

    /// <summary>
    /// Returns the copied text. Returns null when there is none, or when an editor copied the whole line because
    /// nothing was selected.
    /// </summary>
    public string? ReadSelectedText() =>
        Read(() => IsWholeLineCopy() || ReadData(UnicodeText) is not { } data ? null : DecodeText(data));

    /// <summary>
    /// Copies the contents in the common formats. Returns null when the contents are marked as private, are too
    /// large or have no known format.
    /// </summary>
    public ClipboardSnapshot? Capture() => Read(CaptureOpened);

    public bool Restore(ClipboardSnapshot snapshot) => Write(() =>
    {
        foreach (var (format, data) in snapshot.Items)
        {
            WriteData(format, data);
        }
    });

    /// <summary>
    /// Offers a text without providing it: the owner window gets WM_RENDERFORMAT when another application asks for
    /// the text. This is how we know that it has been pasted.
    /// </summary>
    public bool OfferText() => Write(() => PInvoke.SetClipboardData(UnicodeText, default(HANDLE)));

    /// <summary>Provides the offered text. Only for the handler of WM_RENDERFORMAT.</summary>
    public static void RenderText(string text) => WriteData(UnicodeText, EncodeText(text));

    private static uint Register(string name) => PInvoke.RegisterClipboardFormat(name);

    private bool TryOpen()
    {
        for (var attempt = 0; attempt < OpenAttempts; attempt++)
        {
            if (PInvoke.OpenClipboard(owner))
            {
                return true;
            }

            Thread.Sleep(OpenRetryDelayMs);
        }

        return false;
    }

    private T? Read<T>(Func<T?> read)
        where T : class
    {
        if (!TryOpen())
        {
            return null;
        }

        try
        {
            return read();
        }
        finally
        {
            PInvoke.CloseClipboard();
        }
    }

    private bool Write(Action writeItems)
    {
        if (!TryOpen())
        {
            return false;
        }

        try
        {
            if (!PInvoke.EmptyClipboard())
            {
                return false;
            }

            byte[] no = [0, 0, 0, 0];
            WriteData(ExcludeFromMonitors, no);
            WriteData(IncludeInHistory, no);
            WriteData(UploadToCloud, no);
            writeItems();
            return true;
        }
        finally
        {
            PInvoke.CloseClipboard();
        }
    }

    private static ClipboardSnapshot? CaptureOpened()
    {
        if (PInvoke.IsClipboardFormatAvailable(ExcludeFromMonitors) ||
            PInvoke.IsClipboardFormatAvailable(IgnoreInViewers))
        {
            return null;
        }

        var items = new List<(uint Format, byte[] Data)>();
        var size = 0L;
        var hasBitmap = false;
        var isEmpty = true;

        for (var format = PInvoke.EnumClipboardFormats(0); format != 0; format = PInvoke.EnumClipboardFormats(format))
        {
            isEmpty = false;

            // Windows makes one bitmap format from the other, the first one is the original.
            if (!SnapshotFormats.Contains(format) || (hasBitmap && BitmapFormats.Contains(format)) ||
                ReadData(format) is not { } data)
            {
                continue;
            }

            size += data.Length;

            if (size > MaxSnapshotSize)
            {
                return null;
            }

            hasBitmap |= BitmapFormats.Contains(format);
            items.Add((format, data));
        }

        return isEmpty || items.Count > 0 ? new ClipboardSnapshot(items) : null;
    }

    /// <summary>VS Code and the editors based on it describe the copied text in JSON in the Chromium format.</summary>
    private static bool IsWholeLineCopy() =>
        PInvoke.IsClipboardFormatAvailable(VisualStudioLine) ||
        (ReadData(ChromiumData) is { } data &&
            data.AsSpan().IndexOf(Encoding.Unicode.GetBytes("\"isFromEmptySelection\":true")) >= 0);

    private static byte[] EncodeText(string text) => Encoding.Unicode.GetBytes(text + '\0');

    private static string DecodeText(byte[] data)
    {
        var text = Encoding.Unicode.GetString(data);
        var end = text.IndexOf('\0');
        return end < 0 ? text : text[..end];
    }

    private static unsafe byte[]? ReadData(uint format)
    {
        if (!PInvoke.IsClipboardFormatAvailable(format))
        {
            return null;
        }

        var memory = (HGLOBAL)(nint)PInvoke.GetClipboardData(format);
        var pointer = memory.IsNull ? null : PInvoke.GlobalLock(memory);

        if (pointer is null)
        {
            return null;
        }

        try
        {
            var size = PInvoke.GlobalSize(memory);
            return size > MaxSnapshotSize ? null : new ReadOnlySpan<byte>(pointer, (int)size).ToArray();
        }
        finally
        {
            PInvoke.GlobalUnlock(memory);
        }
    }

    private static unsafe void WriteData(uint format, byte[] data)
    {
        var memory = PInvoke.GlobalAlloc(GLOBAL_ALLOC_FLAGS.GMEM_MOVEABLE, (nuint)data.Length);

        if (memory.IsNull)
        {
            return;
        }

        data.CopyTo(new Span<byte>(PInvoke.GlobalLock(memory), data.Length));
        PInvoke.GlobalUnlock(memory);

        // The clipboard owns the memory unless the call fails.
        if (PInvoke.SetClipboardData(format, (HANDLE)(nint)memory).IsNull)
        {
            PInvoke.GlobalFree(memory);
        }
    }
}
