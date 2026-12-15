<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.1.1/DeckZ-1.0.1.1-x64.zip) · [版本历史](changelog/README.md) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

DeckZ 是一款 Windows 桌面启动器。你可以把常用程序、文件夹和网站按标签页整理，也可以直接搜索。比如，把编辑器、终端和项目目录放在同一页，工作时就能连续打开它们。

## 项目来源

DeckZ 由 Zhy54 维护，从 [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) 独立发展而来，沿用 MIT 许可证。应用网格、搜索和分组源自 Apollo199999999 的 [LauncherX](https://github.com/Apollo199999999/LauncherX)，彩色标签页和语言切换来自 SIRIZ 的 [SLauncher](https://github.com/siriz/SLauncher)。

## 主要特性

### 整理和启动

- 点击标签栏右侧的布局按钮，可在单行滚动和多行平铺之间切换。多行模式按窗口宽度自动换行，选中标签所在行贴近内容区，原有标签顺序保持不变。设置中也能切换，重启后保留选择。
- 用彩色标签页区分用途，把相关项目拖到一起，建成一个组。鼠标悬停时显示项目描述，没填描述时显示链接。编辑窗口可以调整大小，长链接和启动参数会自动换行。
- 可以分别设置启动项目后是否最小化、关闭主窗口后是否保留任务栏按钮。例如，平时打开应用后会自动最小化 DeckZ，想让它这次留在屏幕上，可以用鼠标中键打开应用，也可以从右键菜单选择。
- 点标题栏的图钉让窗口保持置顶。灰色实心针头表示已置顶。再次启动 DeckZ 会唤回已有窗口。使用多台显示器时，设置窗口在主窗口所在的屏幕打开。

### 窗口尺寸

DeckZ 最多可以保存**五套窗口尺寸**。将窗口调到合适的大小后，点击底部缩放条旁的保存按钮，尺寸会存入第一个空位。点击编号即可恢复对应的宽高，窗口位置和图标缩放保持不变。

- 长按编号约 0.4 秒，拖到空位可移动，拖到另一个编号可交换。右键点击编号可以删除预设。五格已满时，先删除一套再保存。
- 要防止误删或换位，右键点击编号，选择“锁定预设”。
- 要固定当前窗口大小，点击保存按钮左侧的锁。锁定期间无法拖动边框调整大小、最大化、切换全屏或应用其他预设。再次点击即可解锁。

### 网格和文字

网格支持左对齐、居中和固定列（等边距）。固定列根据窗口宽度决定每行能放几个项目，最后一行即使没排满，也会与上面的列对齐。拖动窗口边缘时，卡片可以略微收窄以容纳下一列。反向拖动时会留出少量缓冲，避免列数反复跳动。

单元格宽度可调至 80–240，默认 120。项目名称可选字体，字号范围为 10–24。底部滑块用于调整图标缩放。

### 批量编辑、配色与备份

- 在主页空白处右键选择“编辑模式”，或按 **Ctrl+Shift+E**。表头可多选标签、按列筛选，按 Enter 编辑下一行。拖动列分隔线调整宽度，双击自动适应内容。向右滚动时显示文本列会停在左侧。
- 修改图标、路径、参数、描述或分组后，可单独保存一行。**Ctrl+S 会保存所有草稿，包括筛选隐藏的项目**。批量编辑期间仍可从主窗口启动已保存的应用。
- 拖动图标到标签页标题即可移动项目。标签颜色菜单新增“无颜色”。在设置中可以分别编辑浅色和深色主题，导入或导出 JSON。
- 设置中可管理定期、编辑前和恢复前的备份。默认每周自动备份一次，每类保留最近五份未锁定备份。手动备份默认锁定。恢复后从托盘退出并重开 DeckZ。

## 使用与迁移

**首次使用**　完整解压 ZIP，运行外层的 `DeckZ.exe`，保留与它同级的 `app` 文件夹。开机自启默认关闭，可在设置中开启。

**更换版本**　从系统托盘退出 DeckZ，将下载的 ZIP 解压到新目录再启动。DeckZ 会读取 `%LOCALAPPDATA%\DeckZ\UserCache` 中的配置。如果程序路径有变，请检查快捷方式和开机启动设置。

**从 SLauncher-ChS 迁移**　先在原程序中导出 `.slauncherbackup`，再退出原程序。在 DeckZ 的“备份与恢复”中导入可信备份，从托盘退出并重开。导入会替换当前配置，上一份保存在同级的 `UserCache.previous-*` 文件夹。外部程序、快捷方式和图标仍需在原路径可用。两个启动器同时运行时，请使用不同的全局快捷键。

**网站图标缓存**　在设置的“缓存位置”中点击“修改文件夹”。DeckZ 会在所选文件夹下创建 `DeckZ.FaviconCache`，复制已有图标并保留原件。可以随时恢复默认位置。清空缓存会删除当前专用目录顶层的 PNG 文件，请勿在其中存放其他图片。

## 翻译说明

简体中文和本分支新增的英文文案使用了 AI 辅助。日语、韩语沿用上游已有翻译，新增及调整的条目由 AI 翻译，尚未经母语者全面校对。四种语言各有 344 个资源键，已核对键名、格式占位符和文件筛选规则。欢迎提交带界面位置和建议译文的反馈。

## 从源码构建

Windows x64、.NET 8 SDK、Windows SDK 和 Python 3.10+。打包目标目录须尚未创建。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)
