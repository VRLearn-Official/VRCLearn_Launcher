## 安装

1. 下载下方 Assets 中的 `VRCLearnLauncher-<版本>-win-x64-Setup.exe`。
2. 双击运行安装程序，按提示完成安装。

## 系统要求

- Windows 10 或更高版本，x64
- 安装包已内置 .NET 10 运行时，无需单独安装

## 校验

Release 附有 `VRCLearnLauncher-<版本>-win-x64-Setup.exe.sha256`。

```powershell
Get-FileHash .\VRCLearnLauncher-<版本>-win-x64-Setup.exe -Algorithm SHA256
```

## 本次更新

1. 修复了日志级别 Debug 选项无效的问题。
2. 修复了仓库刷新可能长时间阻塞启动检查的问题。
3. 优化了启动流程：仓库刷新后自动检查插件更新，并显示刷新进度。
4. 优化了项目详情，仓库刷新后提示重新打开查看最新版本。
5. 优化了插件更新检查，进入插件页不再自动检查。

安装包暂未签名，首次运行时 Windows SmartScreen 可能提示；选择「更多信息」→「仍要运行」。

---

## Install

1. Download `VRCLearnLauncher-<version>-win-x64-Setup.exe` from the Assets below.
2. Run the setup and follow the wizard.

## Requirements

- Windows 10 or later, x64
- The .NET 10 runtime is bundled; no separate installation is required

## Verify

The release includes `VRCLearnLauncher-<version>-win-x64-Setup.exe.sha256`.

```powershell
Get-FileHash .\VRCLearnLauncher-<version>-win-x64-Setup.exe -Algorithm SHA256
```

Or in Git Bash, WSL, Linux or macOS:

```bash
sha256sum -c VRCLearnLauncher-<version>-win-x64-Setup.exe.sha256
```

## What's new

1. Fixed the Debug log level option having no effect.
2. Fixed slow repository refreshes potentially blocking startup checks.
3. Improved startup: plugin updates are checked after the repository refresh, with refresh progress shown.
4. Improved project details: a prompt asks you to reopen them after a repository refresh.
5. Improved plugin update checks: the Plugins page no longer checks automatically.

The installer is not code-signed yet, so Windows SmartScreen may warn on first run. Choose "More info" and then "Run anyway".
