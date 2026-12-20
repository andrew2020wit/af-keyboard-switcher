# AF Keyboard Switcher

A small Windows 11 application that fixes text typed in the wrong keyboard layout.

## Download

Builds are published in [Releases](https://github.com/andrew2020wit/af-keyboard-switcher/releases). They are portable:
unpack the archive and run `AfKeyboardSwitcher.exe`.

## Usage

Select the text and press **Ctrl+C+C**: hold Ctrl and press C twice.

- `Yfghbvth` becomes `Например`, and the next keyboard layout is switched on.
- The new text stays selected. Press Ctrl+C+C again to try the next layout.
- Nothing happens when no text is selected.
- The clipboard gets back its previous contents.

All layouts installed in Windows are supported, in the order in which Windows switches them.

### Combinations

A combination is replaced without switching the layout, when it is the whole selected text: `№№` → `##`, `=Ю` → `=>`.
Edit the list in the settings: double-click the tray icon, or start the application once more.

The settings are kept in `%APPDATA%\af-keyboard-switcher\settings.json`.

## Limitations

- It does not work in windows of programs run as administrator, unless the application is run as administrator too.
- Terminals do not let the pasted text be selected again.
- Some editors copy the whole line when nothing is selected. VS Code and Visual Studio are recognized, in others the
  line may be converted.
- A text longer than 4000 characters is converted, but not selected again.
- Formatting of the selected text is lost.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet test
dotnet publish src/AfKeyboardSwitcher -r win-x64 -o dist
```

The result is `dist/AfKeyboardSwitcher.exe`, it needs no installed .NET.

Release: change `<Version>` in `Directory.Build.props`. When the new version is pushed to `master`, GitHub Actions runs
the tests, adds the tag `v<version>` and publishes the build in GitHub Releases.

## License

[MIT](LICENSE)
