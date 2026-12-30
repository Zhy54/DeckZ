<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.2.4/DeckZ-1.0.2.4-x64.zip) · [Release notes](https://github.com/Zhy54/DeckZ/releases/tag/v1.0.2.4) · [Version history](changelog/README.md)

DeckZ is a Windows launcher for apps, files, folders, and websites. Organise shortcuts in colour-coded tabs and groups, or find them with search. Use an icon grid, an adaptive multi-column list or free placement.

![DeckZ Home with a search box, colour-coded tabs and a grid of apps, files, folders and websites](docs/images/home-en-US.png)

This sample Home tab keeps the Projects folder, a weekly plan and GitHub alongside the apps you use every day.

We recommend pairing DeckZ with [Window Shelf 1.1.4](https://github.com/Zhy54/window-shelf) so a left-click on the shelf’s Start button opens Home and a right-click opens the enabled Win+X tab.

Run as a standard user. Keep all three `.flag` files and the `app` folder next to the outer `DeckZ.exe`. Select that launcher under **Settings → Desktop** in Window Shelf and choose each button action separately.

## Search and zoom

Type `vivaldi` on Home to find Vivaldi in another tab or group. Search ignores case and checks names, descriptions, URLs, paths, arguments, groups and tab names. Use a regular expression such as `/^viv.*di$/` to narrow the results.

The search box fits the space left by the title bar buttons. In a narrow window, select the search icon to open a separate page. Each result shows its tab. Press Enter to launch or Esc to return. Add files, folders and websites at the bottom left. Enter `1.25` or `125%` at the bottom right to change the zoom.

## Tabs, Home and free placement

- Right-click a tab to close it without losing its contents. Use Directory to jump to a tab or reopen it. Restore a hidden Directory in Settings. Deleting a regular tab requires confirmation.
- Choose **Set as home** on a regular tab. Home defaults to the first visible regular tab, then Directory or the recovery controls. Pick a built-in badge or import an image. Hiding the badge preserves your choice.
- Select **Free placement** and drag icons or groups into empty space. Positions survive view changes. Right-click the background to repack this tab. Switch to grid or list to group items by dragging.

## Get started

Extract the entire Windows x64 ZIP and run the outer `DeckZ.exe`. Keep the adjacent `app` folder with it. Open DeckZ from the system tray or configure a global shortcut in Settings. To upgrade, exit through the tray first. The default profile lives in `%LOCALAPPDATA%\DeckZ\UserCache`. If you move the program, check shortcuts and the startup entry. For a bound profile, preserve the configured path or export your settings first.

## Organise and launch

- **Tabs and views** — Choose an icon grid or a list in **Settings → Tab views**. Set the list column width, alignment, font, text size, and icon size. The number of columns follows the window width. Enable per-tab settings under **Advanced settings** to customise each tab.
- **Window sizing** — Snap the window to whole rows and columns. Save up to five window sizes and lock the current size when needed.
- **Launch behaviour** — Choose whether DeckZ hides after opening an item. Set a global preference, a per-tab override, or an exception for an individual item.
- **Batch editing** — Press **Ctrl+Shift+E** or open the editor from Settings. Filter entries and edit icons, paths, arguments, and descriptions. **Ctrl+S** saves all drafts, including filtered items.

## Windows shortcuts

![The Win+X tab shows Windows tools including Task Manager, Terminal and Device Manager in three columns](docs/images/winx-en-US.png)

Enable the **Win+X** tab in Settings for built-in links to Task Scheduler, Device Manager, Disk Management, Terminal, and other Windows tools. The tab can be reordered, edited, or hidden, and its shortcut can be changed in Settings. New profiles use Win+Alt+Z for DeckZ, Win+Alt+X for the enabled Win+X tab and Win+Alt+S for Windows Search. Recover removed entries in Settings. Resetting the preset list restores its default order and keeps entries you added at the end.

The window also offers account, Windows Settings, system search, and power buttons. Toggle them individually under Advanced settings. Set a custom name or picture under Layout and appearance, or use the Windows account details.

## Backups and migration

Use **Backup and restore** to manage scheduled and manual backups, lock a version, or import and export `.slauncherbackup` files. To migrate from SLauncher-ChS, export there and import in DeckZ. Exit from the tray and reopen DeckZ after restoring. External files and programs must remain available at their configured paths.

## Build from source

Use Windows x64, the .NET 8 SDK, the Windows SDK, and Python 3.10+. Choose a new output directory for packaging.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

DeckZ is maintained by Zhy54 and is derived from SLauncher-ChS. Added translations were AI-assisted. Corrections are welcome.

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** → [Tabbed Start](https://github.com/Zhy54/Tabbed.Start)
