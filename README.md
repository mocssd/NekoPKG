# NekoPKG 猫娘壁纸工坊

[中文](#中文) | [English](#english)

## 中文

NekoPKG 是一个 Windows 桌面工具，用于扫描 Wallpaper Engine 创意工坊壁纸，并通过第三方 `RePKG.exe` 提取壁纸资源。界面与检测逻辑均为原创实现，核心解包功能由 NotScuffed 的 MIT 开源组件提供。

当前版本：**v1.3.0**

### 主要功能

- **壁纸库**：自动扫描 Steam / Wallpaper Engine 创意工坊订阅；支持全部 / 场景 / 视频 / 网页 / 其他分类（默认显示「场景」）、关键词搜索、点击卡片多选（再次点击取消）、打开源目录与导入壁纸编辑器。
- **视频库**：用与壁纸库一致的卡片网格展示 Wallpaper Engine 视频类壁纸（如导演剪辑版电影、漫剧等），只展示标题、来源、大小与文件路径，不调用系统播放器。点击卡片可连续多选（再次点击取消）；选中 1 个时点击「提取视频」自行选择保存位置和文件名，选中多个时选择保存文件夹并按原文件名批量复制（同名文件自动追加序号）。复制过程显示总体进度、支持取消，先写入临时文件，取消或失败不会破坏目标位置已有文件；最近一次成功保存的位置会写入本机设置并作为下次默认位置。
- **批处理队列**：在壁纸库连续点击卡片可多选；点击「加入队列」会把所选场景壁纸一次性加入同一队列但不自动开始，需到「提取队列」手动点击开始；点击「提取图片」会先弹出内部确认弹窗，确认后直接入队并开始提取。全部场景或手动 PKG 也可加入队列，按顺序执行并显示逐项进度与总体进度条；支持取消当前任务、重试失败项、清理已完成项，队列运行时仍可继续添加任务。队列全部成功后弹出完成窗口，显示成功项数、图片数、用时与输出目录，并可一键打开输出目录。
- **统一的内部主题弹窗**：消息与确认提示统一使用应用内主题弹窗，适配浅色 / 深色主题与中英文界面；提取选中确认、全部提取确认、手动输出覆盖确认、多文件确认和未处理错误提示不再使用系统默认弹窗。
- **提取失败提示与诊断包**：提取失败时弹出说明窗口，展示失败项、输入/输出路径与错误原因，可一键重试失败项或导出诊断包。诊断包 ZIP 全程在本机生成、不会自动上传，包含报告、设置、扫描日志、队列与提取日志，便于排查问题。
- **PKG / MPKG 手动提取**：支持点击或拖拽一个或多个 `.pkg` / `.mpkg` 文件；`.mpkg` 会先复制为临时 `.pkg` 处理，不修改原文件。多文件时按文件名输出到各自子目录。
- **仅保留图片**：提取后仅清理本次新生成的中间文件，不删除输出目录中原有文件（可在设置中关闭；导入壁纸编辑器时保留完整工程文件）。
- **启动动画与开关**：启动时播放猫娘主题开场动画（点击或按 Esc / 空格 / 回车可跳过）；可在「设置与诊断」中关闭，默认开启，关闭后下次启动直接进入主界面。
- **中英文界面**：支持简体中文与 English 即时切换；设置、弹窗、组件提示、错误信息与提取日志均随语言切换。
- **深色模式与随机猫娘台词**：支持自动 / 浅色 / 深色主题，以及启动时随机显示的中英文侧边栏台词。
- **检查更新**：仅在点击时访问 GitHub 官方 Release API，弹出内置窗口展示新版本、更新说明、仓库地址与下载链接；不会自动下载或自动执行更新。
- **第三方组件检测**：本地校验 `RePKG.exe` 的存在性、版本与 SHA-256；`RePKG 0.4.0` 为默认组件，其压缩包与可执行文件 SHA-256 基准内置于 `NekoPKG.exe`。缺失或校验异常时先展示第三方组件免责声明，确认后才会从 GitHub 官方 Release 下载、双重校验、备份并安装（失败回滚）。
- **上游组件新版本提示**：点击「检测引擎与组件」查询 `notscuffed/repkg` 最新 Release；发现新版本时提示版本号，用户确认免责声明后才下载，并将本机计算的哈希记录到 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`。
- **首次使用许可**：首次启动（或许可版本升级后）展示《使用许可与免责声明》，必须阅读并同意后才能进入主界面；可在「设置与诊断」中复查。

### 使用前准备

1. 安装 Steam 与 Wallpaper Engine，并订阅需要的创意工坊壁纸。
2. 从 [Releases](https://github.com/mocssd/NekoPKG/releases) 下载最新版本：推荐完整压缩包 `NekoPKG-v1.3.0-win-x64.zip`（内含 `NekoPKG.exe`、`RePKG.exe` 与文档）；也可只下载 `NekoPKG.exe`，缺少组件时按提示获取。
3. 解压到你有写入权限的目录并运行 `NekoPKG.exe`。`RePKG.exe` 需要与 `NekoPKG.exe` 位于同一目录。
4. 如多人共用电脑或发布目录权限较宽，建议在文件属性 → 安全中收紧发布目录 ACL，仅允许当前账户写入，避免其他账户替换 `RePKG.exe` 或本地可信记录；操作前请先备份。

### 使用说明

1. 首次启动时阅读并同意《使用许可与免责声明》，进入主界面。
2. 程序自动检测 Steam、Wallpaper Engine 与创意工坊目录；如未找到，可在「设置与诊断」中手动指定安装目录、创意工坊目录或 Steam 库目录。
3. 在壁纸库连续点击卡片可多选（再次点击取消；默认筛选「场景」，仍可切到「视频」或「全部」）：点击「加入队列」仅将所选场景壁纸一次性加入队列，之后到「提取队列」手动点击开始；点击「提取图片」会弹出确认弹窗，确认后直接加入队列并开始提取。需要单独查看或复制视频类壁纸时切换到「视频库」：点击卡片可连续多选，选中 1 个时点击「提取视频」自行指定保存位置和文件名，选中多个时选择保存文件夹后按原文件名批量复制，底部会显示总体进度并记录最近一次保存位置。也可切换到「PKG 手动提取」处理本地 `.pkg` / `.mpkg` 文件（支持多选与拖入多个文件）；在「提取队列」页查看逐项与总体进度，可取消、重试失败项或清理记录。
4. 在「设置与诊断」中可更改默认输出目录、仅保留图片、主题模式、界面语言与启动动画开关，检查组件状态、查看检测日志并导出诊断包。
5. 点击「检查更新」查看新版本；点击「检测引擎与组件」可重新校验本地组件并检查上游新版本。
6. 如提取失败，可在失败提示窗口中重试失败项或导出诊断包；诊断包 ZIP 保存在你选择的本机位置，不会自动上传。

### 隐私与联网

- 不收集、不上传任何个人隐私数据；无遥测、无统计、无账号、无广告。
- 设置仅保存在本机 `%LOCALAPPDATA%\NekoPKG\settings.json`；确认下载的新版本组件哈希保存在 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`。
- 诊断包仅在你主动导出时于本机生成并保存到你选择的位置，不上传、不包含壁纸或 PKG 文件本体；设置与日志保存在本机内存及设置文件中。
- 仅在以下用户主动操作或组件异常时联网：检查更新（`api.github.com`）、经免责声明确认后下载默认组件或新版本组件（`github.com` / `*.githubusercontent.com`）、检测上游组件版本（`api.github.com`）。
- 除上述场景外，启动扫描与日常使用不进行无关联网。详见 [隐私说明](legal/PRIVACY.md)。

### 许可与声明

- 本项目为独立、非官方工具，与 Valve、Steam、Wallpaper Engine 及其关联方无隶属、合作或授权关系。
- 本项目永久免费，唯一官方发布渠道为 GitHub `mocssd/NekoPKG`；其他转载、网盘、修改版、捆绑包或收费版本均为非官方版本。
- 原创部分采用 **CC BY-NC 4.0**：允许非商业二次开发，须保留 `mocssd` 署名、原仓库链接与许可声明；禁止商业用途；修改版由修改者自行负责。
- 核心解包组件 `RePKG.exe` 由 NotScuffed 提供，遵循 MIT License，不受上述非商业条款约束。
- 本工具不提供、不托管、不分发任何创意工坊或第三方壁纸内容；使用者应自行确认内容来源与使用权限，不得传播违法或侵权内容。
- 完整条款：
  - [LICENSE](LICENSE)（CC BY-NC 4.0）
  - [署名与二次开发规范](legal/NOTICE.md)
  - [使用许可与免责声明](legal/DISCLAIMER.md)
  - [隐私说明](legal/PRIVACY.md)
  - [第三方组件与开源许可](legal/THIRD_PARTY_NOTICES.md)

### 构建与运行

环境要求：Windows 10 / 11 x64，.NET SDK 10（构建）或 .NET 10 Desktop Runtime（运行已发布程序）。

```powershell
dotnet build .\src\NekoPKG\NekoPKG.csproj -c Release

dotnet publish .\src\NekoPKG\NekoPKG.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\release
```

构建时，根目录 `vendor\repkg\RePKG.exe` 会自动复制到输出目录，与 `NekoPKG.exe` 位于同一目录。仓库不提交 `bin/`、`obj/` 等构建产物。

### 仓库结构

```text
NekoPKG/
├─ src/NekoPKG/                    WPF 项目（全部源码与资源）
│  ├─ NekoPKG.csproj
│  ├─ App.xaml / App.xaml.cs       入口与首次启动许可门禁
│  ├─ MainWindow.xaml(.cs)         主界面
│  ├─ app.manifest
│  ├─ Views/                       许可、更新、组件提示、下载、内部消息与提取结果弹窗
│  │  ├─ AppMessageDialog.xaml(.cs)
│  │  ├─ BatchCompletedDialog.xaml(.cs)
│  │  ├─ ComponentDownloadDialog.xaml(.cs)
│  │  ├─ EulaDialog.xaml(.cs)
│  │  ├─ ExtractionFailedDialog.xaml(.cs)
│  │  ├─ RepkgUpdateDialog.xaml(.cs)
│  │  └─ UpdateDialog.xaml(.cs)
│  ├─ Models/                     壁纸数据模型、提取任务与失败信息
│  ├─ Localization/               简体中文与英文界面文案（嵌入资源 JSON）
│  ├─ Services/                    检测、设置、本地化、队列日志、诊断包、更新与组件校验服务
│  ├─ Themes/Styles.xaml           浅色 / 深色主题与控件样式
│  └─ Assets/                      原创立绘、横幅与应用图标
├─ vendor/repkg/RePKG.exe          第三方核心解包组件 RePKG.exe（MIT，原样随附）
├─ legal/                          使用许可、隐私说明、第三方许可与署名规范
├─ tools/stamp_assets.py           资源维护脚本
├─ .github/SECURITY.md             安全问题反馈方式
├─ LICENSE                         CC BY-NC 4.0 许可正文
├─ CHANGELOG.md                    更新日志
├─ SHA256SUMS                      源码与文档哈希清单
├─ .gitignore
├─ .gitattributes
└─ README.md                       本说明
```

### 仓库与发布

- 仓库：<https://github.com/mocssd/NekoPKG>
- 发布页：<https://github.com/mocssd/NekoPKG/releases>

---

## English

NekoPKG is a Windows desktop utility for scanning Wallpaper Engine Workshop wallpapers and extracting their assets through the third-party `RePKG.exe`. The GUI, detection logic and wrapper are original implementations; the core unpacking engine is provided by NotScuffed under the MIT License.

Current version: **v1.3.0**

### Features

- **Wallpaper library**: scans Steam / Wallpaper Engine Workshop subscriptions, with category filters (All / Scene / Video / Web / Other; defaults to Scene), keyword search, click-to-multi-select (click again to deselect), open-source-folder and import-to-editor actions.
- **Video library**: shows Wallpaper Engine video wallpapers (such as director's cut movies or comic dramas) in the same card grid as the wallpaper library, with title, source, size and file path, without launching any player. Click cards to select multiple videos (click again to deselect). With one selected, click "Extract video" to choose a destination and file name; with several selected, choose a destination folder to batch-copy them with their original file names (duplicate names get a numeric suffix). Copying shows overall progress and supports cancellation; it writes to a temporary file first, so canceling or failing never damages an existing file. The last successful destination is saved locally and reused as the default next time.
- **Batch queue**: click cards in the library to select multiple wallpapers (click again to deselect). "Add to queue" puts all selected scene wallpapers into the same queue without starting it, so you can click Start manually on the Extraction Queue page; "Extract images" first opens an in-app confirmation dialog and then queues and starts extraction immediately. Extract-all scenes and manual PKG files also add to the sequential queue with per-item and overall progress bars. Cancel the current job, retry failed items and clear finished entries; new jobs can still be added while the queue runs. When every job succeeds, a completion dialog shows the completed count, image count, elapsed time and output folder, with a button to open the output folder directly.
- **Consistent in-app dialogs**: message and confirmation prompts use themed in-app dialogs that match light/dark themes and the Chinese/English UI. Extract-selected confirmation, extract-all confirmation, manual output overwrite confirmation, multi-file confirmation and unhandled-error notices no longer use the default system message box.
- **Extraction failure dialog and diagnostic bundle**: when extraction fails, a dialog lists the failed items, input/output paths and error reasons, and offers retry or diagnostic export. The ZIP bundle is generated locally and never uploaded automatically; it contains a report, settings, scan log, queue and extraction logs.
- **Manual PKG / MPKG extraction**: click or drop one or more `.pkg` / `.mpkg` files. `.mpkg` files are copied to a temporary `.pkg` first, leaving the original unchanged. Multiple files are extracted into per-file subfolders.
- **Images only**: after extraction, removes only intermediate files created by that extraction and never deletes pre-existing files in the output directory (can be disabled in Settings; importing to the wallpaper editor keeps the full project).
- **Startup animation and toggle**: plays a mascot-themed intro on launch (click or press Esc / Space / Enter to skip). It can be disabled in Settings and is enabled by default; when disabled, the next launch goes straight to the main window.
- **Chinese and English UI**: switch between 简体中文 and English instantly; settings, dialogs, component prompts, error messages and extraction logs follow the selected language.
- **Dark mode and random mascot lines**: automatic, light and dark themes, plus a random Chinese/English sidebar line on each launch.
- **Update check**: contacts the official GitHub Releases API only when clicked and shows a built-in dialog with the new version, release notes, repository link and download link. It never downloads or runs an update automatically.
- **Third-party component check**: verifies the presence, version and SHA-256 of `RePKG.exe` locally. `RePKG 0.4.0` is the default component, and its archive and executable SHA-256 baselines are compiled into `NekoPKG.exe`. If it is missing or fails verification, a third-party disclaimer is shown first; download, double verification, backup and install (with rollback on failure) happen only after confirmation.
- **Upstream component update notice**: clicking "Check engine and components" queries the latest `notscuffed/repkg` Release. If a newer version exists, the app shows its version and downloads only after the user confirms the disclaimer, then records the locally computed hash in `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`.
- **First-run license**: on first launch (or after a license version update), the app shows the EULA/Disclaimer and requires agreement before entering the main window; it can be reviewed again in Settings.

### Before You Start

1. Install Steam and Wallpaper Engine and subscribe to the Workshop wallpapers you want to process.
2. Download the latest build from [Releases](https://github.com/mocssd/NekoPKG/releases). The recommended full package is `NekoPKG-v1.3.0-win-x64.zip` (includes `NekoPKG.exe`, `RePKG.exe` and documentation). You may also download `NekoPKG.exe` alone and let the app obtain the missing component when prompted.
3. Extract the files to a folder where you have write permission and run `NekoPKG.exe`. `RePKG.exe` must be in the same folder as `NekoPKG.exe`.
4. On a shared computer or if the release folder is broadly writable, consider tightening its ACL in File Properties → Security so only your account can write to it; this helps prevent other accounts from replacing `RePKG.exe` or the local trusted records. Back up the folder before changing permissions.

### Usage

1. Read and accept the EULA/Disclaimer on first launch to enter the main window.
2. The app automatically detects Steam, Wallpaper Engine and the Workshop directory. If detection fails, specify the Wallpaper Engine installation directory, Workshop directory or a Steam library directory manually in Settings.
3. Click cards in the wallpaper library to select multiple wallpapers (click again to deselect; the default filter is Scene, and Video / All remain available): "Add to queue" only adds the selected scene wallpapers to one queue so you can start it manually on the Extraction Queue page, while "Extract images" opens a confirmation dialog and then queues and starts extraction immediately. To browse or copy video wallpapers separately, open Video Library: click cards to select multiple videos; with one selected, click "Extract video" to choose a destination and file name, while selecting several lets you choose a destination folder and batch-copy them with their original file names. The bottom panel shows overall progress and remembers the last saved destination. You can also switch to Manual PKG Extraction for local `.pkg` / `.mpkg` files (multiple selection and multi-file drop are supported). The Extraction Queue page shows per-item and overall progress and lets you cancel, retry failed items or clear records.
4. Settings lets you change the default output directory, Images Only mode, theme, UI language and the startup animation toggle, check component status, view the detection log and export a diagnostic bundle.
5. Click "Check for updates" to check for a newer release. Click "Check engine and components" to re-verify the local component and check for an upstream component update.
6. If extraction fails, retry the failed items or export a diagnostic bundle from the failure dialog. The ZIP bundle is saved to a local location you choose and is never uploaded automatically.

### Privacy and Network Access

- No personal data is collected or uploaded. There is no telemetry, analytics, account system or advertising.
- Settings are stored locally in `%LOCALAPPDATA%\NekoPKG\settings.json`; hashes of a user-approved newer component are stored in `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`.
- A diagnostic bundle is generated and saved locally only when you choose to export it; it is never uploaded and does not contain wallpaper or PKG file contents. Settings and logs stay on your machine.
- Network access occurs only for manual update checks (`api.github.com`), downloads of the default or a newer component after confirming the disclaimer (`github.com` / `*.githubusercontent.com`), and upstream component version checks (`api.github.com`).
- Startup scans and regular use do not perform unrelated network access. See the [Privacy Notice](legal/PRIVACY.md) for details.

### License and Notices

- This is an independent, unofficial tool and is not affiliated with, endorsed by or authorized by Valve, Steam, Wallpaper Engine or their affiliates.
- The tool is free of charge. The only official release channel is GitHub `mocssd/NekoPKG`; reposts, file-hosting mirrors, modified builds, bundles and paid versions are unofficial.
- Original parts are licensed under **CC BY-NC 4.0**. Non-commercial reuse and modification are allowed if `mocssd` attribution, the original repository link and the license notice are retained. Commercial use is prohibited. Modified builds are the sole responsibility of their authors.
- The core unpacking component `RePKG.exe` is provided by NotScuffed under the MIT License and is not subject to the non-commercial restriction above.
- NekoPKG does not provide, host or distribute Workshop or third-party wallpaper content. Users are responsible for confirming the source and usage rights of any content and must not distribute unlawful or infringing material.
- Full documents:
  - [LICENSE](LICENSE) (CC BY-NC 4.0)
  - [Attribution and Reuse Notice](legal/NOTICE.md)
  - [EULA and Disclaimer](legal/DISCLAIMER.md)
  - [Privacy Notice](legal/PRIVACY.md)
  - [Third-Party and Open-Source Notices](legal/THIRD_PARTY_NOTICES.md)

### Build and Run

Requirements: Windows 10 / 11 x64, .NET SDK 10 (build) or .NET 10 Desktop Runtime (run the published build).

```powershell
dotnet build .\src\NekoPKG\NekoPKG.csproj -c Release

dotnet publish .\src\NekoPKG\NekoPKG.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\release
```

During build/publish, root-level `vendor\repkg\RePKG.exe` is copied next to `NekoPKG.exe` in the output directory. Build outputs such as `bin/` and `obj/` are not committed.

### Repository Layout

```text
NekoPKG/
├─ src/NekoPKG/                    WPF project (all source and resources)
│  ├─ NekoPKG.csproj
│  ├─ App.xaml / App.xaml.cs       Entry point and first-run license gate
│  ├─ MainWindow.xaml(.cs)         Main window
│  ├─ app.manifest
│  ├─ Views/                       License, update, component prompt, download, internal message, batch completion and extraction result dialogs
│  │  ├─ AppMessageDialog.xaml(.cs)
│  │  ├─ BatchCompletedDialog.xaml(.cs)
│  │  ├─ ComponentDownloadDialog.xaml(.cs)
│  │  ├─ EulaDialog.xaml(.cs)
│  │  ├─ ExtractionFailedDialog.xaml(.cs)
│  │  ├─ RepkgUpdateDialog.xaml(.cs)
│  │  └─ UpdateDialog.xaml(.cs)
│  ├─ Models/                     Wallpaper, extraction job and failure models
│  ├─ Localization/               Simplified Chinese and English UI strings (embedded JSON)
│  ├─ Services/                    Detection, settings, localization, queue log, diagnostic bundle, update and component services
│  ├─ Themes/Styles.xaml           Light / dark themes and control styles
│  └─ Assets/                      Original mascot art, banner and app icon
├─ vendor/repkg/RePKG.exe          Bundled third-party RePKG.exe (MIT, unmodified)
├─ legal/                          EULA, privacy notice, third-party and attribution notices
├─ tools/stamp_assets.py           Asset maintenance script
├─ .github/SECURITY.md             Security reporting policy
├─ LICENSE                         CC BY-NC 4.0 legal code
├─ CHANGELOG.md                    Changelog
├─ SHA256SUMS                      Source and documentation checksum manifest
├─ .gitignore
├─ .gitattributes
└─ README.md                       This file
```

### Repository and Releases

- Repository: <https://github.com/mocssd/NekoPKG>
- Releases: <https://github.com/mocssd/NekoPKG/releases>