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

1. 修复了项目列表保存失败时仍提示操作成功的问题。
2. 修复了复制项目时可能覆盖目标目录已有文件的问题。
3. 修复了备份时源文件消失仍提示完成的问题；跳过无法读取的 Library 文件时改为提示部分备份。
4. 修复了排除 Library 备份时，名称以 Library 开头的其他目录也被跳过的问题。
5. 修复了备份索引写入失败时丢失保存提示的问题：现在保留 ZIP 并提示实际保存位置。
6. 修复了资源库读取失败后用空列表覆盖原记录的问题：读取失败时暂停写入并提示。
7. 修复了应用包变更结束时误删其他操作临时目录的问题。
8. 修复了资源封面在索引保存失败时仍被替换的问题，并保留仍被引用的旧封面。
9. 修复了拖动仓库列表时可能出现的类型转换异常。
10. 修复了提示弹窗关闭或取消后仍弹出文件选择框的问题（导入备份压缩包、备份配置与恢复配置）。
11. 优化了批量导入资源包：导入前提示资源包之间互相覆盖的文件与导入顺序，确认后再导入；无法读取资源包时停止本批导入。
12. 优化了删除项目：删除前核对工程标记与项目登记，目录或其上级目录被替换为链接时拒绝删除；确认框显示完整路径与项目类型。
13. 优化了备份选项与设置中对 Library 范围的说明，补充不含 Library 时仅保留 LastSceneManagerSetup.txt。
14. 优化了项目页：支持分类管理与按分类筛选项目，一个项目可加入多个分类，分类随项目改名和移除同步；窄窗口下项目操作移到标题旁；分类管理窗口上下两部分分别放入卡片便于区分。
15. 优化了项目列表刷新：并行读取项目摘要，缩短刷新时间。
16. 优化了项目详情页：软件包列表只生成可见行，减少打开和离开详情页时的卡顿。
17. 优化了软件包列表滚动、展开版本下拉框以及软件包和资源搜索时的卡顿。
18. 优化了仓库与插件更新检查：新增检查频率设置（启动时、每天、每周、每月、关闭），并可立即检查。
19. 语言包改为随程序内置，移除外部语言包加载。
20. 反馈链接改为 GitHub Issues。
21. 清理无用代码与重复实现。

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

1. Fixed the project list still reporting success when saving failed.
2. Fixed copying a project being able to overwrite existing files in the target directory.
3. Fixed backups reporting completion when a source file had disappeared; when unreadable Library files are skipped, a partial backup is now reported instead.
4. Fixed backups that exclude Library also skipping other directories whose names start with Library.
5. Fixed losing the save prompt when writing the backup index failed: the ZIP is now kept and its actual location is shown.
6. Fixed the resource library overwriting existing records with an empty list after a read failure: writes are paused and a prompt is shown.
7. Fixed package changes deleting temporary directories of other operations on completion.
8. Fixed resource covers being replaced when saving the index failed, and kept old covers that are still referenced.
9. Fixed a possible type-cast exception when dragging the repository list.
10. Fixed notice dialogs still opening a file picker after being closed or cancelled (importing a backup archive, backing up or restoring settings).
11. Improved batch package import: files that packages would overwrite each other with and the import order are shown before importing; an unreadable package stops the batch.
12. Improved project removal: the project marker and registry are verified before deleting, and deletion is refused if the directory or a parent has been replaced by a link; the confirmation dialog shows the full path and project type.
13. Clarified the Library scope in backup options and settings, noting that without Library only LastSceneManagerSetup.txt is kept.
14. Improved the Projects page: categories can be managed and projects filtered by category; a project can belong to multiple categories, categories follow renames and removals; project actions move next to the title in narrow windows; the category manager separates its upper and lower sections into cards.
15. Improved project list refresh: project summaries are read in parallel, shortening refresh time.
16. Improved the project detail page: only visible package rows are generated, reducing lag when opening and leaving the page.
17. Reduced lag when scrolling package lists, expanding version dropdowns, and searching packages and resources.
18. Improved repository and plugin update checks: added a check frequency setting (on startup, daily, weekly, monthly, off) and an option to check immediately.
19. Language packs are now built in, removing external language pack loading.
20. Changed the feedback link to GitHub Issues.
21. Cleaned up dead code and duplicate implementations.

The installer is not code-signed yet, so Windows SmartScreen may warn on first run. Choose "More info" and then "Run anyway".
