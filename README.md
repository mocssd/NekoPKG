# NekoPKG 猫娘壁纸工坊 v1.1.0

> **使用前必读：免责声明与合规提示**
>
> - 本项目是**独立、非官方**的本地壁纸文件格式解析辅助工具（GUI 外壳），**不提供、不收录、不托管、不分发、不推广**任何 Wallpaper Engine 创意工坊壁纸、图片、视频、模型或其他内容，与 Valve、Steam、Wallpaper Engine 及其关联方**无任何隶属、合作或授权关系**。
> - **核心的提取/解包功能由第三方组件 `RePKG.exe`（NotScuffed，MIT License）实现**，作者只提供图形界面、检测逻辑与调用封装，不控制也不保证第三方组件的行为与输出。
> - **本工具永久免费**，无付费版、订阅或激活码；**唯一官方发布渠道为 GitHub（`mocssd`）**，任何其他渠道（转载、网盘、修改版、捆绑包、收费版）均为盗版 / 非官方版本，作者不承担任何责任。
> - Wallpaper Engine 创意工坊中的部分内容可能包含**限制级、成人向、暴力、恐怖或其他敏感内容**，也可能受著作权、商标权、肖像权、隐私权等权利保护。该等内容由原发布者独立创作、上传并自行承担责任，**与本工具作者无关**。
> - **严禁**将解包所得内容用于传播、发布、上传、分享、出售、出租、二次分发、公开演示或商业利用；**严禁**传播淫秽色情、暴力恐怖或其他违法不良信息，尤其**严禁向未成年人传播**。
> - **本工具不收集、不上传任何个人隐私数据**；唯一联网行为是用户主动点击“检查更新”时访问 GitHub 官方 API（详见 [PRIVACY.md](PRIVACY.md)）。
> - **版权许可**：原创部分采用 **CC BY-NC 4.0**，允许非商业二次开发，但必须保留 `mocssd` 署名、水印与许可声明；**禁止商业用途**；二次开发/修改版由修改者自行负责，作者不提供担保或支持。详见 [LICENSE](LICENSE) 与 [NOTICE](NOTICE)。
> - **首次启动**必须阅读并同意完整《使用许可与免责声明（v1.1）》后才能进入主界面；可在「设置与诊断」中随时复查。完整条款见 **[DISCLAIMER.md](DISCLAIMER.md)**。本声明不构成法律意见。

一个现代检测、二次元猫娘界面的 Wallpaper Engine 壁纸提取工具：调用同目录 `RePKG.exe` 作为核心解包引擎，支持深色模式、随机猫娘台词、GitHub 更新检查与第三方组件完整性校验。

## 功能特性

- **壁纸库**：自动扫描 Wallpaper Engine 创意工坊订阅；分类筛选（全部 / 场景 / 视频 / 网页 / 其他）、关键词搜索、点击选中、提取单张场景壁纸、一键全部提取场景壁纸、打开源目录、导入壁纸编辑器。
- **PKG / MPKG 手动提取**：点击或拖拽 `.pkg` / `.mpkg` 文件即可解包，不依赖 Steam 检测；`.mpkg` 会先复制为临时 `.pkg` 再交给 RePKG，不修改原文件。
- **仅保留图片**：提取后自动清理 `.tex` / `.tex-json` / `.json` / `.frag` / `.vert` / `.glsl` 等中间文件（可在设置中关闭；导入壁纸编辑器时会保留完整工程文件）。
- **深色模式**：支持「自动（08:00–18:00 浅色，18:00–08:00 深色）」「浅色」「深色」；手动切换立即生效并持久化。
- **随机猫娘台词**：侧边栏气泡每次启动随机显示一条台词，并避免连续两次重复。
- **检查更新**：在「设置与诊断」中点击“检查更新”，通过 GitHub 官方 Release API 获取最新版本、发布说明摘要并可跳转发布页；不会自动后台联网。
- **第三方组件检测**：本地校验 `RePKG.exe` 是否存在、版本号与 SHA-256；缺失或被修改时给出明确警告。
- **设置与诊断**：默认输出目录、仅保留图片开关、手动指定目录、检测路径、RePKG 版本、检测日志、许可状态。
- **首次使用许可**：首次启动（或许可版本更新后）弹出《使用许可与免责声明》，必须勾选确认并同意后才能进入；不同意直接退出，不写入同意记录。同意状态保存在 `%LOCALAPPDATA%\NekoPKG\settings.json`，后续启动自动跳过，设置页可随时复查。
- **二次元猫娘界面**：紫粉渐变视觉风格，界面立绘、吉祥物、空状态、加载图、顶部横幅与应用图标均为项目专属原创视觉素材（含 `@mocssd` 水印）。

## 现代检测方式（不再依赖旧注册表键）

旧版 GUI 只检查 `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 431960`，新版 Steam / Wallpaper Engine 已不再写这个键，因此会误报“未安装”。NekoPKG 改为分层检测：

1. **Steam 根目录**：运行中的 `steam.exe` 进程路径 → `HKCU\Software\Valve\Steam`（`SteamPath` / `SteamExe`）→ `HKLM\...\Valve\Steam` 的 `InstallPath` → 默认安装路径 → 各固定磁盘的 `Steam` / `Program Files\Steam` / `Games\Steam` 候选目录。
2. **Steam 库**：解析每个 Steam 目录下的 `steamapps\libraryfolders.vdf`（兼容新旧两种格式）和 `config\libraryfolders.vdf`，并对其它磁盘的 `SteamLibrary` 做兜底扫描，自动支持多库。
3. **Wallpaper Engine 安装位置**：在每个 Steam 库中读取 `steamapps\appmanifest_431960.acf` 的 `installdir` 与 `buildid`；若没有，则从运行中的 `wallpaper64` / `wallpaper32` 进程反推；旧卸载键只作为最后的兜底线索。
4. **创意工坊目录**：汇总每个库的 `steamapps\workshop\content\431960`，也会从 Wallpaper Engine 安装目录自动推导 `steamapps\workshop\content\431960`。
5. **手动指定兜底**：在「设置与诊断」中可以手动指定 `wallpaper_engine` 安装目录、创意工坊 `431960` 目录或任意 Steam 库目录，程序会自动识别并立即重新扫描。
6. **壁纸识别**：读取每个订阅目录的 `project.json`（标题、类型、预览图、描述），并识别 `scene.pkg` / 其它 `.pkg`；同时会扫描 Wallpaper Engine 的 `projects\myprojects` 本地工程。检测与扫描结果会完整写入「设置与诊断 → 检测日志」。

