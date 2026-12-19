# NekoPKG 猫娘壁纸工坊

> **使用前必读：免责声明与合规提示**
>
> - 本项目是**独立、非官方**的本地壁纸文件格式解析辅助工具，**不提供、不收录、不托管、不分发、不推广**任何 Wallpaper Engine 创意工坊壁纸、图片、视频、模型或其他内容，与 Valve、Steam、Wallpaper Engine 及其关联方**无任何隶属、合作或授权关系**。
> - Wallpaper Engine 创意工坊中的部分内容可能包含**限制级、成人向、暴力、恐怖或其他敏感内容**，也可能受著作权、商标权、肖像权、隐私权等权利保护。该等内容由原发布者独立创作、上传并自行承担责任，**与本工具作者无关**。
> - **严禁**将解包所得内容用于任何形式的传播、发布、上传、分享、出售、出租、二次分发、公开演示或商业利用；**严禁**传播淫秽色情、暴力恐怖或其他违法不良信息，尤其**严禁向未成年人传播**。
> - 使用者应自行确认已年满 **18 周岁**（或已取得监护人同意），并遵守所在国家 / 地区的全部适用法律法规及 Steam / Wallpaper Engine 用户协议与创意工坊规则；仅可将本工具用于个人学习、技术研究、个人备份或本人已合法订阅 / 购买 / 有权访问的本地内容。
> - 本工具按“现状”提供，不作任何明示或默示担保。在适用法律允许的最大范围内，作者、贡献者、维护者及分发者不对使用或无法使用本工具造成的任何直接、间接、附带、特殊、惩罚性或后果性损失（包括但不限于数据丢失、设备损坏、账号封禁、版权索赔、行政处罚、刑事追责等）承担责任，全部后果由使用者自行承担。
> - **首次启动**必须阅读并同意完整《使用许可与免责声明（v1.0）》后才能进入主界面；可在「设置与诊断」中随时复查。完整条款见 **[DISCLAIMER.md](DISCLAIMER.md)**。
> - 本声明不构成法律意见；如对自身行为的合法性存在疑问，请在使用前咨询专业法律人士。

一个全新原创重写的 Wallpaper Engine 壁纸提取工具：现代检测方式、二次元猫娘界面、调用同目录 `RePKG.exe` 作为核心解包引擎。当前版本 **v1.0.0**。

## 功能特性

- **壁纸库**：自动扫描 Wallpaper Engine 创意工坊订阅；分类筛选（全部 / 场景 / 视频 / 网页 / 其他）、关键词搜索、点击选中、提取单张场景壁纸、一键全部提取场景壁纸、打开源目录、导入壁纸编辑器。
- **PKG / MPKG 手动提取**：点击或拖拽 `.pkg` / `.mpkg` 文件即可解包，不依赖 Steam 检测；`.mpkg` 会先复制为临时 `.pkg` 再交给 RePKG，不修改原文件。
- **仅保留图片**：提取后自动清理 `.tex` / `.tex-json` / `.json` / `.frag` / `.vert` / `.glsl` 等中间文件（可在设置中关闭；导入壁纸编辑器时会保留完整工程文件）。
- **设置与诊断**：默认输出目录、仅保留图片开关、手动指定目录、检测路径、RePKG 版本与检测日志。
- **首次使用许可**：首次启动弹出《使用许可与免责声明（v1.0）》，必须勾选确认并同意后才能进入；不同意则直接退出，不写入任何同意记录。已同意状态保存在 `%LOCALAPPDATA%\NekoPKG\settings.json`，后续启动自动跳过，设置页可随时复查。
- **二次元猫娘界面**：紫粉渐变视觉风格，界面立绘、吉祥物、空状态、加载图、顶部横幅与应用图标均由 AI 生成。

## 现代检测方式（不再依赖旧注册表键）

旧版 GUI 只检查 `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 431960`，新版 Steam / Wallpaper Engine 已不再写这个键，因此会误报“未安装”。NekoPKG 改为分层检测：

