# 更新日志

## v1.3.0 — 2026-12-24

### 新功能
- 新增「视频库」页面与侧边导航：采用与壁纸库一致的卡片网格展示 Wallpaper Engine 视频类壁纸的预览图、标题、来源、大小与文件路径，不调用系统播放器；点击卡片可连续多选（再次点击取消），壁纸库仍保留「视频」分类且默认显示「场景」。
- 新增视频复制提取：选中 1 个视频时点击「提取视频」由用户在系统保存对话框自行选择保存位置和文件名；选中多个时选择保存文件夹，按原文件名批量复制（同名自动追加序号）并弹出内部确认。复制异步进行并显示总体进度、支持取消，先写入目标目录下的临时文件，成功后再替换目标文件，取消或失败不会破坏目标位置已有文件；最近一次成功保存的目录写入设置，作为下次默认位置并显示在视频库底部。
- 壁纸库支持点击卡片多选或取消多选（无需多选按钮或修饰键）：连续点击可选中多张壁纸，再次点击取消；卡片显示勾选状态，底部操作栏显示已选数量、可提取数量与输出目录。
- 「加入队列」会把所有选中的场景壁纸一次性加入同一队列并清空选择，不自动开始提取，需到「提取队列」手动点击开始；「提取图片」先弹出内部主题确认弹窗，确认后把选中的场景壁纸加入队列、切换到队列页并直接开始提取，已处于等待/运行状态的项目自动跳过。
- 新增「提取队列」页与批处理队列：提取单张、全部场景或手动多选 PKG/MPKG 时自动入队并按顺序执行，显示逐项进度与总体进度条；支持取消当前任务、重试失败项、清理已完成/已取消项，并支持 `ExtractJob` 状态实时刷新与侧边栏待处理徽标；队列运行时仍可继续添加任务。
- 新增启动动画与设置开关：默认开启猫娘主题开场动画与进度条，播放期间点击或按 Esc / 空格 / 回车可跳过；在「设置与诊断」中可随时关闭，关闭后下次启动直接进入主界面。
- 新增内部主题弹窗 `AppMessageDialog` 统一消息与确认提示，替换全部系统 `MessageBox`（全部提取确认、手动 PKG 输出覆盖确认、多文件确认与未处理异常提示），适配浅色 / 深色主题与中英文界面。
- 新增批处理完成弹窗 `BatchCompletedDialog`：队列全部成功后显示成功项数、提取图片数、用时与输出目录，并可一键打开输出目录；若存在失败项继续由 `ExtractionFailedDialog` 展示详情与重试。
- 新增提取失败提示弹窗 `ExtractionFailedDialog`：展示失败项、输入 / 输出路径与错误原因，支持重试失败项（队列来源）与导出诊断包（导入或队列失败均可）。
- 新增本地诊断包服务 `DiagnosticPackageService`：由用户主动导出 ZIP，包含 `README.txt`、`report.txt`、`settings.json`、`scan.log`、`queue.txt`、`extraction.log`；全程本地生成、不上传，不包含壁纸或 PKG 文件本体。
- 新增界面本地化框架 `LocalizationService` 与 `Localization/zh-CN.json`、`en-US.json`：设置页可即时切换简体中文 / English，主界面、全部弹窗、提取失败提示、设置页引擎状态卡、忙碌遮罩、组件 / 更新提示、错误信息、检测与提取日志均随语言切换；英文 EULA 注明中文版本为准。
- 手动 PKG/MPKG 提取支持一次选择或拖入多个文件，多文件按文件名输出到各自子目录（重名自动追加后缀）；输入框、状态与日志同步适配。

