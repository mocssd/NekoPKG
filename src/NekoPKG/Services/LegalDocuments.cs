// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
namespace NekoPKG.Services;

public enum LegalDocumentKind
{
    Disclaimer,
    OpenSource,
    Privacy
}

/// <summary>
/// 设置页「协议与法律声明」中展示的独立文档文本（中英文）。
/// 使用许可沿用 <see cref="Eula"/>（首次启动确认的完整《使用许可与免责声明》）。
/// 内容与仓库 legal/ 下对应说明保持一致；修改条款时请同步更新版本号与相关文件。
/// </summary>
public static class LegalDocuments
{
    public const string Version = "1.4";

    public static string GetTitleKey(LegalDocumentKind kind) => kind switch
    {
        LegalDocumentKind.Disclaimer => "Legal.Disclaimer.Title",
        LegalDocumentKind.OpenSource => "Legal.OpenSource.Title",
        _ => "Legal.Privacy.Title"
    };

    public static string GetSubtitleKey(LegalDocumentKind kind) => kind switch
    {
        LegalDocumentKind.Disclaimer => "Legal.Disclaimer.Subtitle",
        LegalDocumentKind.OpenSource => "Legal.OpenSource.Subtitle",
        _ => "Legal.Privacy.Subtitle"
    };

    public static string GetText(LegalDocumentKind kind, string? language)
    {
        bool english = LocalizationService.Normalize(language) == LocalizationService.English;
        return (kind, english) switch
        {
            (LegalDocumentKind.Disclaimer, false) => DisclaimerZh,
            (LegalDocumentKind.Disclaimer, true) => DisclaimerEn,
            (LegalDocumentKind.OpenSource, false) => OpenSourceZh,
            (LegalDocumentKind.OpenSource, true) => OpenSourceEn,
            (LegalDocumentKind.Privacy, false) => PrivacyZh,
            _ => PrivacyEn
        };
    }

    public const string DisclaimerZh = """
NekoPKG 免责声明（版本 1.4）

本声明是《使用许可与免责声明》的摘要，便于快速阅读；完整条款请点击「使用许可」查看。如本摘要与《使用许可》不一致，以《使用许可》为准。

一、工具性质
1. 本工具是一款本地运行的 Wallpaper Engine 壁纸辅助提取工具，属于图形界面（GUI）外壳，仅用于处理你本机已合法持有的 .pkg / .mpkg 等文件。
2. 核心的提取/解包功能由第三方组件 RePKG.exe（作者 NotScuffed，MIT License）提供。作者仅提供图形界面与调用封装，不控制也不保证第三方组件的行为、输出结果、安全性、可用性或合法性。
3. 本工具不提供、不收录、不托管、不分发、不推广任何 Wallpaper Engine 创意工坊壁纸、图片、视频、模型或其他内容，与 Valve、Steam、Wallpaper Engine 及其关联方无任何隶属、合作或授权关系；不提供任何绕过付费、订阅、权限校验或数字版权管理（DRM）的功能。

二、内容与合规风险
1. 创意工坊中的部分内容可能包含限制级、成人向、暴力、恐怖或其他敏感内容，也可能包含受著作权、商标权、肖像权、隐私权等保护的作品。该等内容由原发布者独立创作、上传并自行承担责任，与本工具作者无关。
2. 你应自行确认已年满 18 周岁（或已取得监护人同意），并遵守所在国家 / 地区的全部适用法律法规以及 Steam / Wallpaper Engine 的用户协议与创意工坊规则。
3. 请仅在法律允许的范围内，将本工具用于个人学习、技术研究、个人备份，或访问你本人已合法订阅、购买或有权访问的本地内容；请勿在公共场所、直播、录屏或面向未成年人的场景中展示或传播解包所得内容。
4. 因违反上述规定产生的一切法律责任均由你自行承担。

三、免责与责任限制
1. 本工具及第三方组件按「现状」提供，不作任何明示或默示的担保，包括但不限于适销性、特定用途适用性、不侵权、无错误、不间断运行或结果准确性的担保。
2. 在适用法律允许的最大范围内，作者、贡献者、维护者及分发者不对你因下载、安装、使用或无法使用本工具而产生的任何直接、间接、附带、特殊、惩罚性或后果性损失（包括但不限于数据丢失、设备损坏、账号封禁、版权索赔、行政处罚、刑事追责等）承担任何责任。
3. 你使用本工具解包、保存、使用或处理任何内容的行为及其后果均由你自行承担；因你违反法律法规、本声明或第三方权利而引发的任何争议、投诉、索赔或法律责任，亦由你自行承担。
4. 第三方渠道的盗版 / 修改版、二次开发版本、第三方组件及其新版本引起的任何问题与作者无关。新版本 RePKG 由第三方作者提供，作者未对其进行代码审计、安全性验证或兼容性测试，下载、安装和使用新版本的风险由你自行承担。
5. GitHub 服务的可用性、准确性、发布页或下载链接被篡改、投毒、下架等风险不在作者控制范围内；本机记录的哈希仅用于检测文件后续变化，不等同于开发者签名、代码审计结论或安全担保。

四、其他
1. 本声明不构成法律意见；如你对自身行为的合法性存在疑问，请在使用前咨询专业法律人士。
2. 作者可在未来版本中更新本声明；更新后的内容随版本发布，完整条款以《使用许可》为准。
""";

