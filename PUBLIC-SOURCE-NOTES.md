# 公开版整理记录

- 整理日期：2026-12-30
- 基准：2026-12-30 打包的「RyanOS 最新部署器 + Lite005 剧本」完整源码快照
- 对应成品：
  - 部署器 1.0.0 黑白线条版，2026-12-28 20:29:53 构建，22,302,720 B
  - `RY-RyanOS-lite-005.ryan`，2026-12-29 04:19:29 打包，21,567,548 B

## 收录内容（文本源码，约 3.3 MB）

- `deployer/ui/`：主程序 20 个原始 `.cs` + 去密钥后的 `RySeal.cs` 占位（共 21 个 `.cs`）。
- `deployer/postdeploy/`：`PostdeployLiteForm.cs` + `UiTheme.cs`（2026-12-28 20:03:53 最终版）。
- `engine/ryan-engine/`：引擎源码，共 138 个文本文件（`.cs` 116 个，以及 `.csproj`、`.sln`、`.cpp`、`.h`、`.md`、`.manifest`、`.targets` 等）。
- `playbook/lite-005/`：Lite005 剧本的 36 个文本文件（`playbook.conf`、21 个 `.yml`、9 个 `.ps1`、5 个 `.cmd`），来自最终打包 `stage-lite` 的对应文本部分。
- 仓库说明与声明：`README.md`、`PUBLIC-SOURCE-NOTES.md`、`THIRD-PARTY-NOTICES.md`、`RIGHTS-NOTICE.md`、`.gitignore`。

## 未收录

- **密钥/加密实现**：`deployer/ui/RySeal.cs` 原文件中的 `_s1`–`_s4` 主密钥数组，以及 `01 部署器与打包器源码/crypto/RySeal.cs` 整份。
- **打包器与旧 UI**：`01 部署器与打包器源码` 除 `gui/PostdeployLiteForm.cs`、`gui/UiTheme.cs` 外的文件（`DeployerForm.cs`、`RyanPack.cs`、`Launcher.cs`、`rsp/**`、`gui-backup-20261228/**` 等）。
- **二进制/素材**：所有 `*.exe`、`*.dll`、`*.7z`、`*.msixbundle`、`*.pow`、`*.img`、`*.dat`、壁纸/头像/二维码/图标（`images/`、`Web/`、`构建资源/` 等）、`payload-standalone.bin`、`post-lite.exe`、`playbook.png`。
- **历史版本**：`03 剧本 Lite`、`04 剧本 Ultra`、`05 剧本 Extreme`。
- `deployer/ui/build.ps1`（旧版构建脚本，含旧机器绝对路径）、`IL_RyanUI.UiTheme.il`、`resource_RyanOS.png.png`。
- `engine/ryan-engine/.gitignore`（上游遗留，含旧项目名引用，与本仓库无关）。

## 对源文件做的修改

1. `deployer/ui/RySeal.cs`
   - 删除 `_s1`、`_s2`、`_s3`、`_s4` 四个密钥材料数组。
   - `Master()` 改为抛 `NotSupportedException`（不再派生密钥）。
   - `LegacyPw()` 改为抛 `NotSupportedException`（原实现会还原一个旧凭据）。
   - `IsSealed()`、`Inspect()`、`ExtractTo()`、`Pack()`、`Seal()` 等其余 API/逻辑保留；调用到 `Master()` 的路径会失败，这是预期行为。
2. `playbook/lite-005/Executables/STARTMENU.cmd`
   - 把 2 处旧 hive 前缀改为 `RYU_Hive_`，与引擎 `WinUtil.cs` 中实际使用的 hive 前缀一致。
   - 其他文本内容未改。

## 已检查

- 仓库内没有本机用户目录、工作目录一类的绝对路径。
- 仓库内不含主密钥材料、旧凭据、token 或私钥。
- 不含可执行文件、DLL、压缩包或图片。
- 引擎 `LICENSE.md`（MIT / Ameliorated LLC）与引擎 README 原样保留。
- `deployer/ui` 源码可以单独编译通过（用本地构建资源，不随仓库提供）；`RySeal.cs` 的占位代码也通过编译。

> 注意：本仓库是源码展示版，不能凭它直接生成可解密官方 `.ryan` 或可运行的完整发布版 exe。完整成品请使用官方 Release。
