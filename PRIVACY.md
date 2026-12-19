# 隐私说明（Privacy Policy）

版本：1.1 · 适用程序：NekoPKG 猫娘壁纸工坊 1.1.0

## 核心承诺

**NekoPKG 不收集、不存储、不上传任何个人隐私数据。** 程序没有账号系统、没有遥测/统计分析、没有广告、没有崩溃上报、没有自动后台上传，也没有任何数据出售或共享行为。

## 本地读取与保存的内容

程序只在本机读取以下信息，用于显示壁纸库与完成解包：

- Steam 安装目录、Steam 库目录及 `libraryfolders.vdf`；
- Wallpaper Engine 安装目录、`appmanifest_431960.acf` 与创意工坊目录；
- 你主动指定的 Wallpaper Engine / 创意工坊 / Steam 库目录；
- 你主动选择用于解包的 `.pkg` / `.mpkg` 文件；
- 程序自身设置文件：`%LOCALAPPDATA%\NekoPKG\settings.json`。

设置文件只保存：默认输出目录、是否仅保留图片、手动指定目录、窗口宽高、主题模式（自动/浅色/深色）、上次气泡台词索引、许可同意版本与时间。这些内容**仅保存在你的电脑本地，绝不上传**。

## 唯一的联网行为

- 只有你主动点击「检查更新」按钮时，程序才会向 GitHub 官方 Release API 发起一次只读 HTTPS GET 请求：
  `https://api.github.com/repos/{owner}/{repo}/releases/latest`
- 程序不会自动在后台检查更新，启动与日常使用不联网。
- 请求只包含静态 `User-Agent`（如 `NekoPKG/1.1.0`）与 `Accept: application/vnd.github+json`，**不携带** Token、Cookie、账号信息、Steam 路径、用户名、机器名、设备标识、设置内容或任何日志。
- 按 GitHub 自身隐私政策，GitHub 服务器可能记录请求 IP 等常规网络信息；该记录由 GitHub 按其政策处理，不在本程序控制范围内。
- 点击「前往 GitHub 发布页」只调用系统默认浏览器打开 GitHub 网页，同样不会附加任何本机数据。
- 第三方组件检测（`RePKG.exe` 的存在性、版本与 SHA-256 哈希）完全在本机进行，检测结果**不上传**。

## 如何验证

- 源码中只有 `Services/GitHubUpdateService.cs` 使用 `HttpClient` 发起网络请求，其余业务逻辑无任何网络 API 调用；
- 可用文本搜索检查 `HttpClient`、`WebRequest`、`Socket` 等关键字；
- 可在防火墙/抓包工具中观察：只有点击「检查更新」按钮时会出现访问 `api.github.com` 的 HTTPS 请求。

## 联系

如对本隐私说明有疑问，请通过 GitHub（`mocssd`）或仓库 Issues 联系作者。