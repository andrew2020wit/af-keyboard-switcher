# AGENTS.md

Instructions for AI coding agents working in this repository.

## Project

AF Keyboard Switcher — a Windows 11 tray application that fixes text typed in the wrong keyboard layout. Select the
text and press Ctrl+C+C (hold Ctrl, press C twice):

1. If the whole selected text equals a combination from the settings (`№№` → `##`), it is replaced and the keyboard
   layout stays the same.
2. Otherwise the text is retyped in the next keyboard layout (`Yfghbvth` → `Например`) and that layout is switched on.
3. The new text is selected again, so the hotkey can be repeated for the third layout.

Nothing happens when no text is selected.

## Behaviour rules

- The source layout is the current one. Characters that it cannot type are kept.
- A combination has to match the whole selected text; the case is significant.
- The clipboard gets back what it held before the first Ctrl+C.
- The time between the two presses of C is a setting, 500 ms by default.
- Only Windows 11 is supported. Do not add abstractions for other systems.
- Do not implement new features without the user's approval.

## Code layout

- `src/AfKeyboardSwitcher.Core` — logic without Windows API and UI: layout conversion, combinations, double press
  detection, the settings file. Everything that can be unit tested belongs here.
- `tests/AfKeyboardSwitcher.Core.Tests` — xUnit tests of the core.

## Build and test

Requires the .NET 10 SDK.

- `dotnet build`
- `dotnet test`

Warnings are errors (`Directory.Build.props`). Run the tests after changing code; add tests for new core logic.

## Conventions

- Code, comments, documentation, UI strings and commit messages are in English.
- Never log or store the text the user selects or the contents of the clipboard.
- Commit logically complete changes. Do not credit an agent in commit messages. Do not push.