### 修复
- 修复队列完成统计包含历史已完成/失败任务的问题：现在只统计本次运行的任务。
- 修复原有多处确认与消息提示使用系统默认 `MessageBox`、与主题和中英文界面不一致的问题：统一替换为应用内主题弹窗 `AppMessageDialog`。
- 修复视频类壁纸仅依赖 `project.json` 的 `file` 字段、字段缺失或缺少 `project.json` 时视频库漏识别的问题：新增顶层视频文件兜底查找，并优先选择非 `preview*` 文件。
- 修复批处理队列与手动导入 / 扫描互斥不完整的问题：队列启动、重试与启动前检测均受忙碌状态保护；队列与导入壁纸编辑器使用独立取消令牌，取消导入不再取消队列任务，取消队列也不再影响导入；「提取全部」入队后清空选择，队列启动 / 结束同步刷新底部操作按钮，队列运行中导入被拦截时给出明确提示。
- 修复切换语言后设置页引擎状态卡（状态、路径、元信息与哈希提示）和忙碌遮罩文案不随语言刷新的问题：从最近一次检测结果统一重绘，并记录当前忙碌模式与导入任务标题。
- 修复队列运行中 `RePKG.exe` 缺失且用户拒绝下载时，每个等待任务重复弹下载确认的问题：本轮只确认一次，拒绝后把当前与剩余等待任务统一标记失败并进入一次失败汇总。
- 修复 `CHANGELOG.md` v1.2.0 中 EULA 版本写作 v1.2 与 `Eula.Version = "1.4"` 不一致的问题；历史条目中的源码路径按当时结构注明；`README.md` 增补发布目录 ACL 收紧建议，消除免责声明的悬空引用。

### 改进
- 壁纸库默认分类改为「场景」，仍可切换「全部 / 视频 / 网页 / 其他」。
- 「导入壁纸编辑器」「打开源目录」仅在选择单张壁纸时可用；多选时按钮禁用并提示一次仅支持 1 个场景壁纸导入。
- `WorkshopScanner` 增强视频查找：读取目录内安全相对路径，优先使用 `project.json` 的 `file` 字段，缺失时在条目顶层查找常见视频格式；没有 `project.json` 但存在视频文件时也可识别为视频壁纸。
- 本地化服务层日志（`RepkgRunner`、`ThirdPartyGuard`、`GitHubUpdateService`、`RepkgDownloader`、`RepkgTrustStore`、`SteamDetector`、`WorkshopScanner`）并补充英文条款与提示文案。
- 新增设置字段 `LastVideoExportDirectory`、`Language` 与 `EnableStartupAnimation`（默认 `zh-CN`、开启）；双语文案扩展至各 594 个键且键集一致，诊断包仅保存到用户选择的本机位置。
- 同步更新 `README.md`、`CHANGELOG.md`、`legal/PRIVACY.md` 与版本号至 v1.3.0，补充视频库、视频复制提取、默认场景分类与内部弹窗说明。

### 文档与仓库结构
- `README.md` 改为中英文双语，精简为功能、使用、隐私、许可、构建与仓库说明；移除内部安全实现细节与素材底层元数据描述。
- 法律与声明文档统一放入 `legal/`（`DISCLAIMER.md`、`PRIVACY.md`、`THIRD_PARTY_NOTICES.md`、`NOTICE.md`），根目录保留 `LICENSE`、`CHANGELOG.md`、`SHA256SUMS`；新增 `.github/SECURITY.md`。
- 第三方组件 `RePKG.exe` 迁移至 `vendor/repkg/RePKG.exe`，构建和发布时自动复制到 `NekoPKG.exe` 同目录。
- WPF 项目源码与资源统一收拢至 `src/NekoPKG/`，弹窗迁至 `src/NekoPKG/Views/`（命名空间 `NekoPKG.Views`）；`vendor/`、`legal/`、`tools/`、`.github/` 与根目录文档保持原位；同步更新 `NekoPKG.csproj` 的 `RePKG.exe` 相对路径、README 构建命令与结构说明、`tools/stamp_assets.py` 资源路径、法务文档中的源码路径与 `SHA256SUMS`。

## v1.2.0 — 2026-12-19