## 版权、许可与二次开发

- 原创部分采用 **CC BY-NC 4.0**（Creative Commons Attribution-NonCommercial 4.0 International）：允许非商业目的复制、分发、修改与二次开发。
- **禁止任何商业用途**；商业使用需事先取得作者 `mocssd` 的另行书面授权。
- 二次开发/分享修改版必须保留 `mocssd` 署名、原仓库链接、版权与许可声明、免责声明与修改说明，必须保留界面署名、代码版权头、图片可见水印与 PNG 元数据水印，不得冒充官方或暗示作者背书。
- 二次开发/修改版由修改者独立负责，作者不提供担保或支持，不承担任何责任。
- 完整许可正文见 [LICENSE](LICENSE)（原样 CC BY-NC 4.0）；署名与二次开发规范见 [NOTICE](NOTICE)；使用许可与免责声明见 [DISCLAIMER.md](DISCLAIMER.md)；隐私说明见 [PRIVACY.md](PRIVACY.md)。
- 第三方组件 `RePKG.exe`（NotScuffed，MIT License）不在上述非商业条款范围内，完整许可见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 隐私与联网

- **不收集、不上传任何个人隐私数据**；无遥测、无统计、无账号、无广告。
- 设置文件仅保存在本机 `%LOCALAPPDATA%\NekoPKG\settings.json`。
- 只有主动点击「检查更新」时，程序才向 `https://api.github.com` 发起一次无身份信息的只读 HTTPS 请求；不点击不会联网。详见 [PRIVACY.md](PRIVACY.md)。

## 版权与署名

`Assets/` 下的原创图片与 `app.ico` 均带 `@mocssd` 署名水印与版权元数据，最终文件哈希见 `SHA256SUMS`。

## 目录结构

```text
NekoPKG-GUI/
├─ Assets/                  原创猫娘立绘、横幅、图标（含署名水印）
├─ Models/                  壁纸数据模型
├─ Services/                设置、许可、主题、台词、Steam 检测、VDF 解析、工坊扫描、RePKG 调用、更新检查、第三方校验
├─ Themes/                  浅色/深色主题与控件样式
├─ tools/                   资源维护脚本
├─ App.xaml / App.xaml.cs   应用入口与首次启动许可门禁
├─ EulaDialog.xaml(.cs)     使用许可与免责声明弹窗（首次确认 / 复查模式）
├─ MainWindow.xaml(.cs)     主界面
├─ NekoPKG.csproj           WPF 项目配置（.NET 10）
├─ RePKG.exe                第三方核心解包引擎（原样随附，未修改，MIT）
├─ LICENSE                  CC BY-NC 4.0 许可正文
├─ NOTICE                   版权、署名、非商业与二次开发规范
├─ DISCLAIMER.md            使用许可与免责声明全文（v1.1）
├─ PRIVACY.md               隐私说明
├─ THIRD_PARTY_NOTICES.md   第三方组件许可声明
├─ CHANGELOG.md             更新日志
├─ SHA256SUMS               关键文件哈希清单
├─ README.md                本说明
└─ .gitattributes / .gitignore
```

## 构建与运行

环境要求：Windows 10 / 11 x64，.NET SDK 10（构建）或 .NET 10 Desktop Runtime（运行已发布程序）。

```powershell
# 还原并构建
dotnet build .\NekoPKG.csproj -c Release

# 发布为框架依赖的单文件程序（输出目录同时带上 RePKG.exe）
dotnet publish .\NekoPKG.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\release
```

发布后运行 `release\NekoPKG.exe` 即可，`RePKG.exe` 必须与 `NekoPKG.exe` 位于同一目录。仓库不提交 `bin/`、`obj/` 等构建产物。

## 默认路径

- 默认输出目录：`桌面\NekoPKG-壁纸`（每张壁纸会建立 `标题_ID` 子文件夹，可在界面中更改）
- 配置文件：`%LOCALAPPDATA%\NekoPKG\settings.json`（保存输出目录、窗口尺寸、主题模式、气泡台词索引与许可同意版本 / 时间）

## 原创与合规说明

- 界面布局、XAML 样式、检测逻辑、解包封装与交互代码均为本项目原创实现，未复用原版 GUI 的界面、图标或代码资源。
- 界面中的猫娘立绘（导航吉祥物、空状态、加载立绘、顶部横幅、应用图标）均为项目专属原创视觉素材，版权归 `mocssd` 所有。
- 核心解包调用的 `RePKG.exe` 为第三方 MIT 工具（Copyright (c) 2019 notscuffed），仅原样随附并调用，未修改其代码。
- 本程序不写注册表、不修改 Steam 或 Wallpaper Engine 的安装文件；仅在 Wallpaper Engine 的 `projects\myprojects` 下写入用户主动选择「导入壁纸编辑器」的工程副本。
- 仓库地址占位为 `https://github.com/mocssd/NekoPKG`；确认上传时再统一更新为实际仓库地址。