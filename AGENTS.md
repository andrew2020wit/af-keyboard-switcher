# AGENTS.md

Instructions for AI coding agents working in this repository.

## Project

AF Keyboard Switcher — a Windows 11 tray application that fixes text typed in the wrong keyboard layout. Select the
text and press Ctrl+C+C (hold Ctrl, press C twice):

1. If the whole selected text equals a combination from the settings (`№№` → `##`), it is replaced and the keyboard
   layout stays the same. The new text is not selected, the caret stays after it.
2. Otherwise the text is retyped in the next keyboard layout (`Yfghbvth` → `Например`) and that layout is switched on.
3. The text retyped in another layout is selected again with the caret at its end, so the hotkey can be repeated for the
   third layout.

Nothing happens when no text is selected.

Repository: https://github.com/andrew2020wit/af-keyboard-switcher
License: MIT (`LICENSE`, also put in the release archive). Use only dependencies with compatible licenses.

## Behaviour rules

- The source layout is the current one. Characters that it cannot type are kept.
- A combination has to match the whole selected text; the case is significant.
- The clipboard gets back what it held before the first Ctrl+C.
- A read-only text stays in the clipboard, as after a usual Ctrl+C, and the layout is not switched.
- The time between the two presses of C is a setting, 500 ms by default.
- Only Windows 11 is supported. Do not add abstractions for other systems.
- Do not implement new features without the user's approval.

## Code layout

- `src/AfKeyboardSwitcher.Core` — logic without Windows API and UI: layout conversion, combinations, double press
  detection, the settings file. Everything that can be unit tested belongs here.
- `src/AfKeyboardSwitcher/Native` — Windows API (CsWin32, the functions are listed in `NativeMethods.txt`): keyboard
  hook, simulated input, clipboard, keyboard layouts.
- `src/AfKeyboardSwitcher/Switching` — `SwitchWindow` runs the whole replacement, `SwitchEngine` connects it with the
  hook.
- `src/AfKeyboardSwitcher/UI` — tray icon (Windows Forms), settings window (WPF), start with Windows.
- `tests/AfKeyboardSwitcher.Core.Tests` — xUnit tests of the core.
- `tests/AfKeyboardSwitcher.EndToEnd` — a program that presses real keys in its own window and checks the result.
- `scripts/package-windows.ps1` — the release archive; `.github/workflows` — CI and releases.

## How the Windows part works

- Three threads: the UI, the hook, the hidden `SwitchWindow`. Every key of the system waits for the hook callback, so
  nothing slow is allowed there.
- The first Ctrl+C always goes to the application. The second one is swallowed only when the clipboard has changed
  after the first; otherwise the application gets it too (console programs may wait for two of them).
- A changed clipboard sequence number means that there was a selection. Editors that copy the whole line without a
  selection are recognized by their clipboard formats (`IsWholeLineCopy`).
- The new text is put in the clipboard with delayed rendering: `WM_RENDERFORMAT` tells that it is being pasted, its
  absence tells that the text is read-only.
- The clipboard snapshot is taken by a timer after each change, later than the hotkey could come. Contents marked as
  private by password managers are never read into it.
- `GetKeyboardLayoutList` does not return the layouts in the order in which Windows switches them; `LayoutOrder`
  restores it from the registry.
- The pasted text is selected with Left and then Shift+Right, which leaves the caret at the end. It does not work in
  terminals.
- Windows does not let the application work in windows of programs run as administrator.

## Build and test

Requires the .NET 10 SDK.

- `dotnet build`
- `dotnet test`
- `dotnet publish src/AfKeyboardSwitcher -r win-x64 -o dist` — one self-contained executable.
- End-to-end test, after a change in `Native` or `Switching`: `dotnet run --project tests/AfKeyboardSwitcher.EndToEnd --
  <path of AfKeyboardSwitcher.exe>`. It needs the English, Russian and Ukrainian layouts and the default settings, and
  takes the keyboard focus for about a minute. Warn the user before running it.

Warnings are errors (`Directory.Build.props`). Run the tests after changing code; add tests for new core logic.

## Versioning and releases

- The version is `<Version>` in `Directory.Build.props`.
- After every code change, increment the build number (the last number of the version) in the same commit.
  Documentation, tests and workflows do not bump it.
- Each time the version changes, tell the user the new value in chat.
- Do not create tags by hand. When `master` is pushed with a version that has no tag yet, the Release workflow runs the
  tests, adds the tag `v<version>` to the pushed commit and publishes the archive in GitHub Releases. With a version
  that is already tagged it does nothing.

## Conventions

- Code, comments, documentation, UI strings and commit messages are in English.
- The documentation must not promise any warranty or guarantee from the developer (see the disclaimer in `README.md`):
  describe behaviour and goals, not guarantees.
- Never log or store the text the user selects or the contents of the clipboard.
- Commit logically complete changes. Do not credit an agent in commit messages.
- Never push and never suggest pushing; push only on an explicit request.
