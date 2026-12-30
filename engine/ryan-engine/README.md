# RyanOS 引擎核心

RyanOS 引擎的核心功能库与 CLI 命令行引擎。

## CLI 用法

*我们不建议普通用户直接使用 CLI，推荐使用 RyanOS 部署器图形界面。*

1. 下载并解压引擎发布包

2. 在解压后的文件夹中放入一个剧本（Playbook）

3. 以管理员身份打开**命令提示符**，进入引擎所在文件夹

4. 运行 `RyanOS 引擎.exe "<解压后的剧本文件夹>"`

   可选地指定选项，例如：
   ```
   RyanOS 引擎.exe "RY-RyanOS-0.0.5" browser-firefox enhanced-security
   ```

## 编译

1. 克隆仓库源码

2. 使用 Visual Studio 或 JetBrains Rider 打开 RyanEngine.sln

3. 将配置设为 **Release**

4. 编译 RyanEngine.CLI

## 许可与来源

本引擎核心在 MIT 许可的开源项目基础上进行了二次开发与界面重制（原版权声明见 LICENSE.md）。
MIT 许可允许修改、再发布与商用，但要求保留原版权声明与许可声明，本仓库按此要求保留 LICENSE.md。

RyanOS 部署器界面、剧本编排与配置逻辑由 RyanOS 团队整理与重制。
