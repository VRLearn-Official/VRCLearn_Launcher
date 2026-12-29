<div align="center">
  <img src="docs/images/logo.png" alt="VRCLearn Launcher" width="120">
  <h1>VRCLearn Launcher</h1>
  <p>Windows 上的 VRChat 包与项目管理器，基于 .NET 10 与 WPF。</p>

  [下载](https://github.com/VRLearn-Official/VRCLearn_Launcher/releases) · [English](README.en.md) · [问题反馈](https://github.com/VRLearn-Official/VRCLearn_Launcher/issues)
</div>

<p align="center">
  <a href="https://github.com/VRLearn-Official/VRCLearn_Launcher/actions/workflows/build.yml"><img src="https://github.com/VRLearn-Official/VRCLearn_Launcher/actions/workflows/build.yml/badge.svg" alt="Build"></a>
  <a href="https://github.com/VRLearn-Official/VRCLearn_Launcher/releases"><img src="https://img.shields.io/github/v/release/VRLearn-Official/VRCLearn_Launcher?display_name=tag&sort=semver" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2B%20x64-0078D4" alt="Platform">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/VRLearn-Official/VRCLearn_Launcher" alt="License"></a>
</p>

VRCLearn Launcher 把 VPM 仓库、包与 Unity 项目集中在一处管理，是独立的 C#/WPF 应用，与 VRChat Inc.、Unity Technologies 无隶属关系。

## 功能

- **仓库**：添加 VPM 仓库，搜索、安装与升级包并解析依赖，支持 `vcc://vpm/addRepo` 深链
- **项目**：列表、新建、收藏与复制；用所选 Unity 版本启动；备份（可选 Library）、还原与导入导出
- **资源**：管理本地 unitypackage，支持封面、标签、搜索与说明书
- **模板**：导入与创建 `.vrclearn-template` 项目模板，并关联模板文件
- **插件**：从本地文件或拖放安装 `.vclplugin` 扩展，支持市场更新
- **备份**：项目备份与启动器配置备份
- **日志**：查看运行日志
- **更新**：启动时每天最多检查一次 GitHub 最新版本
- **本地化**：简体中文、繁体中文、英文

## 安装

从 [Releases](https://github.com/VRLearn-Official/VRCLearn_Launcher/releases) 下载 `VRCLearnLauncher-<版本>-win-x64-Setup.exe` 并运行。

- Windows 10 或更高版本，x64
- 安装包内置 .NET 10 桌面运行时，无需单独安装

安装包未签名，首次运行时 Windows SmartScreen 可能提示；选择「更多信息」→「仍要运行」。

## 从源码构建

需要 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```bash
dotnet build src/VRCLearn.App/VRCLearn.App.csproj -c Release
```

运行：

```bash
dotnet run --project src/VRCLearn.App/VRCLearn.App.csproj
```

发布目标为 `net10.0-windows` / `win-x64`，自包含。

## 数据目录

数据存放在 `%LocalAppData%\VRCLearnLauncher`：

| 目录 | 内容 |
|---|---|
| `config\` | 设置、资源清单、插件状态 |
| `data\` | 仓库、包缓存、项目备份、资源、模板、插件 |
| `logs\` | 运行日志 |

可用 `--environment <路径>` 参数或 `VRCL_ENVIRONMENT` 环境变量覆盖数据目录。

## 项目结构

| 路径 | 内容 |
|---|---|
| `src/VRCLearn.App` | WPF 界面、视图模型、本地化 |
| `src/VRCLearn.Core` | 平台无关逻辑，仅依赖 BCL |
| `src/VRCLearn.Infrastructure` | Windows API、文件系统、HTTP、存储 |
| `src/VRCLearn.Plugin.Sdk` | 插件契约，插件唯一引用的程序集 |
| `plugin-template/` | 可复制的插件模板 |

依赖方向：`App` → `Infrastructure` → `Core`；插件仅依赖 `VRCLearn.Plugin.Sdk`。插件开发见 [docs/plugins.md](docs/plugins.md)。

## 许可

[MIT](LICENSE)。第三方组件许可见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)。
