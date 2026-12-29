<div align="center">
  <img src="docs/images/logo.png" alt="VRCLearn Launcher" width="120">
  <h1>VRCLearn Launcher</h1>
  <p>A VRChat package and project manager for Windows, built with .NET 10 and WPF.</p>

  [Download](https://github.com/VRLearn-Official/VRCLearn_Launcher/releases) · [简体中文](README.md) · [Issues](https://github.com/VRLearn-Official/VRCLearn_Launcher/issues)
</div>

<p align="center">
  <a href="https://github.com/VRLearn-Official/VRCLearn_Launcher/actions/workflows/build.yml"><img src="https://github.com/VRLearn-Official/VRCLearn_Launcher/actions/workflows/build.yml/badge.svg" alt="Build"></a>
  <a href="https://github.com/VRLearn-Official/VRCLearn_Launcher/releases"><img src="https://img.shields.io/github/v/release/VRLearn-Official/VRCLearn_Launcher?display_name=tag&sort=semver" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2B%20x64-0078D4" alt="Platform">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/VRLearn-Official/VRCLearn_Launcher" alt="License"></a>
</p>

VRCLearn Launcher manages VPM repositories, packages and Unity projects in one place. It is an independent C#/WPF application, not affiliated with VRChat Inc. or Unity Technologies.

## Features

- **Repositories** — add VPM repositories, search, install and upgrade packages with dependency resolution, and open `vcc://vpm/addRepo` deep links
- **Projects** — list, create, favorite and copy projects; launch Unity with a selected version; back up (optionally including Library), restore and import/export
- **Resources** — manage local unitypackages with covers, tags, search and manuals
- **Templates** — import and create `.vrclearn-template` projects, with template file association
- **Plugins** — install `.vclplugin` extensions from local files or by drag-and-drop, with marketplace updates
- **Backups** — back up projects and launcher configuration
- **Logs** — inspect runtime logs
- **Updates** — check the latest GitHub release at most once a day at startup
- **Localization** — Simplified Chinese, Traditional Chinese and English

## Install

Download `VRCLearnLauncher-<version>-win-x64-Setup.exe` from [Releases](https://github.com/VRLearn-Official/VRCLearn_Launcher/releases) and run it.

- Windows 10 or later, x64
- The .NET 10 desktop runtime is bundled; no separate installation is required

The installer is not code-signed, so Windows SmartScreen may warn on first run. Choose "More info" and then "Run anyway".

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet build src/VRCLearn.App/VRCLearn.App.csproj -c Release
```

Run:

```bash
dotnet run --project src/VRCLearn.App/VRCLearn.App.csproj
```

Published builds target `net10.0-windows` / `win-x64` and are self-contained.

## Data directory

Data lives in `%LocalAppData%\VRCLearnLauncher`:

| Directory | Contents |
|---|---|
| `config\` | settings, resource list, plugin state |
| `data\` | repositories, package cache, project backups, resources, templates, plugins |
| `logs\` | runtime logs |

Override it with the `--environment <path>` argument or the `VRCL_ENVIRONMENT` environment variable.

## Project layout

| Path | Contents |
|---|---|
| `src/VRCLearn.App` | WPF application: views, view models, localization |
| `src/VRCLearn.Core` | Platform-independent logic, BCL only |
| `src/VRCLearn.Infrastructure` | Windows APIs, file system, HTTP, storage |
| `src/VRCLearn.Plugin.Sdk` | Plugin contracts; the only assembly plugins compile against |
| `plugin-template/` | Copyable plugin template |

Dependency direction: `App` → `Infrastructure` → `Core`; plugins → `VRCLearn.Plugin.Sdk` only. Plugin development is documented in [docs/plugins.md](docs/plugins.md).

## License

[MIT](LICENSE). Third-party components and their licenses are listed in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
