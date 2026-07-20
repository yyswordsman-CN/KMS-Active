# KMS-Active 项目规则

## 1. 项目定位

本项目的产品名为 `Volume Activation Console`，是面向 Windows 10/11 的 .NET 8 WPF 桌面工具。它用于读取 Windows 批量授权状态、诊断授权信息，并在用户明确授权后管理其组织自有的 KMS 主机。

`PROJECT_CONTEXT.md` 是当前进度、接力点、已知风险和验证状态的第一真源；`README.md` 是用户功能、构建和合规说明；`REVIEW.md` 记录项目从 `netnr/kms` 评审中形成的安全边界。

## 2. 不可突破的合规与安全边界

- 仅支持组织已经合法取得的 Microsoft 批量许可环境。
- 不得内置、推荐或默认填充任何公共/第三方 KMS 地址。
- 不得收录 GVLK、零售密钥或其他产品密钥库，不得增加 `/ipk`、版本转换、许可证绕过逻辑。
- 不得增加 Office 激活、`OSPP.VBS`、`vlmcsd`、MAS 或任何远程下载/执行脚本。
- 不得关闭或规避 Defender、UAC、代码签名、系统授权或其他安全控制。
- `/skms`、`/ckms`、`/ato` 属于真实系统写操作。实现和测试必须保持用户可感知、需明确确认，禁止在自动化测试、构建或启动阶段静默执行。
- KMS 地址只能来自用户或其组织 IT 管理员。连通成功仅代表 TCP 可达，不得表述为许可证有效或激活一定成功。
- 诊断导出可能包含计算机名、激活 ID、部分密钥、授权通道和 KMS 主机；默认本地处理，不上传外部服务，回复中不展开这些明细。

## 3. 代码结构

- `src/VolumeActivationConsole/MainWindow.xaml`：主窗口、导航、状态卡和操作界面。
- `src/VolumeActivationConsole/MainWindow.xaml.cs`：UI 状态、事件处理、确认流程和服务编排。
- `src/VolumeActivationConsole/Services/WindowsActivationService.cs`：注册表/WMI 查询、KMS TCP 探测及 `slmgr.vbs` 调用。
- `src/VolumeActivationConsole/Services/ReportService.cs`：本地 TXT/JSON 诊断报告导出。
- `src/VolumeActivationConsole/Models/ActivationSnapshot.cs`：授权状态快照模型。
- `src/VolumeActivationConsole/app.manifest`：管理员权限、系统兼容性和 DPI 声明。
- `build.ps1`：`win-x64` / `win-arm64` 单文件发布及 ZIP 打包。
- `.github/workflows/build.yml`：Windows GitHub Actions 构建入口。
- `.github/workflows/release.yml`：从指定成功构建中核验并发布 GitHub Release。
- `docs/releases/`：各版本 Release Notes；文件名必须与版本标签一致。

保持当前轻量架构。没有明确需求时，不引入 MVVM 框架、依赖注入容器、遥测、服务端或自动更新机制。

## 4. 实现约定

- 使用 C#、可空引用类型和 async/await，沿用项目现有命名和 WPF 事件模式。
- 状态读取优先使用 Windows 自带注册表、WMI/CIM 和 `slmgr.vbs`，不依赖第三方激活服务。
- 新增系统命令时，参数必须固定或经过严格校验；不得把未校验的用户输入拼接进命令行。
- 管理员写操作与只读查询在界面和代码中保持清晰分层，并显示执行结果和失败原因。
- 不吞掉会影响用户判断的异常；允许降级时，界面应明确哪些字段未能读取。
- 报告字段发生变化时，同步检查 TXT、JSON、界面文案和隐私说明。
- 面向用户的中文文案保持克制准确，不把“检测到 KMS”“端口可达”和“Windows 已授权”混为一谈。
- UI 沿用 Windows 11 原生、克制、信息优先的视觉方向；不得使用 Emoji、远程字体、外部 CDN 或无关装饰。

## 5. 构建与验证

主要验证环境为 Windows 11，需安装 .NET 8 SDK 和 PowerShell。

```powershell
dotnet restore .\src\VolumeActivationConsole\VolumeActivationConsole.csproj -r win-x64
dotnet build .\src\VolumeActivationConsole\VolumeActivationConsole.csproj -c Release -r win-x64
.\build.ps1 -Runtime win-x64
.\build.ps1 -Runtime win-arm64
```

交付前按改动风险执行验证：

1. 至少完成 Release 构建；涉及发布时，再验证两个架构的 ZIP 产物。
2. 在 Windows 11 上检查启动、UAC、DPI、窗口缩放、导航及空态/失败态。
3. 只读路径至少覆盖刷新状态、`/dli`、`/dlv`、`/xpr` 和 TXT/JSON 导出。
4. KMS 写路径仅可在用户明确指定的隔离测试机和组织授权主机上人工验收；记录目标与结果，不在普通开发机试跑。
5. 修改主机校验、命令拼装或状态映射时应补单元测试；为便于测试，可以先抽离纯函数或进程执行接口，但不要顺手重构无关代码。
6. 无法在当前平台执行 Windows 验证时，明确写“代码/静态检查通过，Windows 运行态未验收”，不得表述为完整通过。

## 6. 修改与交付

- 先读取 `PROJECT_CONTEXT.md`，再按任务需要读取相关源文件；不要一次性加载全部代码。
- 只做本轮必要改动，不回滚用户已有内容，不顺手扩大功能范围。
- 涉及真实授权配置、删除、发布、推送、签名或上传产物时，先确认目标和安全开关。
- GitHub Release 必须来自同一版本标签的成功构建，上传前检查 ZIP 完整性、EXE 存在性和 SHA-256；不得把未验收或来源不明的本地文件直接发布。
- 修改后同步更新 `PROJECT_CONTEXT.md` 的当前状态、验证结果、接力点和风险；架构、安全边界或构建方式变化时同步更新本文件与 `README.md`。
- 交付说明必须区分：本地源码完成、Windows 构建通过、真实运行验收、发布产物生成、对外发布。未发生的阶段不得声称完成。
