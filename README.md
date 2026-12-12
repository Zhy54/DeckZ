<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ 1.0.0.0

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.0/DeckZ-1.0.0.0-x64.zip) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

DeckZ 是 Zhy54 维护的 Windows 桌面启动器。把常用程序、文件夹和网站放在一起，按标签页整理。比如一次要打开编辑器、浏览器和终端，可以先点标题栏的图钉，再逐个启动。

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

简体中文和本分支新增的英文文案使用了 AI 辅助。日语、韩语沿用上游已有翻译，新增及调整的条目由 AI 翻译，尚未经母语者全面校对。四种语言各有 194 个资源键，已核对键名、格式占位符和文件筛选规则。欢迎提交带界面位置和建议译文的反馈。

## 从源码构建

Windows x64、.NET 8 SDK、Windows SDK 和 Python 3.10+。打包目标目录须尚未创建。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)
