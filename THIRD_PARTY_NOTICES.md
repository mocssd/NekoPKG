# 第三方组件声明

本项目在运行时会调用同目录的 `RePKG.exe` 作为核心格式解析引擎。`RePKG.exe` 未作任何修改，按原样随附，其著作权与许可归原作者所有。**本项目原创部分的 CC BY-NC 4.0 非商业条款不适用于 RePKG.exe**，它继续适用下述 MIT 许可。

## RePKG

- 名称：RePKG
- 作者：NotScuffed（Copyright (c) 2019 notscuffed）
- 版本：0.4.0（`0.4.0+e69a76dcdb461f5bdeba01a8a7fa5131a09bcefe`）
- 项目地址：<https://github.com/NotScuffed/repkg>
- 许可：MIT License
- 随附文件 SHA-256：`B5E0D603BAD5BE7C6605C31B96DDFB8BC2391658F777872A56F283AB2038ACF1`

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
- 界面中的猫娘立绘、横幅、空状态、加载立绘与应用图标均为本项目专属原创视觉素材，版权归作者 `mocssd` 所有，含可见水印与 PNG 底层元数据水印，使用时请保留署名（详见 [NOTICE](NOTICE)）。
- 除上述第三方组件外，本项目的界面布局、XAML 样式、检测逻辑、解包封装与文档均为原创实现，未复用原版 GUI 的界面、图标或代码资源。

## 第三方组件检测

程序在「设置与诊断」中会本地校验 `RePKG.exe` 是否存在、版本号与 SHA-256 是否与上述值一致；校验只在本机进行，不会上传任何结果或文件路径。