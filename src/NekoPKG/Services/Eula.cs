// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
namespace NekoPKG.Services;

/// <summary>
/// 使用许可与免责声明。首次使用前必须同意；更新条款时递增 Version 即可让用户重新确认。
/// 本文件文本需与仓库 legal/DISCLAIMER.md 保持同步。
/// </summary>
public static class Eula
{
    public const string Version = "1.4";

    public const string TermsText = """
NekoPKG 猫娘壁纸工坊 使用许可与免责声明（版本 1.4）

【重要提示】首次使用本工具前，请仔细阅读本声明的全部内容，特别是责任限制、禁止行为与版权许可条款。你点击“同意并继续”或实际使用本工具，即视为你已阅读、理解并同意受本声明约束；如不同意，请点击“不同意并退出”，不要使用本工具。

一、工具性质与第三方组件
1. 本工具是一款本地运行的 Wallpaper Engine 壁纸辅助提取工具，属于图形界面（GUI）外壳：负责环境检测、界面展示、参数封装与调用本地解包引擎，仅用于处理你本地已合法持有的 .pkg / .mpkg 等文件。
2. 核心的提取/解包功能由第三方组件 RePKG.exe 实现。RePKG 由 NotScuffed 开发，遵循 MIT License，其著作权与许可归原作者所有；作者仅提供 GUI 与调用封装，不控制也不保证第三方组件的行为、输出结果、安全性、可用性或合法性。RePKG 独立于本工具。RePKG 0.4.0 是 NekoPKG 的默认核心组件，其压缩包与可执行文件基准 SHA-256 内置于 NekoPKG.exe；用户确认下载的新版本安装成功后，其哈希仅记录在本机。
3. 本工具不提供、不收录、不托管、不分发、不推广任何 Wallpaper Engine 创意工坊壁纸、图片、视频、模型或其他内容，与 Valve、Steam、Wallpaper Engine 及其关联方无任何隶属、合作或授权关系。
4. 本工具不提供任何绕过付费、订阅、权限校验、数字版权管理（DRM）或访问控制的功能。

二、永久免费与唯一发布渠道
1. 本工具永久免费，无付费版、订阅制、激活码、付费解锁或默认商业授权。
2. 唯一官方发布渠道为 GitHub（https://github.com/mocssd 下的官方仓库）。任何其他渠道获取的安装包、压缩包、修改版、网盘转载、代下服务、捆绑安装包或收费版本均为盗版 / 非官方版本；作者不对其安全性、完整性、合法性及任何后果负责，也不提供支持。
3. 任何声称“官方收费”“付费解锁”“独家授权下载”的行为均与作者无关，请勿轻信。

三、内容风险与合规使用
1. Wallpaper Engine 创意工坊中的部分内容可能包含限制级、成人向、暴力、恐怖或其他敏感内容，亦可能包含受著作权、商标权、肖像权、隐私权或其他权利保护的作品。该等内容由原发布者独立创作、上传并自行承担责任，与本工具作者无关。
2. 你应自行确认：你已年满 18 周岁（或已取得监护人同意），并已遵守你所在国家 / 地区的全部适用法律法规，包括但不限于关于未成年人保护、淫秽色情信息管控、网络安全、数据安全、著作权保护、个人信息保护等规定，以及 Steam / Wallpaper Engine 的用户协议与创意工坊规则。
3. 你仅可在法律允许的范围内，将本工具用于个人学习、技术研究、个人备份，或访问你本人已合法订阅、购买或有权访问的本地内容。请勿在公共场所、直播、录屏或任何面向未成年人的场景中展示或传播解包所得内容。
4. 因违反上述规定产生的一切法律责任均由你自行承担。

四、禁止行为
1. 严禁将解包所得的图片、视频、模型、音频、文本或其他内容用于任何形式的传播、发布、上传、分享、出售、出租、二次分发、公开演示或商业利用。
2. 严禁传播、制作、贩卖、公开展示任何法律法规禁止的淫秽、色情、低俗、暴力、恐怖、侵权或其他违法不良信息，尤其严禁向未成年人传播。
3. 严禁利用本工具侵犯他人的著作权、商标权、肖像权、隐私权、名誉权或其他合法权益，严禁将他人作品冒充为自己的原创作品。
4. 因违反上述禁止行为产生的一切法律责任均由你自行承担。

五、版权许可与二次开发
1. 除第三方组件与另有说明的内容外，本项目的原创部分（GUI 与交互代码、检测与调用封装代码、文档、猫娘立绘/横幅/图标等视觉素材）按 Creative Commons Attribution-NonCommercial 4.0 International（CC BY-NC 4.0，链接：https://creativecommons.org/licenses/by-nc/4.0/）许可授权。你可以为非商业目的复制、分发、修改和二次开发本项目。
2. 禁止任何直接或间接商业用途，包括但不限于出售、付费下载、付费服务、广告或流量变现、商业产品捆绑、商业分发、以本项目为基础的付费产品等。商业使用须事先取得作者 mocssd 的另行书面授权。
3. 二次开发或分享修改版时，必须保留 mocssd 署名、版权声明、许可声明与链接、免责声明、原仓库链接，并注明是否修改及修改内容；必须保留界面署名、代码版权头、图片可见水印、PNG 元数据水印等署名信息，不得故意删除、遮挡、篡改，不得冒充官方版本或暗示作者 mocssd 为修改版背书；修改版必须继续适用 CC BY-NC 4.0，不得附加限制下游行使许可权利的条款或技术措施。
4. 二次开发、修改版及衍生作品由修改者独立负责。作者不对任何二次开发的代码、安全性、合法性、内容、可用性或后果承担任何责任，不提供技术支持、更新或担保；如本说明与 LICENSE 中 CC BY-NC 4.0 正文冲突，以 CC BY-NC 4.0 正文为准。
5. 第三方组件 RePKG.exe 继续遵循其原有 MIT License，不受本条非商业限制约束。

六、隐私与联网说明
1. 本工具不收集、不存储、不上传任何个人隐私数据；无遥测统计、无账号系统、无广告、无崩溃上报、无自动后台上传。
2. 程序仅在本机读取 Steam 安装与库目录、Wallpaper Engine 目录、创意工坊目录、你主动指定的目录、你选择的 .pkg / .mpkg 文件及程序自身设置文件；设置与本地组件可信记录仅保存在本机 %LOCALAPPDATA%\NekoPKG 目录。
3. 本工具不进行与功能无关的后台联网、遥测或数据上传。以下场景会发起 HTTPS 请求：（1）你点击“检查更新”时，程序向 GitHub 官方 API（api.github.com）发起只读 GET，查询本工具自身的 Release；（2）核心组件缺失或校验异常时，启动后的组件检测、你点击“检测引擎与组件”或提取前检测发现 RePKG.exe 缺失、SHA-256 不匹配或版本不一致，程序会弹出组件窗口并先展示“请注意……”第三方组件免责声明，只有你阅读并点击“我已知晓，继续下载”后，才会从 GitHub 官方发布页（github.com 及 *.githubusercontent.com）下载并校验默认组件 RePKG 0.4.0（压缩包与可执行文件基准 SHA-256 已内置于 NekoPKG.exe），你可在下载过程中取消；（3）你点击“检测引擎与组件”且本地引擎有效时，程序向 GitHub 官方 API（api.github.com/repos/notscuffed/repkg/releases/latest）发起只读 GET，查询上游第三方组件 RePKG 是否发布新版本；（4）下载新版本组件时，仅在你查看“检测到新版本……”提示并进一步阅读、确认“请注意……”第三方组件免责声明后，程序才从 GitHub 官方地址下载该新版本的 RePKG 附件。以上请求不携带账号、Token、Cookie、Steam 路径、用户名、机器名、设备标识、设置内容或任何日志；GitHub 可能按其自身隐私政策记录 IP 等常规网络信息。除上述场景外，启动扫描、日常使用不进行无关联网。
4. “前往 GitHub 发布页”仅调用系统默认浏览器打开 GitHub 网页；第三方组件检测与 SHA-256 计算仅在本机进行，不上传任何数据；本地可信记录 %LOCALAPPDATA%\NekoPKG\repkg-trusted.json 仅保存在本机，不上传。

七、更新、组件下载与第三方组件检测
1. 本工具更新信息来自 GitHub 官方 Release API，仅用于提示是否存在新版本与展示发布说明；作者不保证 GitHub 服务的可用性、准确性或及时性。本工具不会自动下载或自动执行自身更新。
2. 第三方组件检测仅在本机核对 RePKG.exe 的存在性、版本与 SHA-256 哈希：0.4.0 的压缩包与可执行文件基准 SHA-256 内置于 NekoPKG.exe；你确认下载的新版本安装成功后，本机计算出的 SHA-256 记录在 %LOCALAPPDATA%\NekoPKG\repkg-trusted.json，作为后续完整性校验基准。检测结果不上传。
3. 当检测到 RePKG.exe 缺失、SHA-256 不匹配或版本不一致时，程序弹出组件窗口并先展示“请注意……”第三方组件免责声明；只有你阅读并点击“我已知晓，继续下载”后，才会从 GitHub 官方发布页下载默认组件 RePKG 0.4.0（0.4.0 是 NekoPKG 的默认核心组件，其压缩包与 RePKG.exe 的基准 SHA-256 内置于 NekoPKG.exe，不读取磁盘校验文件，也不从网络获取校验值）。下载内容仅在内存中核对压缩包与可执行文件的内置 SHA-256，两项均通过后才会写入程序目录，已有文件会先备份为 RePKG.exe.bak，失败时回滚。你可在下载过程中随时取消；点击“暂不下载”、关闭窗口、取消或失败都不会发起下载或留下半成品文件。
4. 当你点击“检测引擎与组件”且本地引擎有效时，程序会查询上游 notscuffed/repkg 最新 Release；若其版本高于本地当前通过校验的 RePKG 版本，会弹出提示显示新版本号、仓库地址、发布页与下载链接，并询问是否前往下载。你可选择暂不更新、关闭窗口或仅前往 GitHub 发布页，程序不会强迫安装。
5. 若你选择前往下载，程序会先展示“请注意……”第三方组件免责声明；只有你阅读并点击“我已知晓，继续下载”后，才会从 GitHub 官方地址下载新版本附件。程序在内存中计算压缩包与 RePKG.exe 的 SHA-256，安装成功后把该版本哈希写入本机可信记录；若写入失败会回滚安装。
6. 新版本 RePKG 由第三方作者 NotScuffed 提供，本工具作者未对该版本进行代码审计、安全性验证或兼容性测试，不保证上游账号、发布页、下载链接或文件未被篡改、投毒、下架、存在缺陷或兼容性问题；下载、安装和使用新版本的风险由你自行承担。本地记录的哈希是你在本次确认下载时在本机计算的值，仅用于检测文件后续变化，不等同于开发者签名、代码审计结论或安全担保。若发布目录或本机环境允许其他账户写入程序文件或本地可信记录，完整性校验仍可能被绕过，请按 README 建议收紧发布目录 ACL。

八、知识产权与水印
1. NekoPKG 名称、界面设计、代码、文档、猫娘视觉素材及可见/元数据水印的相关权益归作者 mocssd 所有（第三方组件与法律法规另有规定的除外）。
2. 禁止恶意抢注、冒充作者、去除水印后冒充原创、倒卖或冒用本项目进行商业宣传。
3. 图片与源文件中的时间戳、哈希与 Git 提交记录仅作为权属与来源的辅助证据，不构成对法律结果的保证。

九、责任限制与赔偿
1. 本工具按“现状”提供，不作任何明示或默示的担保，包括但不限于适销性、特定用途适用性、不侵权、无错误、不间断运行或结果准确性的担保。
2. 在适用法律允许的最大范围内，本工具的作者、贡献者、维护者及分发者不对你因下载、安装、使用或无法使用本工具而产生的任何直接、间接、附带、特殊、惩罚性或后果性损失（包括但不限于数据丢失、设备损坏、账号封禁、版权索赔、行政处罚、刑事追责等）承担任何责任。
3. 你使用本工具解包、保存、使用或处理任何内容的行为及其后果，均由你自行承担；因你违反法律法规、本声明或第三方权利而引发的任何争议、投诉、索赔或法律责任，亦由你自行承担。若因此使作者遭受损失、投诉或索赔，你应承担相应责任。
4. 第三方渠道的盗版/修改版、二次开发版本、第三方组件及其新版本引起的任何问题与作者无关。

十、其他
1. 本声明不构成法律意见；如你对自身行为的合法性存在疑问，请在使用前咨询专业法律人士。
2. 本工具作者可在未来版本中更新本声明；更新后的声明随版本发布，继续使用即视为接受更新后的内容。
3. 本声明的解释与适用，以对你所在地区具有管辖权的法律法规为准。如本声明任何条款被认定为无效或不可执行，不影响其余条款的效力。
""";

