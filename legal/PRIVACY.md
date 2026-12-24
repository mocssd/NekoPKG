# 隐私说明（Privacy Policy）

版本：1.4 · 适用程序：NekoPKG 猫娘壁纸工坊 1.3.1

## 核心承诺

**NekoPKG 不收集、不存储、不上传任何个人隐私数据。** 程序没有账号系统、没有遥测/统计分析、没有广告、没有崩溃上报、没有自动后台上传，也没有任何数据出售或共享行为。

## 本地读取与保存的内容

程序只在本机读取以下信息，用于显示壁纸库与完成解包：

- Steam 安装目录、Steam 库目录及 `libraryfolders.vdf`；
- Wallpaper Engine 安装目录、`appmanifest_431960.acf` 与创意工坊目录；
- 你主动指定的 Wallpaper Engine / 创意工坊 / Steam 库目录；
- 你主动选择用于解包的 `.pkg` / `.mpkg` 文件；
- 你主动选择用于复制提取的视频文件与保存位置；
- 程序自身设置文件：`%LOCALAPPDATA%\NekoPKG\settings.json`；
- 你确认下载的新版本第三方组件可信记录：`%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`；
- 你主动导出的本地诊断包 ZIP（仅保存到你选择的位置）。

设置文件只保存：默认输出目录、上次视频保存目录、是否仅保留图片、手动指定目录、窗口宽高、主题模式（自动/浅色/深色）、界面语言、是否开启启动动画、上次气泡台词索引、许可同意版本与时间。`repkg-trusted.json` 只保存用户确认下载成功后本机计算的 RePKG 版本、压缩包与 `RePKG.exe` 的 SHA-256、附件名、GitHub 来源地址与记录时间。这些内容**仅保存在你的电脑本地，绝不上传**。

诊断包只在你主动点击导出或提取失败后选择导出时生成，全程在本机打包与保存，不联网、不上传。导出时会自动脱敏：本地路径（包括设置中的输出目录、自定义扫描路径与上次视频保存目录）替换为 `<REDACTED_PATH>`，用户名与机器名分别替换为 `<USER>` 与 `<HOST>`。诊断包内容包含：程序与系统环境摘要、当前设置（路径字段已脱敏）、最近一次扫描日志、引擎校验结果、提取队列状态与失败原因、最近提取日志；不包含壁纸文件、PKG/MPKG 文件本体，也不包含遥测或账号信息。分享前仍建议你快速检查内容。

组件安装会写入 `NekoPKG.exe` 同目录的 `RePKG.exe`；若目录中已有 `RePKG.exe`，会先备份为 `RePKG.exe.bak`（重名时追加时间戳）。不会读取旧文件内容用于上传，也不会将任何本地文件上传到任何地方。

## 联网行为（按场景列出）

程序没有遥测或与功能无关的后台联网。日常扫描壁纸库与本地提取本身不联网；但以下与功能直接相关的场景会发起 HTTPS 请求：

1. **检查更新（你主动点击）**：点击「检查更新」按钮时，程序向 GitHub 官方 Release API 发起一次只读 HTTPS GET 请求：
   `https://api.github.com/repos/{owner}/{repo}/releases/latest`
   请求只包含静态 `User-Agent`（如 `NekoPKG/1.3.1`）与 `Accept: application/vnd.github+json`，**不携带** Token、Cookie、账号信息、Steam 路径、用户名、机器名、设备标识、设置内容或任何日志。

2. **核心组件获取与修复（展示免责声明并确认后开始）**：启动后的组件检测、你点击「检测引擎与组件」或提取前检测发现 `RePKG.exe` 缺失、SHA-256 不匹配或版本不一致时，程序会弹出组件窗口并先展示“请注意……”第三方组件免责声明；**只有你点击“我已知晓，继续下载”后**，程序才会从 GitHub 官方发布页下载固定版本 `RePKG 0.4.0`（0.4.0 是 NekoPKG 的默认组件，其压缩包与可执行文件的基准 SHA-256 已内置于 `NekoPKG.exe`）：
   `https://github.com/notscuffed/repkg/releases/download/v0.4.0-alpha/RePKG.zip`
   （GitHub 可能重定向到 `*.githubusercontent.com` 下载文件）。请求只包含静态 `User-Agent`，不携带 Cookie、Token、账号信息、本机路径、Steam 信息、用户名、机器名、设备标识、设置内容或日志。下载内容保存在内存中，先核对 `NekoPKG.exe` 内置的压缩包 SHA-256 与可执行文件 SHA-256，两项通过后才写入 `RePKG.exe`；不会执行或解压压缩包中的其他文件。你可在下载过程中点击「取消下载」中止请求。

3. **查询上游 RePKG 新版本（你主动点击）**：点击「检测引擎与组件」且本地引擎有效时，程序会额外向 GitHub 官方 API 发起一次只读 HTTPS GET 请求：
   `https://api.github.com/repos/notscuffed/repkg/releases/latest`
   仅用于获取上游最新版本号、仓库地址、发布页与附件下载链接；不携带任何本机或账号数据。查询失败或本地当前通过校验的版本已不低于上游版本时，不会弹出下载提示。

4. **下载新版本第三方组件（提示 + 免责声明确认后）**：当上述检查发现上游 RePKG 有新版本时，程序先弹出「检测到新版本，版本号为 … 版本，是否前往下载」提示。你点击「前往下载」后，程序会展示「请注意……」第三方组件免责声明；**只有你点击「我已知晓，继续下载」后**，程序才会从该 Release 的 GitHub 官方附件地址（`github.com`，可能重定向至 `*.githubusercontent.com`）下载新版本。下载保存在内存中，程序计算压缩包与 `RePKG.exe` 的 SHA-256；安装成功后将版本与哈希写入本机 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json`，写入失败则回滚安装。请求不携带任何账号、Cookie、本机路径、Steam 信息或设置数据；取消或关闭窗口不会发起下载。

- 按 GitHub 自身隐私政策，GitHub 服务器可能记录请求 IP 等常规网络信息；该记录由 GitHub 按其政策处理，不在本程序控制范围内。
- 点击「前往 GitHub 发布页」只调用系统默认浏览器打开 GitHub 网页，同样不会附加任何本机数据。
- 第三方组件检测与 SHA-256 计算完全在本机进行，检测结果与可信记录**不上传**。

## 如何验证

- 源码中只有 `src/NekoPKG/Services/GitHubUpdateService.cs`（检查本工具更新）、`src/NekoPKG/Services/RepkgReleaseService.cs`（查询上游 RePKG 最新 Release）与 `src/NekoPKG/Services/RepkgDownloader.cs`（组件下载）使用 `HttpClient` 发起网络请求，其余业务逻辑无任何网络 API 调用；
- 可用文本搜索检查 `HttpClient`、`WebRequest`、`Socket` 等关键字；
- 可在防火墙/抓包工具中观察：只有在「检查更新」、组件缺失/异常时确认免责声明后的默认组件修复、点击「检测引擎与组件」查询上游版本，以及确认新版本免责声明后的下载场景，才会出现访问 `api.github.com` / `github.com`（及 GitHub 下载域名）的 HTTPS 请求。

## 联系

如对本隐私说明有疑问，请通过 GitHub（`mocssd`）或仓库 Issues 联系作者。