    public const string DisclaimerEn = """
NekoPKG Disclaimer (Version 1.4)

This document is a concise summary of the License and Disclaimer for quick reading. Click "Terms of Use" for the complete terms. If this summary conflicts with the Terms of Use, the Terms of Use prevail.

1. Nature of the Tool
1.1 This is a locally running GUI wrapper for Wallpaper Engine wallpaper extraction, intended only for .pkg / .mpkg files that you lawfully hold locally.
1.2 Core extraction/unpacking is provided by the third-party component RePKG.exe (by NotScuffed, MIT License). The author provides only the GUI and invocation wrapper and does not control or guarantee the third-party component's behavior, output, security, availability or legality.
1.3 This tool does not provide, host, distribute or promote any Wallpaper Engine Workshop wallpapers, images, videos, models or other content, and has no affiliation, partnership or authorization relationship with Valve, Steam, Wallpaper Engine or their affiliates. It provides no function for bypassing payment, subscriptions, permission checks or DRM.

2. Content and Compliance Risks
2.1 Workshop content may include age-restricted, adult, violent, horror or otherwise sensitive material, or works protected by copyright, trademark, portrait, privacy or other rights. Such content is created and uploaded by its publishers, who bear sole responsibility; the author of this tool is not responsible for it.
2.2 You must confirm that you are at least 18 years old (or have guardian consent) and comply with all applicable laws and regulations in your jurisdiction and with Steam / Wallpaper Engine terms and Workshop rules.
2.3 Use this tool only as permitted by law, for personal study, technical research, personal backup, or accessing local content you lawfully subscribed to, purchased or are entitled to access. Do not display or distribute extracted content in public, in streams, recordings or anywhere accessible to minors.
2.4 You bear all legal responsibility arising from any violation of the above.

3. Disclaimer and Limitation of Liability
3.1 This tool and third-party components are provided "AS IS" without express or implied warranties, including merchantability, fitness for a particular purpose, non-infringement, error-free or uninterrupted operation or accuracy of results.
3.2 To the maximum extent permitted by law, the author, contributors, maintainers and distributors are not liable for any direct, indirect, incidental, special, punitive or consequential damages (including data loss, device damage, account bans, copyright claims, administrative or criminal liability) arising from downloading, installing, using or being unable to use this tool.
3.3 You bear sole responsibility for unpacking, saving, using or handling any content with this tool, and for any disputes, complaints, claims or legal liability arising from your violation of law, this notice or third-party rights.
3.4 The author is not responsible for pirated/modified builds, secondary developments, third-party components or new versions thereof. New RePKG versions are provided by third-party authors and have not been audited, security-verified or compatibility-tested by this tool's author; you bear the risks of downloading, installing and using them.
3.5 The author does not control GitHub availability, accuracy, or risks such as tampering, poisoning or removal of release pages or download links. Locally recorded hashes only detect later file changes and are not a developer signature, audit conclusion or security guarantee.

4. Miscellaneous
4.1 This notice is not legal advice; consult a qualified professional if you are unsure about legality.
4.2 The author may update this notice in future releases; the complete terms are in the Terms of Use.
""";

