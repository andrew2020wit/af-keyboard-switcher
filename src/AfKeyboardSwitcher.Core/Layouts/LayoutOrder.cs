using System.Globalization;

namespace AfKeyboardSwitcher.Core.Layouts;

/// <summary>
/// The order in which Windows cycles through the keyboard layouts. <c>GetKeyboardLayoutList</c> returns them in
/// another order, so it is restored from the registry values under <c>HKCU\Keyboard Layout</c>.
/// </summary>
public static class LayoutOrder
{
    /// <summary>Finds the handle (its low 32 bits) that Windows gives to a layout from the Preload key.</summary>
    /// <param name="preloadId">A value of the Preload key, such as <c>00000422</c>.</param>
    /// <param name="substituteId">The layout that replaces it according to the Substitutes key, if any.</param>
    /// <param name="getVariantId">Returns the "Layout Id" of a layout variant, or null for a main layout.</param>
    public static uint? GetHandle(string preloadId, string? substituteId, Func<string, string?> getVariantId)
    {
        var layoutId = substituteId ?? preloadId;

        if (!TryParse(preloadId, out var preload) || !TryParse(layoutId, out var layout))
        {
            return null;
        }

        // Input method editors use their identifier as the handle.
        if (layout >> 28 == 0xE)
        {
            return layout;
        }

        var language = preload & 0xFFFF;
        var device = TryParse(getVariantId(layoutId), out var variant) ? 0xF000 | variant : layout & 0xFFFF;
        return (device << 16) | language;
    }

    /// <summary>Sorts the handles by the preferred order; the ones missing there go last.</summary>
    public static IReadOnlyList<uint> Sort(IEnumerable<uint> handles, IReadOnlyList<uint> preferred)
    {
        var rest = handles.ToList();
        var known = preferred.Distinct().Where(rest.Remove).ToList();
        return [.. known, .. rest];
    }

    private static bool TryParse(string? value, out uint result) =>
        uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);
}