### 组件下载与校验
- 新增 `ComponentDownloadDialog`：当启动检测、手动“重新检测引擎”或提取前检测发现 `RePKG.exe` 缺失、SHA-256 不匹配或版本不一致时，弹出与主题一致的说明窗口，写明异常原因、官方来源、安全校验、备份策略、第三方许可与隐私说明。
- 新增 `Services/RepkgDownloader.cs`（v1.3.0 起收拢至 `src/NekoPKG/Services/RepkgDownloader.cs`）：仅在用户点击“下载并安装”后，从 GitHub 官方 Release（`notscuffed/repkg` 的 `v0.4.0-alpha`）下载 `RePKG.zip`；先在内存中校验压缩包 SHA-256，再仅读取并校验 `RePKG.exe` 的 SHA-256，两项全部通过后才安装到程序目录。
- 安装前自动将已有 `RePKG.exe` 备份为 `RePKG.exe.bak`（重名时追加时间戳）；下载中断、校验失败或无写入权限时中止并可重试，失败会回滚备份，不留下半成品文件。
- 检测失败时不再调用异常/被替换的 `RePKG.exe`；提取/手动提取/导入前会重新校验组件，如仍不可用会弹出下载确认窗口。
- 修复组件校验、创意工坊路径解析、「仅保留图片」清理范围、手动提取覆盖确认、检测并发与设置同步等边界问题。
- 修复提取结果图片数量统计：输出目录中原有且未被本次提取更新的图片不再计入“本次得到/生成”的数量，重复提取覆盖的图片仍会正确计数。
- 应用清单显式声明 `asInvoker` 普通用户权限运行。
- 下载弹窗支持进度条、阶段提示、取消下载、失败原因与重试，适配浅色/深色主题。

### 检查更新
- 重做“检查更新”交互：检查完成后弹出内置 `UpdateDialog`，展示“发现新版本，版本号为 vX.Y.Z”、修复内容、仓库地址与更新下载链接；仓库地址和下载链接可点击跳转，底部提供“明白”与“前往 GitHub 发布页”。
- `GitHubUpdateService` 新增 Release 附件解析，优先选择安装包下载链接（无可用附件时回退到 Release 发布页）；仅允许 `https://github.com` 官方链接，且仍不自动下载或执行更新。
- 已是最新版本、暂无 Release 或检查失败时同样使用内置弹窗反馈；移除设置页内嵌的旧版更新说明面板。

