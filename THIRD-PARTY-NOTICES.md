# Third-Party Notices

本仓库包含第三方开源代码，相关版权和许可归原项目及作者所有。公开发布或再分发时请保留这些声明。

## Engine core

`engine/ryan-engine/` 的引擎核心基于 **MIT License** 的开源项目二次开发，原版权声明为：

> Copyright (c) Ameliorated LLC. All rights reserved.

完整许可文本见 `engine/ryan-engine/LICENSE.md`；来源说明见 `engine/ryan-engine/README.md`。MIT 许可要求保留原版权声明和许可声明，因此这两份文件请勿删除或改写。

## 其他组件

- `engine/ryan-engine/ManagedWimLib/` 包含 ManagedWimLib 的源码与说明（见 `NUGET_README.md`）；wimlib 由 Eric Biggers 编写（https://wimlib.net）。
- 原始完整发行版还使用了 7-Zip（`7za.exe`/`7z*.dll`）及其他第三方工具；本源码快照不含这些二进制文件，再分发时请遵守各自许可。
- 其余在 `.csproj` 中引用的第三方库，其许可以对应项目/包为准。

如对某个文件能否再分发有疑问，请先核对其来源与许可。