    public const string PrivacyZh = """
NekoPKG 隐私协议（版本 1.4）
适用程序：NekoPKG 猫娘壁纸工坊 1.4.0

一、核心承诺
NekoPKG 不收集、不存储、不上传任何个人隐私数据。程序没有账号系统、没有遥测/统计分析、没有广告、没有崩溃上报、没有自动后台上传，也没有任何数据出售或共享行为。

二、本地读取与保存的内容
程序只在本机读取以下信息，用于显示壁纸库与完成解包 / 提取：
· Steam 安装目录、Steam 库目录及 libraryfolders.vdf；
· Wallpaper Engine 安装目录、appmanifest_431960.acf 与创意工坊目录；
· 你主动指定的 Wallpaper Engine / 创意工坊 / Steam 库目录；
· 你主动选择用于解包的 .pkg / .mpkg 文件；
· 你主动选择用于复制提取的视频文件与保存位置；
· 程序自身设置文件：%LOCALAPPDATA%\NekoPKG\settings.json；
· 你确认下载的新版本第三方组件可信记录：%LOCALAPPDATA%\NekoPKG\repkg-trusted.json；
· 你主动导出的本地诊断包 ZIP（仅保存到你选择的位置）。

设置文件只保存：默认输出目录、上次视频保存目录、是否仅保留图片、手动指定目录、窗口宽高、主题模式（自动/浅色/深色）、界面语言、是否开启启动动画、上次气泡台词索引、许可同意版本与时间。repkg-trusted.json 只保存用户确认下载成功后本机计算的 RePKG 版本、压缩包与 RePKG.exe 的 SHA-256、附件名、GitHub 来源地址与记录时间。以上内容仅保存在你的电脑本地，绝不上传。

三、诊断包与自动脱敏
诊断包只在你主动点击导出或提取失败后选择导出时生成，全程在本机打包与保存，不联网、不上传。导出时会自动脱敏：本地路径替换为 <REDACTED_PATH>，用户名与机器名分别替换为 <USER> 与 <HOST>。诊断包仍可能包含软件与系统版本、扫描统计、引擎校验结果、队列状态与脱敏后的错误日志，不包含壁纸文件、PKG/MPKG 文件本体，也不包含遥测或账号信息。分享前仍建议你快速检查内容。

组件安装会写入 NekoPKG.exe 同目录的 RePKG.exe；若目录中已有 RePKG.exe，会先备份为 RePKG.exe.bak（重名时追加时间戳）。不会将任何本地文件上传到任何地方。

四、联网行为
日常扫描壁纸库与本地提取本身不联网；以下与功能直接相关的场景会发起 HTTPS 请求：
1. 检查更新（你主动点击）：向 GitHub 官方 Release API 发起一次只读 GET 请求，只包含静态 User-Agent 与 Accept 头，不携带 Token、Cookie、账号信息、Steam 路径、用户名、机器名、设备标识、设置内容或任何日志。
2. 核心组件获取与修复（展示免责声明并确认后）：从 GitHub 官方发布页下载固定版本 RePKG 0.4.0，在内存中核对 NekoPKG.exe 内置的压缩包与可执行文件 SHA-256，两项均通过后才写入程序目录；请求不携带账号信息或本机数据，下载可随时取消。
3. 查询上游 RePKG 新版本（你主动点击「检测引擎与组件」且本地引擎有效）：向 GitHub 官方 API 发起一次只读 GET 请求，仅用于获取上游最新版本号、仓库地址、发布页与附件下载链接，不携带任何本机或账号数据。
4. 下载新版本第三方组件（提示 + 免责声明确认后）：从 GitHub 官方附件地址下载新版本，安装成功后仅在本机写入 %LOCALAPPDATA%\NekoPKG\repkg-trusted.json；写入失败会回滚安装。请求不携带账号、Cookie、本机路径、Steam 信息或设置数据。

· 点击「前往 GitHub 发布页」仅调用系统默认浏览器打开 GitHub 网页，不附加任何本机数据。
· 第三方组件检测与 SHA-256 计算完全在本机进行，检测结果与可信记录不上传。
· 按 GitHub 自身隐私政策，GitHub 服务器可能记录请求 IP 等常规网络信息；该记录由 GitHub 按其政策处理，不在本程序控制范围内。

五、如何验证
源码中只有 GitHubUpdateService.cs（检查本工具更新）、RepkgReleaseService.cs（查询上游 RePKG 最新 Release）与 RepkgDownloader.cs（组件下载）使用 HttpClient 发起网络请求，其余业务逻辑无任何网络 API 调用。可用文本搜索检查 HttpClient、WebRequest、Socket 等关键字，或在防火墙 / 抓包工具中观察：只有上述场景才会出现访问 api.github.com / github.com（及 GitHub 下载域名）的 HTTPS 请求。

六、联系
如对本隐私协议有疑问，请通过 GitHub（mocssd）或仓库 Issues 联系作者。
""";

