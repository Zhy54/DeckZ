# DeckZ 版本编号

`1.0.2.4` 于 2026-12-30 发布，基于 Beta 13。见[发行说明](changelog/1.0.2.4.md)。

- 默认只递增最近正式版的最后一段，沿用四段编号。一个试用周期内保持基础版本号，后续依次递增 Beta 序号。
- 产品信息版本、关于页、外层启动器、主程序和压缩包均保留相同的 Beta 标识。仅接受数字的工具字段按工具链限制填写，不能单独用来判定正式发行。
- 获准正式发行后才移除 Beta 后缀并使用无后缀版本、标签和正式包。重新构建、验包，并核对远端标签和资产是否冲突。

## Versioning

[1.0.2.4](changelog/1.0.2.4.md) was released on 2026-12-30, based on Beta 13.

- Increment the last component of the latest stable release by default. Keep the same base number during a trial cycle and increment the Beta counter for each build.
- Match the Beta identifier in the informational version, About page, launcher, app, and package name. Numeric-only tool fields cannot identify a formal release by themselves.
- Use an unsuffixed version and stable tag only after formal release approval. Rebuild and verify the package, remote tag, and assets before publishing.
