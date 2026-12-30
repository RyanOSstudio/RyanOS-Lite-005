# RyanOS Deployer & Lite005 Playbook · Source

RyanOS 最新部署器（黑白线条版 UI）与 Lite005 剧本的公开源码快照（2026-12-30 整理）。

对应版本：

- **Deployer**：1.0.0 · 黑白线条版 · 2026-12-28 20:29:53 构建（单文件 exe 22,302,720 B）
- **Playbook**：RyanOS lite 005 · 0.0.5 · 2026-12-29 04:19:29 打包（`.ryan` 21,567,548 B）

本仓库是**纯源码**：不含 exe/dll、壁纸/头像/二维码、`payload-standalone.bin` 等构建资源，也不含生产密钥。

## 目录

| 路径 | 内容 |
|---|---|
| `deployer/ui/` | 部署器主程序（C# WinForms，.NET Framework 4.7.2）：20 个原始 UI 源码 + 已去密钥的 `RySeal.cs` 占位。入口 `RyanOSDeployer.Program.cs`，主窗 `RyanOSDeployer.DeployerForm.cs`，主题 `RyanUI.UiTheme.cs`。 |
| `deployer/postdeploy/` | 部署完成、重启后的弹窗源码：`PostdeployLiteForm.cs` + `UiTheme.cs`（2026-12-28 20:03:53 版）。 |
| `engine/ryan-engine/` | Ryan 引擎源码（C#，.NET Framework 4.7.2）：CLI、Shared、Core、Interprocess、ManagedWimLib 等。**许可证见其中的 `LICENSE.md`。** |
| `playbook/lite-005/` | Lite005 剧本的配置与脚本：`playbook.conf`、`Configuration/**/*.yml`、`Executables/**/*.ps1|*.cmd`。 |

`deployer/ui/RyanOSUltraPredeploy.PredeployUltraForm.cs` 是部署前确认弹窗；`deployer/ui/RyanOSDeployer.OptionsDialog.cs` 是选项窗；`deployer/postdeploy/` 的两个文件请**单独编译**（其中的 `UiTheme` 与 `deployer/ui/RyanUI.UiTheme.cs` 同名，不能放在同一次编译里）。

## 重要说明（公开版删减）

本仓库为可安全公开的**源码快照**，相对完整交付包做了以下处理：

1. **去掉了 RySeal 密钥和可用的封包/解封实现。**
   - `deployer/ui/RySeal.cs` 仅保留调用接口（`Info`、`IsSealed` 等）；`Master()` / `LegacyPw()` 直接抛 `NotSupportedException`。
   - 原 `01 部署器与打包器源码` 中的另一份带密钥 `RySeal.cs`、打包器源码没有收录。
   - 因此本仓库不能直接用官方 `.ryan` 完成解包，也不能直接重编出完整可运行版本；仅供源码阅读、审查。
2. **没有收录二进制和素材**：`*.exe`、`*.dll`、`*.7z`、`*.msixbundle`、`*.pow`、`*.img`、壁纸、图标、头像、二维码、`payload-standalone.bin`、`post-lite.exe` 等。
3. **没有收录旧版本**：旧 UI（旧 `DeployerForm` 等）、`gui-backup-20261228`、本机编译路径 `rsp`、历史剧本 03/04/05 等。
4. `playbook/lite-005/Executables/STARTMENU.cmd` 里遗留的旧 hive 前缀两处已改为引擎实际使用的 `RYU_Hive_`（见 `PUBLIC-SOURCE-NOTES.md`）。
5. 删除了引擎里来自上游的旧 `.gitignore`（含旧项目名引用，且与本仓库无关）。

**不要在公开仓库中提交真实密钥。** 如果你要在本地还原可运行的完整版，请使用本地私有源码/构建资源，不要把 `RySeal.cs` 原文件或 `.ryan` 解密材料加入 Git。

## 许可与来源

- `engine/ryan-engine/LICENSE.md` 是 **MIT License（Copyright (c) Ameliorated LLC）**，并已说明本项目是在该 MIT 开源引擎基础上二次开发，必须保留原版权声明与许可声明；请阅读 `engine/ryan-engine/README.md` 的“许可与来源”。
- `ManagedWimLib`、wimlib、7-Zip 等第三方组件的版权与许可归各自作者所有（参见相应目录/上游项目）。
- 除上述第三方部分外，作者保留所有权利；未另行授予开源许可证。原创内容的使用范围与维权声明详见 [`RIGHTS-NOTICE.md`](RIGHTS-NOTICE.md)。

## 版本要点

- 部署器：黑白线条底 + 彩色文字、鼠标视差、点击位置出圈、涟漪拖尾、60fps 定时器、Win11 DWM 圆角、深色确认弹窗/选项窗、拖入 `.ryan`、Noto Sans SC 字体回退、ClearType 与字号/间距修正等。
- 剧本：Lite005 最终版（2026-12-29）——关闭全屏优化 FSO、修正 `HwSchMode`「禁用 GPU 硬件加速」取值，以及该版全部配置。

更多整理记录与验证见 `PUBLIC-SOURCE-NOTES.md`；版权、使用范围与维权声明见 `RIGHTS-NOTICE.md`。