    public const string PrivacyEn = """
NekoPKG Privacy Policy (Version 1.4)
Applies to: NekoPKG Catgirl Wallpaper Workshop 1.4.0

1. Core Promise
NekoPKG collects, stores and uploads no personal privacy data. The app has no account system, telemetry/analytics, advertising, crash reporting, automatic background upload, or sale/sharing of data.

2. Data Read and Stored Locally
The app reads the following information only on your machine to display the library and perform unpacking/extraction:
· Steam installation folder, Steam library folders and libraryfolders.vdf;
· Wallpaper Engine installation folder, appmanifest_431960.acf and Workshop folders;
· Wallpaper Engine / Workshop / Steam library folders you explicitly select;
· .pkg / .mpkg files you explicitly choose to unpack;
· video files and save locations you explicitly choose for copy extraction;
· the app's settings file: %LOCALAPPDATA%\NekoPKG\settings.json;
· trust records for newer third-party components you confirmed downloading: %LOCALAPPDATA%\NekoPKG\repkg-trusted.json;
· diagnostic ZIP bundles you explicitly export (saved only to the location you choose).

The settings file stores only: default output folder, last video save folder, Images Only preference, custom folder, window size, theme mode (Auto/Light/Dark), UI language, startup animation toggle, last mascot bubble line index, and accepted license version/time. repkg-trusted.json stores only the RePKG version, archive and RePKG.exe SHA-256 hashes, asset name, GitHub source URL and record time computed locally after a confirmed download. All of this stays on your computer and is never uploaded.

3. Diagnostic Bundles and Automatic Redaction
Diagnostic bundles are generated only when you explicitly export one (including from an extraction failure dialog), locally and without network access or upload. Export automatically redacts local paths to <REDACTED_PATH> and replaces the user name and machine name with <USER> and <HOST>. Bundles may still contain app/OS versions, scan statistics, engine verification results, queue status and redacted error logs; they never contain wallpaper files, PKG/MPKG file contents, telemetry or account information. We still recommend reviewing a bundle before sharing it.

Component installation writes RePKG.exe beside NekoPKG.exe; an existing RePKG.exe is backed up as RePKG.exe.bak (with a timestamp on conflict). No local file is ever uploaded anywhere.

4. Network Behavior
Daily library scanning and local extraction make no network requests. HTTPS requests occur only in the following feature-related cases:
1. Check for updates (when you click it): a read-only GET to the official GitHub Releases API with only a static User-Agent and Accept header; no token, cookie, account information, local paths, Steam info, user name, machine name, device identifier, settings or logs are sent.
2. Core component retrieval/repair (after showing a disclaimer and receiving confirmation): default RePKG 0.4.0 is downloaded from the official GitHub release page and verified in memory against the archive and executable SHA-256 embedded in NekoPKG.exe; files are written only if both checks pass. Requests carry no account or local data, and download can be canceled.
3. Query upstream RePKG releases (when you click "Check engine & component" with a valid local engine): a read-only GET to the official GitHub API only to obtain the latest version, repository, release page and asset link; no local or account data is sent.
4. Download a newer third-party component (after a prompt and disclaimer confirmation): the asset is downloaded from the official GitHub address, and after successful installation only %LOCALAPPDATA%\NekoPKG\repkg-trusted.json is written locally; failure rolls back installation. Requests carry no account, cookie, local path, Steam info or settings.

· "Open GitHub release page" only opens the GitHub page in your default browser and attaches no local data.
· Third-party component verification and SHA-256 calculations happen entirely locally; results and trust records are never uploaded.
· Under its own privacy policy, GitHub may log ordinary network information such as request IP addresses; that processing is outside this app's control.

5. How to Verify
Only GitHubUpdateService.cs (app updates), RepkgReleaseService.cs (upstream RePKG release query) and RepkgDownloader.cs (component download) use HttpClient to make network requests; other business logic calls no network APIs. You can search the source for HttpClient, WebRequest and Socket, or observe traffic in a firewall/packet capture tool: HTTPS requests to api.github.com / github.com (and GitHub download hosts) occur only in the cases above.

6. Contact
Questions about this policy can be sent via GitHub (mocssd) or the repository Issues.
""";

