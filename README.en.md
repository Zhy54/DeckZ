<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ 1.0.0.0

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.0/DeckZ-1.0.0.0-x64.zip) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

A Windows launcher maintained by Zhy54. Pin the window, open several apps in a row and unpin it when you are done.

## Origins

[LauncherX](https://github.com/Apollo199999999/LauncherX) by Apollo199999999 provides the grid, search and groups. The direct upstream, [SLauncher](https://github.com/siriz/SLauncher) by SIRIZ, added coloured tabs and language switching. DeckZ continues my SLauncher-ChS branch as a separate MIT project.

## Added in DeckZ

- Choose independently whether to minimise after launch and keep a taskbar button on close. Middle-click reverses the launch preference once. The context menu describes the alternative.
- A filled grey pin beside Minimise means always on top. The setting persists. Starting with Windows is opt-in.
- Keep left and centre alignment or fit whole columns with equal side margins. Adjust tile width (80–240, default 120), label font and size (10–24).
- Add an optional tooltip description. Blank descriptions fall back to the link. Resize the editor to review wrapped links and launch arguments.
- A second launch recalls the existing window.

## Setup and migration

Extract the entire ZIP and run the outer `DeckZ.exe` beside `app`. Data lives in `%LOCALAPPDATA%\DeckZ\UserCache`. Export a `.slauncherbackup` from SLauncher-ChS, exit it, import your trusted backup in DeckZ settings and fully restart DeckZ. Import replaces the profile and keeps the old folder as `UserCache.previous-*`. External paths must remain valid. Assign distinct global shortcuts if running both launchers.

## Translation notes

Simplified Chinese and new English text were AI-assisted. Japanese and Korean retain upstream translations, with AI-translated additions and revisions pending native-speaker review. All four locales have 194 keys each. Key sets, format placeholders and file filters have been checked.

## Build

Use Windows x64, .NET 8 SDK, Windows SDK and Python 3.10+. Choose a new destination folder.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)
