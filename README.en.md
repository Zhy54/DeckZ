<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.2.1/DeckZ-1.0.2.1-x64.zip) · [Version history](changelog/README.md) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

DeckZ is a Windows desktop launcher independently maintained by Zhy54 for apps, folders and websites. Organise shortcuts in tabs or find them with search. For example, put your editor, terminal and project folder on one tab to open them in quick succession.

## Origins

Zhy54 maintains DeckZ as an independent MIT-licensed project derived from [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS). The grid, search and groups come from Apollo199999999’s [LauncherX](https://github.com/Apollo199999999/LauncherX). Coloured tabs and language switching come from SIRIZ’s [SLauncher](https://github.com/siriz/SLauncher).

## Features

### Organising and launching

- Left-click the tray icon to open DeckZ or right-click for the classic text-only menu. The tooltip shows the app name.
- The window title defaults to DeckZ. In Settings, use the window title suffix under Layout and appearance to add your own text. Apply a blank value to clear it.

- Turn the wheel to move one screen at a time within a tab, or click a page number at the top. Pages wrap in either direction. Multi-row tabs use equal widths and spacing, align across rows, and leave empty slots at the end of shorter rows. Long titles are shortened.
- Right-click a tab to lock it against moves and deletions while keeping its items available for launching and editing. Tab reordering pauses while any tab is locked.

- Use the layout button on the right of the tab bar to switch between a scrolling strip and multiple rows. Tabs wrap to fit the window. The active row moves next to the content without changing the saved tab order. You can also switch in Settings. DeckZ remembers your choice.
- Use coloured tabs to separate activities and drag related items together to group them. Hover over an item to see its description or, if blank, its link. The resizable editor wraps long links and launch arguments.
- Choose whether to minimise after launching an item and whether to keep a taskbar button when closing the window. Middle-click an item to reverse the minimise setting for one launch, or choose the corresponding action from its context menu.
- Click the title bar pin to keep DeckZ on top. A filled grey pin means it is active. Launching DeckZ again brings back the existing window. Settings opens on the same monitor as the launcher.

### Window sizes

- Enable grid snapping in layout settings. Highlighted edges and a size indicator show when the window fits whole rows or columns. By default it snaps within 15% of a cell and releases beyond 30%.

**Save up to five sizes.** Resize the window in normal mode and click Save beside the zoom slider. DeckZ fills the first empty slot. Click a number to restore the width and height without changing the window position or icon scale.

- Hold a number for about 0.4 seconds and drag it to an empty slot to move it, or to another preset to swap them. Right-click to delete a preset. If all five slots are full, free one before saving.
- Right-click a number and choose **Lock preset** to prevent deletion or reordering.
- Click the padlock beside Save to lock the current window size. This disables resizing, maximising, fullscreen changes and switching presets. Click again to unlock.

### Grid and labels

- Use the sidebar to jump through one continuous settings page. Advanced settings group snap distances, tile width, label font and size, and icon cache controls. Backup actions appear when relevant and scrolling stops just below the last card.

Choose left alignment, centred alignment or fixed columns with balanced margins. Fixed columns keep the last row aligned with the rows above. As you resize the window, tiles can narrow slightly to fit another column. A small buffer keeps the column count steady when you reverse direction.

Set tile width from 80 to 240 (default 120), select a label font and choose a size from 10 to 24. Use the slider at the bottom to scale icons.

### Batch editing, themes and backups

- The batch toolbar wraps in narrow windows and the icon column shows both action labels in full.

- Right-click an empty area of the launcher or press **Ctrl+Shift+E**. Filter by tab or column, then press Enter to move down. Drag a column divider to resize or double-click it to fit the contents. The display name stays visible as you scroll right.
- Edit icons, paths, arguments, descriptions and groups. Save one row or press **Ctrl+S to save all drafts, including hidden rows**. You can still launch saved items while editing.
- Drop a tile on a tab to move it. Choose No color to remove the marker. Settings lets you edit light and dark palettes and exchange themes as JSON.
- Scheduled backups run weekly by default. DeckZ also backs up before the first batch save and before restoring. Each category keeps five unlocked copies by default. Manual backups start locked. After restoring, quit from the tray and reopen DeckZ.

## Setup and migration

**First launch.** Extract the entire ZIP and run the outer `DeckZ.exe` beside the `app` folder. Starting with Windows is opt-in.

**Upgrading.** Quit DeckZ from the system tray, extract the ZIP into a new folder and launch it. DeckZ reads your profile from `%LOCALAPPDATA%\DeckZ\UserCache`. Check shortcuts and startup settings if the executable path changes.

**Moving from SLauncher-ChS.** Export a `.slauncherbackup` and exit SLauncher-ChS. Import the trusted backup under Backup & Restore in DeckZ, then quit from the tray and restart. Import replaces the current profile and keeps the previous one in a sibling folder named `UserCache.previous-*`. External apps, shortcuts and icons must remain at their original paths. Use different global shortcuts if running both launchers.

**Website icons.** In Settings, select **Change folder** under Cache location. DeckZ copies icons into a dedicated `DeckZ.FaviconCache` subfolder and keeps the originals. You can restore the default location. Clearing the cache deletes top-level PNG files in the active cache folder, so keep other images elsewhere.

## Translation notes

Simplified Chinese and new English text were AI-assisted. Japanese and Korean retain upstream translations, with AI-translated additions and revisions pending native-speaker review. All four locales have 374 keys each. Key sets, format placeholders and file filters have been checked.

## Build

Use Windows x64, .NET 8 SDK, Windows SDK and Python 3.10+. Choose a new destination folder.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)
