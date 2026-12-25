# DeckZ 版本编号

以最近发布的正式版为准，默认只加最后一段，沿用四段编号。例如正式版 1.0.2.1 之后，下一轮本地测试使用 **1.0.2.2 Beta 1**。后续迭代继续使用 1.0.2.2 Beta 2、Beta 3。开始前核对已有试用构建，避免重号或覆盖。

- 本地包和目录使用 `1.0.2.2-beta.1` 一类带后缀的标识。主程序和外层启动器均需体现相同的 Beta 编号。核对 `DeckZ/DeckZ.csproj`、`Packaging/PortableEntry.cs`、应用内版本显示以及打包后的两个程序。
- 仅接受数字的字段遵守工具链格式。产品信息版本和用户看到的版本须明确标出 Beta。单看文件版本不能判定为正式发行。
- 获准正式发行后再移除 Beta 后缀，重新构建与验包，核对远端标签和发行资产是否重名。测试期间不占用正式标签、无后缀发行包或正式更新记录，不自动发布 GitHub 预发行版。

## Versioning

Increment the last component of the latest stable release by default. After 1.0.2.1, local testing starts at **1.0.2.2 Beta 1**. Keep that base number and increment the Beta counter for further builds. Match the informational version in the launcher and app, the visible version, and the package name. Reserve the plain version and stable tag for the approved release.
