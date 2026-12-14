<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ 1.0.0.1

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.1/DeckZ-1.0.0.1-x64.zip) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

DeckZ 是 Zhy54 维护的 Windows 桌面启动器。把常用程序、文件夹和网站放在一起，按标签页整理。比如一次要打开编辑器、浏览器和终端，可以先点标题栏的图钉，再逐个启动。

## 1.0.0.1 更新

常在小窗口和大窗口之间切换？先调好窗口大小，点击缩放条左侧的保存按钮。再调一次大小，保存到下一格。以后点编号就能切换，窗口位置和图标缩放保持不变。

- **五套窗口尺寸**。保存时自动填入第一个空位。长按编号约 0.4 秒，拖到空位即可移动，拖到另一个编号即可交换。右键可删除或锁定预设。五格已满时请先腾出一格。
- **两种锁定**。锁定预设可以防止误删或换位。保存按钮左侧的锁用于固定当前窗口大小，同时禁用最大化、全屏切换和尺寸切换。解锁后即可重新调整。
- **固定列**。窗口两边不再预留过多空白。临近换列时允许略微收窄卡片，反向拖动时留出少量缓冲，减少列数来回跳动。
- **多屏与显示**。设置跟随主窗口所在屏幕打开。修复深色模式下未选中标签难以辨认的问题，调整设置页边距和下拉框宽度，统一三个添加按钮的样式，关于页使用矢量图标。
- **网站图标缓存**。在设置的“缓存位置”中选择“修改文件夹”。DeckZ 会在所选目录下创建专用的 `DeckZ.FaviconCache`，复制已有图标并保留原件。可恢复默认位置。清空缓存会删除当前专用目录顶层的 PNG，请勿在其中存放其他图片。

还藏了一个神秘彩蛋。

从 1.0.0.0 升级时，请从托盘退出旧版，将新版完整解压到新文件夹并启动。原有配置会自动读取。若更换了程序路径，请检查快捷方式和开机启动设置。

## 从哪里来

Apollo199999999 的 [LauncherX](https://github.com/Apollo199999999/LauncherX) 提供应用网格、搜索和分组。直接上游 [SLauncher](https://github.com/siriz/SLauncher) 由 SIRIZ 维护，加入彩色标签页、语言切换等功能。DeckZ 从我的 SLauncher-ChS 分支独立发布，沿用 MIT 许可证。下方列出代码来源和所用的 SLauncher 基线。

## DeckZ 增加了什么

- **连续启动**。启动后是否最小化、关闭窗口后是否保留任务栏按钮可以分别设置。中键单击只反转本次启动行为，右键菜单会写明这次是保留窗口还是最小化。
- **置顶**。最小化按钮左侧的图钉可切换置顶，灰色实心针头表示已启用。设置中也能切换。首次运行不注册开机自启。
- **布局**。保留左对齐、居中，新增固定列（等边距）。根据可用宽度放下完整列，两侧留白相等。单格宽度可调至 80–240，默认 120。标签字号可调至 10–24，也可指定字体。
- **项目编辑**。悬停优先显示描述，留空显示链接。编辑窗口能调整大小，长链接和启动参数可换行。简体中文默认标签名为“主页”。
- **独立运行**。再次启动会唤回已有窗口。程序依赖集中在 `app`，解压后从外层 `DeckZ.exe` 启动。

## 首次使用和迁移

完整解压 ZIP，保留 `app` 目录。设置保存在 `%LOCALAPPDATA%\DeckZ\UserCache`。要迁移，请先在 SLauncher-ChS 的设置里导出 `.slauncherbackup`，退出旧程序，再在 DeckZ 的备份与恢复中导入可信备份，完全退出并重开。导入会替换当前配置，上一份留在同级的 `UserCache.previous-*`。程序、快捷方式和外部图标仍需在原路径可用。两个启动器若同时运行，请使用不同的全局快捷键。

## 翻译说明

简体中文和本分支新增的英文文案使用了 AI 辅助。日语、韩语沿用上游已有翻译，新增及调整的条目由 AI 翻译，尚未经母语者全面校对。四种语言各有 218 个资源键，已核对键名、格式占位符和文件筛选规则。欢迎提交带界面位置和建议译文的反馈。

## 从源码构建

Windows x64、.NET 8 SDK、Windows SDK 和 Python 3.10+。打包目标目录须尚未创建。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)