    public const string OpenSourceZh = """
NekoPKG 开源许可与第三方组件声明（版本 1.4）

一、本项目原创部分
除第三方组件与另有说明的内容外，本项目的原创部分（GUI 界面与交互代码、检测与调用封装代码、文档、猫娘立绘/横幅/图标等视觉素材）按 Creative Commons Attribution-NonCommercial 4.0 International（CC BY-NC 4.0）许可授权。
许可全文：https://creativecommons.org/licenses/by-nc/4.0/
你可以为非商业目的复制、分发、修改和二次开发本项目，但必须保留作者署名「mocssd」、版权声明、许可声明与链接、免责声明、原仓库链接以及界面、代码头、图片与 PNG 元数据中的署名/水印；不得冒充官方版本或暗示作者为修改版背书。修改版必须继续适用 CC BY-NC 4.0，不得附加限制下游行使许可权利的条款或技术措施。商业使用须事先取得作者 mocssd 的书面授权；本项目的名称、图标、猫娘视觉标识等不随 CC 许可授予商标权。

二、RePKG（第三方组件）
本项目在运行时会调用与 NekoPKG.exe 同目录的 RePKG.exe 作为核心格式解析引擎。RePKG.exe 未作任何修改，按原样随附，其著作权与许可归原作者所有。本项目原创部分的 CC BY-NC 4.0 非商业条款不适用于 RePKG.exe，它继续适用下述 MIT 许可。

· 名称：RePKG
· 作者：NotScuffed（Copyright (c) 2019 notscuffed）
· 版本：0.4.0（0.4.0+e69a76dcdb461f5bdeba01a8a7fa5131a09bcefe）
· 项目地址：https://github.com/NotScuffed/repkg
· 官方发布页：https://github.com/notscuffed/repkg/releases/tag/v0.4.0-alpha
· 许可：MIT License
· 随附文件 SHA-256：B5E0D603BAD5BE7C6605C31B96DDFB8BC2391658F777872A56F283AB2038ACF1
· 官方压缩包：RePKG.zip（1,554,831 字节），SHA-256：ABE653915793C86E6D65DC6B4FDA0563BB396EC2945D91CFD127FE8DDA6B684A

MIT License

Copyright (c) 2019 notscuffed

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

三、其他说明
· Wallpaper Engine、Steam、Valve 等名称与商标归其各自权利人所有；本项目为独立非官方工具，与上述公司无任何隶属、合作或授权关系。
· 界面中的猫娘立绘、横幅、空状态、加载立绘与应用图标均为本项目专属原创视觉素材，版权归作者 mocssd 所有，使用时请保留署名。
· 除上述第三方组件外，本项目的界面布局、XAML 样式、检测逻辑、解包封装与文档均为原创实现，未复用原版 GUI 的界面、图标或代码资源。

四、第三方组件检测与下载
程序仅在本地校验 RePKG.exe 是否存在、版本号与 SHA-256，校验只在本机进行，不会上传任何结果或文件路径。
当检测失败（缺失、SHA-256 不匹配或版本不一致）时，程序会先展示第三方组件免责声明；只有你阅读并点击「我已知晓，继续下载」后，才会从 GitHub 官方发布页下载默认组件 RePKG 0.4.0，并在内存中核对内置压缩包 SHA-256 与压缩包内 RePKG.exe 的 SHA-256，两项均通过后才写入程序目录；已有文件会先备份为 RePKG.exe.bak，失败时回滚。下载请求不携带任何本机或账号数据，下载过程中可取消。
点击「检测引擎与组件」时，程序会查询上游 notscuffed/repkg 最新 Release；若发现新版本，先提示是否前往下载。你点击「前往下载」并阅读、确认第三方组件免责声明后，程序才会从 GitHub 官方地址下载新版本附件，在本机计算压缩包与 RePKG.exe 的 SHA-256，安装成功后写入 %LOCALAPPDATA%\NekoPKG\repkg-trusted.json 作为后续完整性校验基准。该新版本由第三方作者提供，本工具作者未对其进行代码审计、安全性验证或兼容性测试；本地记录的哈希仅用于检测文件后续变化，不等同于开发者签名或安全担保。
""";

