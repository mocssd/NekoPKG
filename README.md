# NekoPKG 猫娘壁纸工坊

[简体中文](https://github.com/mocssd/NekoPKG/blob/main/README.md) | [English](https://github.com/mocssd/NekoPKG/blob/main/README.en.md)

NekoPKG 是一个 Windows 桌面工具，用于扫描 Wallpaper Engine 创意工坊壁纸，并通过第三方 `RePKG.exe` 提取壁纸资源。界面与检测逻辑均为原创实现，核心解包功能由 NotScuffed 的 MIT 开源组件提供。

当前版本：**v1.3.1**

### 界面演示

#### 壁纸库

默认分类为「场景」，连续点击卡片即可多选；底部操作栏提供「加入队列」「导入壁纸编辑器」与「提取图片」。

![壁纸库](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/wallpaper-library-zh.png)

#### 视频库

卡片网格展示 Wallpaper Engine 视频类壁纸，不调用播放器；点击卡片可多选，支持单个提取或批量复制。

| 视频库卡片网格 | 点击多选 |
| --- | --- |
| ![视频库卡片网格](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/video-library-zh.png) | ![视频多选](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/video-multiselect-zh.png) |

#### 批量队列

在壁纸库选择壁纸后点击「加入队列」，到「提取队列」按顺序执行；页面显示当前项与总体进度，并支持取消、重试失败项与清理已完成项。

![批量队列](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/batch-queue-zh.png)

#### 设置与诊断

外观主题、界面语言、启动动画开关、更新检查、环境检测摘要复制、诊断包导出与法律文档入口集中在此；底部提供「使用许可」「免责声明」「开源许可」「隐私协议」四个按钮，正文随时可查看。

![设置与诊断](https://raw.githubusercontent.com/mocssd/NekoPKG/main/screenshots/settings-zh.png)

### 主要功能

- **壁纸库**：自动扫描 Steam / Wallpaper Engine 创意工坊订阅；支持全部 / 场景 / 视频 / 网页 / 其他分类（默认显示「场景」）、关键词搜索、点击卡片多选（再次点击取消）、打开源目录与导入壁纸编辑器。
- **视频库**：用与壁纸库一致的卡片网格展示 Wallpaper Engine 视频类壁纸（如导演剪辑版电影、漫剧等），只展示标题、来源、大小与文件路径，不调用系统播放器。点击卡片可连续多选（再次点击取消）；选中 1 个时点击「提取视频」自行选择保存位置和文件名，选中多个时选择保存文件夹并按原文件名批量复制（同名文件自动追加序号）。复制过程显示总体进度、支持取消，先写入临时文件，取消或失败不会破坏目标位置已有文件；最近一次成功保存的位置会写入本机设置并作为下次默认位置。
- **批处理队列**：在壁纸库连续点击卡片可多选；点击「加入队列」会把所选场景壁纸一次性加入同一队列但不自动开始，需到「提取队列」手动点击开始；点击「提取图片」会先弹出内部确认弹窗，确认后直接入队并开始提取。全部场景或手动 PKG 也可加入队列，按顺序执行并显示逐项进度与总体进度条；支持取消当前任务、重试失败项、清理已完成项，队列运行时仍可继续添加任务。队列全部成功后弹出完成窗口，显示成功项数、图片数、用时与输出目录，并可一键打开输出目录。
- **统一的内部主题弹窗**：消息与确认提示统一使用应用内主题弹窗，适配浅色 / 深色主题与中英文界面；提取选中确认、全部提取确认、手动输出覆盖确认、多文件确认和未处理错误提示不再使用系统默认弹窗。
- **提取失败提示与诊断包**：提取失败时弹出说明窗口，展示失败项、输入/输出路径与错误原因，可一键重试失败项或导出诊断包。诊断包 ZIP 全程在本机生成、不会自动上传；导出时自动脱敏，本地路径替换为 `<REDACTED_PATH>`，用户名与机器名分别替换为 `<USER>` 与 `<HOST>`。诊断包包含报告、设置、扫描日志、队列与提取日志，便于排查问题；设置页可直接导出诊断包、打开本地数据文件夹，并一键复制环境检测摘要。
- **PKG / MPKG 手动提取**：支持点击或拖拽一个或多个 `.pkg` / `.mpkg` 文件；`.mpkg` 会先复制为临时 `.pkg` 处理，不修改原文件。多文件时按文件名输出到各自子目录。
- **仅保留图片**：提取后仅清理本次新生成的中间文件，不删除输出目录中原有文件（可在设置中关闭；导入壁纸编辑器时保留完整工程文件）。
- **启动动画与开关**：启动时播放猫娘主题开场动画（点击或按 Esc / 空格 / 回车可跳过）；可在「设置与诊断」中关闭，默认开启，关闭后下次启动直接进入主界面。
- **中英文界面**：支持简体中文与 English 即时切换；设置、弹窗、组件提示、错误信息与提取日志均随语言切换。
- **深色模式与可点击猫娘台词**：支持自动 / 浅色 / 深色主题，深色主题采用柔和的深灰蓝配色；启动时随机显示一句中英文侧边栏台词，点击猫娘气泡可按顺序切换下一句并播放点击音效。
- **检查更新**：仅在点击时访问 GitHub 官方 Release API，弹出内置窗口展示新版本、更新说明、仓库地址与下载链接；不会自动下载或自动执行更新。
- **第三方组件检测**：本地校验 `RePKG.exe` 的存在性、版本与 SHA-256；`RePKG 0.4.0` 为默认组件，其压缩包与可执行文件 SHA-256 基准内置于 `NekoPKG.exe`。缺失或校验异常时先展示第三方组件免责声明，确认后才会从 GitHub 官方 Release 下载、双重校验、备份并安装（失败回滚）。
- **上游组件新版本提示**：点击「检测引擎与组件」查询 `notscuffed/repkg` 最新 Release；发现新版本时提示版本号，用户确认免责声明后才下载，并将本机计算的哈希记录到 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`。
- **首次使用许可**：首次启动（或许可版本升级后）展示《使用许可与免责声明》，必须阅读并同意后才能进入主界面；可在「设置与诊断」底部通过四个独立按钮复查使用许可、免责声明、开源许可与隐私协议。
- **设置与诊断**：集中管理输出目录、仅保留图片、外观主题、界面语言与启动动画开关；环境检测以摘要卡片展示并支持一键复制（下方保留完整检测日志）；提供导出诊断包与打开本地数据文件夹按钮，并内置主题内的法律文档弹窗。

### 使用前准备

1. 安装 Steam 与 Wallpaper Engine，并订阅需要的创意工坊壁纸。
2. 从 [Releases](https://github.com/mocssd/NekoPKG/releases) 下载最新版本：推荐完整压缩包 `NekoPKG-v1.3.1-win-x64.zip`（内含 `NekoPKG.exe`、`RePKG.exe` 与文档）；也可只下载 `NekoPKG.exe`，缺少组件时按提示获取。
3. 解压到你有写入权限的目录并运行 `NekoPKG.exe`。`RePKG.exe` 需要与 `NekoPKG.exe` 位于同一目录。
4. 如多人共用电脑或发布目录权限较宽，建议在文件属性 → 安全中收紧发布目录 ACL，仅允许当前账户写入，避免其他账户替换 `RePKG.exe` 或本地可信记录；操作前请先备份。

### 使用说明

1. 首次启动时阅读并同意《使用许可与免责声明》，进入主界面。
2. 程序自动检测 Steam、Wallpaper Engine 与创意工坊目录；如未找到，可在「设置与诊断」中手动指定安装目录、创意工坊目录或 Steam 库目录。
3. 在壁纸库连续点击卡片可多选（再次点击取消；默认筛选「场景」，仍可切到「视频」或「全部」）：点击「加入队列」仅将所选场景壁纸一次性加入队列，之后到「提取队列」手动点击开始；点击「提取图片」会弹出确认弹窗，确认后直接加入队列并开始提取。需要单独查看或复制视频类壁纸时切换到「视频库」：点击卡片可连续多选，选中 1 个时点击「提取视频」自行指定保存位置和文件名，选中多个时选择保存文件夹后按原文件名批量复制，底部会显示总体进度并记录最近一次保存位置。也可切换到「PKG 手动提取」处理本地 `.pkg` / `.mpkg` 文件（支持多选与拖入多个文件）；在「提取队列」页查看逐项与总体进度，可取消、重试失败项或清理记录。
4. 在「设置与诊断」中可更改默认输出目录、仅保留图片、主题模式、界面语言与启动动画开关，检查组件状态，复制环境检测摘要，查看检测日志并导出诊断包（自动脱敏），打开本地数据文件夹，以及通过底部四个按钮查看使用许可、免责声明、开源许可与隐私协议。
5. 点击「检查更新」查看新版本；点击「检测引擎与组件」可重新校验本地组件并检查上游新版本。
6. 如提取失败，可在失败提示窗口中重试失败项或导出诊断包；诊断包 ZIP 保存在你选择的本机位置，导出时自动脱敏本地路径、用户名与机器名，不会自动上传。

### 隐私与联网

- 不收集、不上传任何个人隐私数据；无遥测、无统计、无账号、无广告。
- 设置仅保存在本机 `%LOCALAPPDATA%\NekoPKG\settings.json`；确认下载的新版本组件哈希保存在 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`。
- 诊断包仅在你主动导出时于本机生成并保存到你选择的位置，不上传、不包含壁纸或 PKG 文件本体；导出时自动脱敏本地路径（`<REDACTED_PATH>`）、用户名（`<USER>`）与机器名（`<HOST>`），设置与日志保存在本机内存及设置文件中。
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
│  ├─ Views/                       许可、更新、组件提示、下载、内部消息、提取结果与法律文档弹窗
│  │  ├─ AppMessageDialog.xaml(.cs)
│  │  ├─ BatchCompletedDialog.xaml(.cs)
│  │  ├─ ComponentDownloadDialog.xaml(.cs)
│  │  ├─ EulaDialog.xaml(.cs)
│  │  ├─ ExtractionFailedDialog.xaml(.cs)
│  │  ├─ LegalDocumentDialog.xaml(.cs)
│  │  ├─ RepkgUpdateDialog.xaml(.cs)
│  │  └─ UpdateDialog.xaml(.cs)
│  ├─ Models/                     壁纸数据模型、提取任务与失败信息
│  ├─ Localization/               简体中文与英文界面文案（嵌入资源 JSON）
│  ├─ Services/                    检测、设置、本地化、队列日志、诊断包脱敏、法律文档、更新与组件校验服务
│  ├─ Themes/Styles.xaml           浅色 / 深色主题与控件样式
│  └─ Assets/                      原创立绘、横幅、应用图标与气泡点击音效
├─ vendor/repkg/RePKG.exe          第三方核心解包组件 RePKG.exe（MIT，原样随附）
├─ legal/                          使用许可、隐私说明、第三方许可与署名规范
├─ tools/stamp_assets.py           资源维护脚本
├─ .github/SECURITY.md             安全问题反馈方式
├─ LICENSE                         CC BY-NC 4.0 许可正文
├─ CHANGELOG.md                    更新日志
├─ SHA256SUMS                      源码与文档哈希清单
├─ .gitignore
├─ .gitattributes
├─ README.md                       本说明（简体中文）
├─ README.en.md                    English documentation
└─ screenshots/                    README 界面演示截图
```

### 仓库与发布

- 仓库：<https://github.com/mocssd/NekoPKG>
- 发布页：<https://github.com/mocssd/NekoPKG/releases>