### 第三方组件自动获取与新版本提示
- `0.4.0` 的 `RePKG.zip` 与 `RePKG.exe` SHA-256 基准已内置于 `NekoPKG.exe`；组件检测与自动修复只信任内置基准或用户确认后本机记录的新版本哈希，不再读取磁盘哈希清单。
- 组件缺失、SHA-256 不匹配或版本不一致时，`ComponentDownloadDialog` 会先展示“请注意……”第三方组件免责声明，用户点击“我已知晓，继续下载”后才从 GitHub 官方 Release 下载并校验默认组件 `RePKG 0.4.0`；明确 `RePKG 0.4.0` 为默认组件，其压缩包与可执行文件 SHA-256 基准内置于 `NekoPKG.exe`，不读取磁盘校验文件，也不从网络获取校验值。保留“暂不下载”、取消下载、失败重试、`.bak` 备份、失败回滚与“前往 GitHub 发布页”入口。
- 新增 `Services/RepkgReleaseService.cs`（v1.3.0 起收拢至 `src/NekoPKG/Services/RepkgReleaseService.cs`）：点击“检测引擎与组件”时查询 `notscuffed/repkg` 最新 Release（只读匿名 HTTPS GET，仅允许 GitHub 官方附件域名），与当前记录的最高可信版本比较。
- 新增 `RepkgUpdateDialog`：检测到上游新版本时显示“检测到新版本，版本号为 X 版本，是否前往下载”，提供“暂不更新”“前往 GitHub 发布页”“前往下载”；点击“前往下载”后切换为“请注意……”第三方组件免责声明，确认后才进入下载流程。
- 新增 `Services/RepkgTrustStore.cs`（v1.3.0 起收拢至 `src/NekoPKG/Services/RepkgTrustStore.cs`）：用户确认下载新版本成功后，在本机计算并记录压缩包与 `RePKG.exe` 的 SHA-256、版本、来源地址与时间至 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`；后续 `ThirdPartyGuard` 同时接受内置 `0.4.0` 基准与该本地记录。新版本哈希不等同于开发者签名或安全审计结论。
- 设置页按钮改为“检测引擎与组件”，同步更新组件说明、联网场景、隐私说明、使用许可与免责声明至 v1.4（`Eula.Version = "1.4"`）及 README、CHANGELOG、`legal/THIRD_PARTY_NOTICES.md`。
- 修复正式版 `app.manifest` 中 `<trustInfo>` 缺少 `<requestedPrivileges>` 导致 Windows Side-by-Side 启动失败的问题。

### 隐私、许可与文档
- 隐私说明与设置页同步更新为两项用户主动联网操作：检查更新（`api.github.com`）与确认后的组件下载（`github.com` / `*.githubusercontent.com`）；启动与日常使用仍不联网，不收集、不上传任何隐私数据。
- 使用许可与免责声明升级为 v1.4（EULA 版本 `1.4`）：补充组件下载的触发条件、双重 SHA-256 校验、`.bak` 备份与第三方下载源说明。
- 更新 `README.md`、`legal/PRIVACY.md`、`legal/DISCLAIMER.md`、`legal/THIRD_PARTY_NOTICES.md` 与设置页文案；版本号升级至 v1.2.0。

## v1.1.0 — 2026-12-19

### 界面与体验
- 新增深色模式：支持「自动（08:00–18:00 浅色，18:00–08:00 深色）」「浅色」「深色」三种模式，手动切换立即生效并持久化。
- 侧边栏猫娘气泡台词改为每次启动随机抽取且不与上次重复。
- 设置页新增「外观主题」「检查更新与隐私」卡片，署名与版权信息展示更清晰。
- 所有界面移除内部工具来源标注，统一为项目专属原创视觉素材说明。

### 功能与安全
- 新增 GitHub 官方 Release API 检查更新：仅用户点击时联网，显示最新版本、发布说明摘要并可跳转 GitHub 发布页。
- 新增第三方组件 `RePKG.exe` 完整性检测：校验版本与 SHA-256，缺失或被修改时给出警告。
- 新增 `Services/AppInfo.cs`（v1.3.0 起收拢至 `src/NekoPKG/Services/AppInfo.cs`）统一管理作者、版本、仓库与许可信息。
- 隐私说明正式落地：仅更新检查服务使用网络，且不发送任何本机数据（详见 `PRIVACY.md`）。

### 版权、授权与文档
- 采用 CC BY-NC 4.0（Creative Commons Attribution-NonCommercial 4.0 International）许可：允许非商业二次开发，禁止商业用途，二次开发须保留 `mocssd` 署名、水印与许可声明，作者不对二次开发负责。
- 新增 `LICENSE`、`legal/NOTICE.md`、`legal/PRIVACY.md`、`CHANGELOG.md`、`.gitattributes`、`SHA256SUMS`。
- 所有 `.cs` / `.xaml` 源文件加入 `mocssd` 版权头；界面、PNG 与 `app.ico` 加入 `@mocssd` 署名水印与版权元数据。
- 使用许可与免责声明升级为 v1.1：补充 GUI 与第三方组件定位、永久免费与唯一 GitHub 渠道、非商业二次开发与署名、隐私和联网说明、赔偿条款等。

## v1.0.0 — 2026-12-19

- 首次发布：现代分层检测 Steam / Wallpaper Engine、创意工坊壁纸库、单张/批量提取、PKG/MPKG 手动提取、设置与诊断。
- 首次启动弹出《使用许可与免责声明（v1.0）》；设置页可复查。
- 界面采用紫粉配色与猫娘立绘；调用同目录第三方 `RePKG.exe`（MIT）。