    public const string OpenSourceEn = """
NekoPKG Open Source Licenses & Third-Party Notices (Version 1.4)

1. Original Parts of This Project
Except for third-party components and content noted otherwise, the original parts of this project (GUI and interaction code, detection and invocation wrapper code, documentation, catgirl artwork/banners/icons and other visual assets) are licensed under Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC 4.0).
License text: https://creativecommons.org/licenses/by-nc/4.0/
You may copy, distribute, modify and build upon this project for non-commercial purposes, provided you retain the "mocssd" attribution, copyright and license notices and links, disclaimer, original repository link, and attribution/watermarks in the UI, code headers, images and PNG metadata. You must not impersonate the official build or imply endorsement by the author. Modified versions must remain under CC BY-NC 4.0 without additional terms or technical measures restricting downstream license rights. Commercial use requires prior written permission from mocssd. The project name, icons and catgirl visual identity are not licensed under CC for trademark rights.

2. RePKG (Third-Party Component)
At runtime the app calls RePKG.exe in the same folder as NekoPKG.exe as the core format parsing engine. RePKG.exe is bundled unmodified; copyright and license belong to its original author. The CC BY-NC 4.0 non-commercial terms for this project's original parts do not apply to RePKG.exe, which remains under the MIT License below.

· Name: RePKG
· Author: NotScuffed (Copyright (c) 2019 notscuffed)
· Version: 0.4.0 (0.4.0+e69a76dcdb461f5bdeba01a8a7fa5131a09bcefe)
· Repository: https://github.com/NotScuffed/repkg
· Official release: https://github.com/notscuffed/repkg/releases/tag/v0.4.0-alpha
· License: MIT License
· Bundled file SHA-256: B5E0D603BAD5BE7C6605C31B96DDFB8BC2391658F777872A56F283AB2038ACF1
· Official archive: RePKG.zip (1,554,831 bytes), SHA-256: ABE653915793C86E6D65DC6B4FDA0563BB396EC2945D91CFD127FE8DDA6B684A

MIT License

Copyright (c) 2019 notscuffed

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

3. Other Notes
· Wallpaper Engine, Steam, Valve and other names and trademarks belong to their respective owners. This is an independent unofficial tool with no affiliation, partnership or authorization relationship with those companies.
· The catgirl mascot, banners, empty-state art, loading art and app icon are original visual assets belonging to mocssd; retain attribution when used.
· Apart from the third-party components above, the UI layout, XAML styles, detection logic, unpacking wrapper and documentation are original implementations and do not reuse the original GUI's interface, icons or code resources.

4. Third-Party Component Verification and Downloads
The app verifies RePKG.exe existence, version and SHA-256 locally only; results and paths are never uploaded.
If verification fails (missing, SHA-256 mismatch or version mismatch), the app first shows the third-party disclaimer. Only after you read it and click "I understand, continue download" does it download default RePKG 0.4.0 from the official GitHub release page and verify the archive SHA-256 and the RePKG.exe hash inside it against embedded baselines in memory; files are written only if both match, with an existing file backed up as RePKG.exe.bak and rolled back on failure. Download requests carry no local or account data and can be canceled.
Clicking "Check engine & component" queries the latest upstream notscuffed/repkg release. If a newer version is available, the app asks whether to proceed. Only after you click "Go to download" and read/confirm the third-party disclaimer does it download the new asset from the official GitHub address, compute the archive and RePKG.exe SHA-256 locally, and record them in %LOCALAPPDATA%\NekoPKG\repkg-trusted.json after successful installation. New versions are provided by third-party authors and have not been audited, security-verified or compatibility-tested by this tool's author; locally recorded hashes only detect later file changes and are not a developer signature or security guarantee.
""";
}