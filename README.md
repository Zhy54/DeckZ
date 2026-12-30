<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.2.4/DeckZ-1.0.2.4-x64.zip) · [发行说明](https://github.com/Zhy54/DeckZ/releases/tag/v1.0.2.4) · [版本历史](changelog/README.md)

DeckZ 是一款 Windows 桌面启动器。把常用应用、文件、文件夹和网站放进彩色标签页，按工作、学习或游戏分开，也可以在 DeckZ 内搜索。每页可用图标网格、自适应多栏列表或自由放置。

![主页网格中有应用、文件夹、文档和网站，上方是搜索框与彩色标签页](docs/images/home-zh-CN.png)

示例主页把「项目资料」文件夹、「本周计划」文档和 GitHub 放在同一页，顶部可切换到工作、阅读或游戏。

推荐与 [Window Shelf 1.1.4](https://github.com/Zhy54/window-shelf) 搭配使用，在侧栏的「设置 → 桌面入口」选择外层 `DeckZ.exe`，即可将开始按钮的左键设为打开主页，右键设为打开已启用的 Win+X 页。

请以普通权限启动，保留外层程序旁的全部 `.flag` 文件和 `app` 文件夹。

## 搜索与缩放

在主页输入 `vivaldi`，也能找到其他标签页或分组中的 Vivaldi。搜索忽略大小写，匹配名称、描述、网址、路径、参数、分组名和页名。用 `/^viv.*di$/` 这样的正则表达式可以限定匹配范围。

搜索框随标题栏剩余空间伸缩。窄窗点搜索图标可打开独立搜索页，结果旁显示所属页。按 Enter 启动，按 Esc 返回。左下角可添加文件、文件夹和网站，右下角可以直接输入 `1.25` 或 `125%` 调整缩放。

## 标签页、主页与自由放置

- 右键标签选择「关闭」可暂时隐藏该页，内容和排序都会保留。从「目录」跳转或恢复页面。目录也隐藏时，可在设置的「标签页显示与恢复」中找回。删除普通页需确认。
- 右键普通标签选择「设为主页」。未指定时，回主页会打开首个可见普通页。普通页全部关闭时，会显示目录或恢复入口。可为各页选择内置徽标或导入图片，隐藏徽标会保留选择。
- 在标签页视图中选择「自由放置」，将图标或组拖到空白处即可保存位置。切换视图后再切回，位置仍在。右键空白处可重新排列本页。要拖放建组，请切回网格或列表。

## 下载和启动

1. 下载 Windows x64 ZIP 并完整解压，运行外层的 `DeckZ.exe`，将同级的 `app` 文件夹一起保留。
2. 用托盘图标或设置中的全局快捷键唤出 DeckZ。右键托盘图标可退出程序。
3. 升级前先从托盘退出旧版。默认配置在 `%LOCALAPPDATA%\DeckZ\UserCache`。若调整了程序路径，请检查桌面快捷方式和开机自启。使用自定义配置绑定时，保留原绑定路径或先导出设置。

## 按自己的方式组织

- **标签页与列表**　把相关项目放进同一标签页或组。标签栏支持单行滚动和多行平铺。「设置 → 标签页视图」可切换图标、列表和自由放置，调整列表列宽、字体、字号、图标大小和对齐。栏数随窗口宽度自动变化。在「高级设置」开启分标签页设置后，可单独调整每页。
- **窗口尺寸**　拖动边框时可吸附到完整行列。底部可保存最多五套窗口尺寸，也可直接输入宽度。锁定当前尺寸后可以固定布局。
- **启动行为**　在「高级设置」管理启动项目后是否隐藏 DeckZ。启用分标签页设置后，在「标签页视图」可为当前选定的标签页覆盖全局行为。单个项目可在编辑窗口设置自己的启动行为。
- **批量编辑**　按 **Ctrl+Shift+E** 或从「设置 → 编辑」打开。可筛选项目，批量修改路径、图标、参数与说明，也可以单独保存某行。**Ctrl+S** 保存全部草稿，包括筛选隐藏的项目。

## Windows 工具和窗口入口

![Win+X 页用三栏列表显示任务管理器、终端、设备管理器等系统工具](docs/images/winx-zh-CN.png)

- **Win+X 标签页**　在「设置 → Win+X」启用。预置项包括任务计划程序、设备管理器、磁盘管理、终端等。和普通标签页一样可以排序、编辑和添加项目，也可以随时隐藏。已移除的项目可在设置中恢复。「恢复默认列表与顺序」会把自行添加的项目保留在末尾。
- **全局快捷键**　新配置默认用 Win+Alt+Z 唤出 DeckZ、Win+Alt+X 打开启用的 Win+X 页、Win+Alt+S 打开 Windows 搜索。已有配置可在设置中查看和修改。
- **账户、设置、搜索与电源**　可在「高级设置」分别显示或关闭窗口边缘入口。账户显示默认使用系统用户名和头像，可在「布局与外观」自定义。账户、Windows 设置和 Windows 搜索各自有打开后是否隐藏 DeckZ 的选项。

## 备份与迁移

「设置 → 备份与还原」集中管理自动备份、手动备份和历史版本。可锁定重要备份、打开备份目录，也可导出或导入 `.slauncherbackup`。从 SLauncher-ChS 迁移时，先在旧程序中导出，再在 DeckZ 中导入。导入或恢复后，从托盘退出并重新启动 DeckZ。备份记录启动项的路径，外部应用和文件需要在目标电脑上可用。

## 从源码构建

需要 Windows x64、.NET 8 SDK、Windows SDK 和 Python 3.10+。打包请选择一个尚不存在的输出目录。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

### 提交署名

仅在 Codex 实际参与本次改动时将其列为共同作者。保留原作者信息，在提交说明末尾附上以下署名，与正文之间空一行。每次提交只写一次。

```text
Co-authored-by: Codex <codex@openai.com>
```

DeckZ 由 Zhy54 维护，从 SLauncher-ChS 独立发展而来。中文及新增的英文文案使用了 AI 辅助。新增的日语和韩语文案欢迎校对反馈。

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [MIT](LICENSE) · [Notices](NOTICE.txt)
