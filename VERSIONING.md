# DeckZ 版本编号

最近正式版为 `1.0.2.3`。当前试用版为 **1.0.2.4 Beta 10**，以 GitHub 预发行版标签 `v1.0.2.4-beta.10` 发布。正式版 `1.0.2.4`、无后缀标签和正式发行包仍单独保留。

- 默认只递增最近正式版的最后一段，沿用四段编号。一个试用周期内保持基础版本号，后续依次递增 Beta 序号。
- 产品信息版本、关于页、外层启动器、主程序和压缩包均保留相同的 Beta 标识。仅接受数字的工具字段按工具链限制填写，不能单独用来判定正式发行。
- 获准正式发行后才移除 Beta 后缀并使用无后缀版本、标签和正式包。重新构建、验包，并核对远端标签和资产是否冲突。

## Versioning

The latest stable release is `1.0.2.3`. The current trial build is **1.0.2.4 Beta 10**, published as the GitHub prerelease `v1.0.2.4-beta.10`. The stable `1.0.2.4` version, tag, and release package remain reserved for a separate formal release.

- Increment the last component of the latest stable release by default. Keep the same base number during a trial cycle and increment the Beta counter for each build.
- Match the Beta identifier in the informational version, About page, launcher, app, and package name. Numeric-only tool fields cannot identify a formal release by themselves.
- Use an unsuffixed version and stable tag only after formal release approval. Rebuild and verify the package, remote tag, and assets before publishing.