    public const string TermsTextEn = """
NekoPKG Catgirl Wallpaper Workshop — License and Disclaimer (Version 1.4)
English translation for convenience only. If there is any discrepancy or conflict between this English translation and the Chinese version, the Chinese version shall prevail.

[IMPORTANT] Please read this entire statement carefully before first use, especially the sections on limitation of liability, prohibited conduct and copyright licensing. By clicking "Agree and Continue" or using this tool, you confirm that you have read, understood and agreed to be bound by this statement. If you do not agree, click "Decline and Exit" and do not use this tool.

1. Nature of the Tool and Third-Party Components
1.1 This is a locally running GUI wrapper for Wallpaper Engine wallpaper extraction. It handles environment detection, presentation, argument assembly and calling a local unpacking engine, and is only for .pkg / .mpkg files that you lawfully hold locally.
1.2 Core extraction/unpacking is performed by the third-party component RePKG.exe, developed by NotScuffed under the MIT License. The author provides only the GUI and invocation wrapper and does not control or guarantee the third-party component's behavior, output, security, availability or legality. RePKG is independent of this tool. RePKG 0.4.0 is the default engine; the archive and executable baseline SHA-256 are embedded in NekoPKG.exe. Hashes of newly downloaded versions confirmed by the user are stored only locally after installation.
1.3 This tool does not provide, host, distribute or promote any Wallpaper Engine Workshop wallpapers, images, videos, models or other content, and has no affiliation, partnership or authorization relationship with Valve, Steam, Wallpaper Engine or their affiliates.
1.4 This tool provides no function for bypassing payment, subscriptions, permission checks, DRM or access controls.

2. Free of Charge and Sole Official Channel
2.1 This tool is permanently free, with no paid edition, subscription, activation code, paid unlock or default commercial license.
2.2 The sole official channel is GitHub (official repositories under https://github.com/mocssd). Any package obtained elsewhere — mirrors, reposts, modified editions, paid copies or bundles — is unofficial/pirated; the author is not responsible for it and provides no support.
2.3 Any claim of "official paid version", "paid unlock" or "exclusive authorized download" is unrelated to the author.

3. Content Risks and Compliant Use
3.1 Workshop content may include age-restricted, adult, violent, horror or otherwise sensitive material, or works protected by copyright, trademark, portrait, privacy or other rights. Such content is created and uploaded by its publishers, who bear sole responsibility.
3.2 You must confirm that you are at least 18 years old (or have guardian consent) and comply with all applicable laws and regulations in your jurisdiction, Steam / Wallpaper Engine terms and Workshop rules.
3.3 You may use this tool only as permitted by law, for personal study, technical research, personal backup, or accessing local content you lawfully subscribed to, purchased or are entitled to access. Do not display or distribute extracted content in public, in streams, recordings or anywhere accessible to minors.
3.4 You bear all legal responsibility arising from any violation of the above.

4. Prohibited Conduct
4.1 You are strictly prohibited from distributing, publishing, uploading, sharing, selling, renting, redistributing, publicly displaying or commercially exploiting extracted images, videos, models, audio, text or other content in any form.
4.2 You are strictly prohibited from spreading, producing, selling or publicly displaying unlawful, obscene, pornographic, vulgar, violent, terroristic, infringing or otherwise harmful content, especially to minors.
4.3 Do not use this tool to infringe copyrights, trademarks, portrait rights, privacy, reputation or other lawful rights, or to pass others' works off as your own.
4.4 You bear all legal responsibility for violations of these prohibitions.

5. Copyright License and Secondary Development
5.1 Except for third-party components and content otherwise noted, original parts of this project (GUI and interaction code, detection and wrapper code, documentation, catgirl artwork/banners/icons) are licensed under Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC 4.0, https://creativecommons.org/licenses/by-nc/4.0/). You may copy, distribute, modify and build upon the project for non-commercial purposes.
5.2 Any direct or indirect commercial use is prohibited, including sale, paid downloads, paid services, advertising or traffic monetization, commercial bundling, commercial distribution or paid products based on this project. Commercial use requires prior written permission from the author mocssd.
5.3 Modified versions must retain the mocssd attribution, copyright and license notices and links, this disclaimer and the original repository link, and must state whether and what changes were made. Interface attribution, code copyright headers, visible image watermarks and PNG metadata watermarks must be retained and must not be removed, obscured or tampered with. Modified versions must not impersonate the official build or imply endorsement by mocssd, and must remain under CC BY-NC 4.0 without additional restrictions or technical measures against downstream license rights.
5.4 Secondary developers and modified/derived works are solely their authors' responsibility. The original author provides no warranty, support, updates or liability for them. If this statement conflicts with the CC BY-NC 4.0 legal text or LICENSE, the CC BY-NC 4.0 text prevails.
5.5 Third-party RePKG.exe remains under its original MIT License and is not subject to the non-commercial restriction above.

6. Privacy and Network Access
6.1 This tool collects, stores and uploads no personal private data; there is no telemetry, account system, advertising, crash reporting or automatic background upload.
6.2 Locally, the program reads only Steam installation/library directories, Wallpaper Engine and Workshop directories, directories you explicitly select, .pkg / .mpkg files you choose, and its own settings. Settings and local component trust records stay in %LOCALAPPDATA%\NekoPKG.
6.3 HTTPS requests occur only when: (1) you click "Check for updates" (read-only GET to api.github.com for this tool's releases); (2) the core component is missing or fails verification, during startup/engine checks or pre-extraction checks — after showing the "Please note..." third-party disclaimer and only after you click "I understand, continue download", the default RePKG 0.4.0 is downloaded from official GitHub release hosts and verified against hashes embedded in NekoPKG.exe; (3) you click "Check engine & components" with a valid local engine (read-only GET to api.github.com/repos/notscuffed/repkg/releases/latest); (4) you confirm the new-version disclaimer and choose to download a newer RePKG release from official GitHub hosts. These requests carry no account, token, cookie, Steam path, username, machine name, device identifier, settings or logs. GitHub may log IP and standard network information under its own privacy policy. No unrelated background networking occurs.
6.4 Opening the GitHub release page uses your default browser. Component verification and SHA-256 calculation are local; %LOCALAPPDATA%\NekoPKG\repkg-trusted.json stays on your machine.

7. Updates, Component Downloads and Third-Party Verification
7.1 Update information comes from the GitHub Releases API and is used only to show version information and release notes. The tool never downloads or executes self-updates automatically.
7.2 Component verification checks only local existence, version and SHA-256 of RePKG.exe. Results are never uploaded.
7.3 When RePKG.exe is missing, fails hash verification or has an unexpected version, the component window first shows the third-party disclaimer. Only after you read and click "I understand, continue download" will default RePKG 0.4.0 be downloaded from official GitHub release hosts and verified in memory; both archive and executable hashes must match embedded baselines before installation, with an existing file backed up as RePKG.exe.bak and rolled back on failure. Cancelling, closing or declining leaves no partial files.
7.4 If "Check engine & components" finds a newer upstream release than the verified local version, the tool shows the new version, repository, release page and download link and asks whether to proceed. You may skip, close or just open the release page; installation is never forced.
7.5 If you choose to download, the third-party disclaimer is shown first. After confirmation, the archive and executable are hashed in memory; after successful installation the hashes are recorded in the local trust file, with rollback if recording fails.
7.6 New RePKG versions are provided by third-party author NotScuffed and have not been audited, security-verified or compatibility-tested by this tool's author. You bear the risks of downloading, installing and using them. Locally recorded hashes reflect the files at download time and are not a developer signature, audit conclusion or security guarantee; if other accounts can write to program files or the local trust record, integrity checks may be bypassed.

8. Intellectual Property and Watermarks
8.1 Rights in the NekoPKG name, interface design, code, documentation, catgirl artwork and visible/metadata watermarks belong to mocssd, except third-party components and as required by law.
8.2 Malicious squatting, impersonating the author, removing watermarks and claiming originality, reselling or misusing the project for commercial promotion are prohibited.
8.3 Timestamps, hashes and Git history are ancillary evidence of provenance only and do not guarantee legal outcomes.

9. Limitation of Liability and Indemnity
9.1 This tool is provided "AS IS" without express or implied warranties, including merchantability, fitness for a particular purpose, non-infringement, error-free or uninterrupted operation or accuracy of results.
9.2 To the maximum extent permitted by law, the author, contributors, maintainers and distributors are not liable for any direct, indirect, incidental, special, punitive or consequential damages (including data loss, device damage, account bans, copyright claims, administrative or criminal liability) arising from downloading, installing, using or being unable to use this tool.
9.3 You bear sole responsibility for unpacking, saving, using or handling any content with this tool, and for any disputes, complaints, claims or legal liability arising from your violation of law, this statement or third-party rights. You shall indemnify the author for losses, complaints or claims caused by your conduct.
9.4 The author is not responsible for pirated/modified builds, secondary developments, third-party components or new versions thereof.

10. Miscellaneous
10.1 This statement is not legal advice; consult a qualified professional if you are unsure about legality.
10.2 The author may update this statement in future releases; continued use after an update constitutes acceptance of the updated statement.
10.3 This statement is governed by the laws of the jurisdiction applicable to you. If any clause is held invalid or unenforceable, the remaining clauses remain in effect.
""";

    public static string GetTermsText(string? language)
        => LocalizationService.Normalize(language) == LocalizationService.English ? TermsTextEn : TermsText;
}