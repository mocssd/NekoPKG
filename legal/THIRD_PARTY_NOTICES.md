# 第三方组件声明

本项目在运行时会调用与 `NekoPKG.exe` 同目录的 `RePKG.exe` 作为核心格式解析引擎；仓库内随附文件位于 `vendor/repkg/RePKG.exe`，构建和发布时会自动复制到程序目录。`RePKG.exe` 未作任何修改，按原样随附，其著作权与许可归原作者所有。**本项目原创部分的 CC BY-NC 4.0 非商业条款不适用于 RePKG.exe**，它继续适用下述 MIT 许可。

## RePKG

- 名称：RePKG
- 作者：NotScuffed（Copyright (c) 2019 notscuffed）
- 版本：0.4.0（`0.4.0+e69a76dcdb461f5bdeba01a8a7fa5131a09bcefe`）
- 项目地址：<https://github.com/NotScuffed/repkg>
- 官方发布页：<https://github.com/notscuffed/repkg/releases/tag/v0.4.0-alpha>
- 许可：MIT License
- 随附文件 SHA-256：`B5E0D603BAD5BE7C6605C31B96DDFB8BC2391658F777872A56F283AB2038ACF1`
- 官方压缩包：`RePKG.zip`（1,554,831 字节），SHA-256：`ABE653915793C86E6D65DC6B4FDA0563BB396EC2945D91CFD127FE8DDA6B684A`

```text
MIT License

Copyright (c) 2019 notscuffed

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## 其他说明

- Wallpaper Engine、Steam、Valve 等名称与商标归其各自权利人所有；本项目为独立非官方工具，与上述公司无任何隶属、合作或授权关系。
- 界面中的猫娘立绘、横幅、空状态、加载立绘与应用图标均为本项目专属原创视觉素材，版权归作者 `mocssd` 所有，使用时请保留署名（详见 [NOTICE.md](NOTICE.md)）。
- 除上述第三方组件外，本项目的界面布局、XAML 样式、检测逻辑、解包封装与文档均为原创实现，未复用原版 GUI 的界面、图标或代码资源。

## 第三方组件检测与下载

程序在「设置与诊断」中会本地校验 `RePKG.exe` 是否存在、版本号与 SHA-256。`0.4.0` 的压缩包与可执行文件基准 SHA-256 内置于 `NekoPKG.exe`；校验只在本机进行，不会上传任何结果或文件路径。

当检测失败（缺失、SHA-256 不匹配或版本不一致）时，程序会弹出组件窗口并先展示“请注意……”第三方组件免责声明；只有用户阅读并点击“我已知晓，继续下载”后，才会从上述 GitHub 官方发布页下载默认组件 `RePKG 0.4.0`（`0.4.0` 是 NekoPKG 的默认核心组件，其压缩包与可执行文件的基准 SHA-256 已内置于 `NekoPKG.exe`），核对内置压缩包 SHA-256 与压缩包内 `RePKG.exe` 的 SHA-256，二者均与内置基准一致后才写入程序目录；已有文件会先备份为 `RePKG.exe.bak`，失败时回滚。下载请求不携带任何本机或账号数据，用户可在下载中取消。`RePKG.exe` 未作修改，仍按 MIT License 提供。

点击「检测引擎与组件」时，程序会查询上游 `notscuffed/repkg` 最新 Release；若发现新版本，先提示是否前往下载。用户点击“前往下载”后必须阅读并确认“请注意……”第三方组件免责声明，程序才会从 GitHub 官方地址下载新版本附件，在本机计算压缩包与 `RePKG.exe` 的 SHA-256，安装成功后写入 `%LOCALAPPDATA%\NekoPKG\repkg-trusted.json` 作为后续完整性校验基准。该新版本由第三方作者提供，本工具作者未对其进行代码审计、安全性验证或兼容性测试；本地记录的哈希仅用于检测文件后续变化，不等同于开发者签名或安全担保。