1. **Steam 根目录**：运行中的 `steam.exe` 进程路径 → `HKCU\Software\Valve\Steam`（`SteamPath` / `SteamExe`）→ `HKLM\...\Valve\Steam` 的 `InstallPath` → 默认安装路径 → 各固定磁盘的 `Steam` / `Program Files\Steam` / `Games\Steam` 候选目录。
2. **Steam 库**：解析每个 Steam 目录下的 `steamapps\libraryfolders.vdf`（兼容新旧两种格式）和 `config\libraryfolders.vdf`，并对其它磁盘的 `SteamLibrary` 做兜底扫描，自动支持多库。
3. **Wallpaper Engine 安装位置**：在每个 Steam 库中读取 `steamapps\appmanifest_431960.acf` 的 `installdir` 与 `buildid`；若没有，则从运行中的 `wallpaper64` / `wallpaper32` 进程反推；旧卸载键只作为最后的兜底线索。
4. **创意工坊目录**：汇总每个库的 `steamapps\workshop\content\431960`，也会从 Wallpaper Engine 安装目录自动推导 `steamapps\workshop\content\431960`。
5. **手动指定兜底**：在「设置与诊断」中可以手动指定 `wallpaper_engine` 安装目录、创意工坊 `431960` 目录或任意 Steam 库目录，程序会自动识别并立即重新扫描。
6. **壁纸识别**：读取每个订阅目录的 `project.json`（标题、类型、预览图、描述），并识别 `scene.pkg` / 其它 `.pkg`；同时会扫描 Wallpaper Engine 的 `projects\myprojects` 本地工程。检测与扫描结果会完整写入「设置与诊断 → 检测日志」。

## 使用许可与合规

- 完整的《使用许可与免责声明（版本 1.0）》：[DISCLAIMER.md](DISCLAIMER.md)。程序内 `Services/Eula.cs` 中的 `Eula.TermsText` 为首次启动弹窗展示的内置文本，两者保持同步；如需更新条款，请同时递增 `Eula.Version`，让用户在下一次启动时重新确认。
- 第三方组件 `RePKG.exe`（NotScuffed，MIT License）的许可声明：[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
- 请勿将本仓库或本工具用于任何传播、二次分发解包内容或侵犯他人权利的行为；作者反对并禁止此类滥用。

## 目录结构

```text
NekoPKG-GUI/
├─ Assets/                  AI 生成的猫娘立绘、横幅与应用图标
├─ Models/                  壁纸数据模型
├─ Services/                设置、许可、Steam 检测、VDF 解析、工坊扫描、RePKG 调用
├─ Themes/                  紫粉配色与控件样式
├─ App.xaml / App.xaml.cs   应用入口与首次启动许可门禁
├─ EulaDialog.xaml(.cs)     使用许可与免责声明弹窗（首次确认 / 复查模式）
├─ MainWindow.xaml(.cs)     主界面
├─ NekoPKG.csproj           WPF 项目配置（.NET 10）
├─ RePKG.exe                第三方核心解包引擎（原样随附，未修改）
├─ DISCLAIMER.md            使用许可与免责声明全文
├─ THIRD_PARTY_NOTICES.md   第三方组件许可声明
└─ README.md                本说明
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
- 配置文件：`%LOCALAPPDATA%\NekoPKG\settings.json`（保存输出目录、窗口尺寸与许可同意版本 / 时间）

## 原创与合规说明

- 界面布局、XAML 样式、检测逻辑、解包封装与交互代码均为全新原创实现，未复用原版 GUI 的界面、图标或代码资源。
- 界面中的猫娘立绘（导航吉祥物、空状态、加载立绘、顶部横幅、应用图标）均为 AI 生成素材。
- 核心解包调用的 `RePKG.exe` 为第三方 MIT 开源工具（Copyright (c) 2019 notscuffed），仅原样随附并调用，未修改其代码；完整许可见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
- 本程序不写注册表、不修改 Steam 或 Wallpaper Engine 的安装文件；仅在 Wallpaper Engine 的 `projects\myprojects` 下写入用户主动选择「导入壁纸编辑器」的工程副本。
- 仓库目前未附加开源许可证；除第三方组件与 AI 生成素材外，原创代码与文档版权归作者所有。如需公开开源，请自行选择合适的许可证并补充 `LICENSE` 文件。