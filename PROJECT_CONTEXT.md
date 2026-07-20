# PROJECT_CONTEXT

最后更新：2026-07-20

## 1. 项目目标

`Volume Activation Console` 是一个 Windows 10/11 桌面工具，用于：

- 读取 Windows 版本、Build、授权状态、授权通道、部分密钥尾号和 KMS 配置/发现信息。
- 测试用户指定的组织 KMS 主机 TCP 连通性。
- 在用户明确确认后设置组织 KMS、恢复 DNS 自动发现或请求激活。
- 执行 `slmgr.vbs /dli`、`/dlv`、`/xpr`，并在本地导出 TXT/JSON 诊断报告。

产品只服务合法的 Microsoft 批量许可环境。合规原则是“状态检查优先、配置修改受控”，不提供公网 KMS、密钥安装、版本转换、Office 激活或许可证绕过能力。

## 2. 当前状态

- 已有 .NET 8 WPF 应用源码，目标框架为 `net8.0-windows`。
- 已有 Windows 11 风格界面、管理员清单、注册表/WMI 状态采集、`slmgr.vbs` 命令封装、TCP 连通测试和报告导出。
- 已有 `win-x64` / `win-arm64` 自包含单文件构建脚本及 GitHub Actions 工作流。
- 已有 README、MIT License、源项目评审与边界说明。
- 已初始化 Git，默认分支为 `main`；公开远端为 `https://github.com/yyswordsman-CN/KMS-Active`。
- 正式版本 `v1.0.0` 已发布为 GitHub Latest Release，包含 x64、ARM64 ZIP 和 SHA-256 校验文件。
- `v1.0.0` 标签指向提交 `eabfb48`；标签源码已通过 GitHub Actions 运行 `29759895805` 的双架构构建。
- 尚未在 Windows 真机启动应用或执行任何真实授权操作；CI 构建通过不等于运行态验收完成。
- 当前未发现自动化测试项目；正式 Release 已发布，但仍没有代码签名或安装包。

## 3. 关键架构

| 层 | 入口 | 职责 |
|---|---|---|
| UI | `MainWindow.xaml` / `.xaml.cs` | 页面导航、状态渲染、输入校验、确认对话框、命令编排 |
| 状态与系统操作 | `WindowsActivationService.cs` | 注册表/WMI 查询、TCP 探测、`slmgr.vbs` 调用、授权状态映射 |
| 数据模型 | `ActivationSnapshot.cs` | 单次授权状态快照 |
| 报告 | `ReportService.cs` | 将快照和诊断输出写入本地 TXT/JSON |
| Windows 集成 | `app.manifest` / `SystemBackdrop.cs` | UAC、系统兼容性、DPI、Mica 背景 |
| 构建发布 | `build.ps1` / `.github/workflows/build.yml` | 两种 Windows 架构的单文件发布和 ZIP Artifact |

应用当前是轻量 WPF code-behind 结构，没有 MVVM 框架、服务端、遥测、自动更新或远程代码依赖。

## 4. 第一真源与固定决策

- 当前进度和接力点：`PROJECT_CONTEXT.md`。
- 项目执行与安全规则：`AGENTS.md`。
- 用户功能、构建运行和公开边界：`README.md`。
- 从 `netnr/kms` 评审形成的重构依据：`REVIEW.md`。

固定决策：

1. 不复用 `netnr/kms` 的公网 KMS 地址或激活流程，只保留其作为需求与风险评审对象。
2. 不收录 GVLK，不提供 `/ipk`，不做 Office 激活。
3. 只调用 Windows 自带注册表、WMI/CIM 和 `slmgr.vbs`，不下载远程脚本。
4. 用户手工输入组织授权的 KMS 主机；写操作必须明确展示并确认。
5. 诊断数据只在本地处理，默认不上传。

## 5. 当前验证记录

| 检查项 | 状态 | 说明 |
|---|---|---|
| 项目结构与关键配置静态检查 | 已完成 | 已读取 README、评审、项目文件、构建脚本、工作流和核心服务 |
| 安全边界静态核对 | 已完成 | 当前核心服务仅封装 `/skms`、`/ckms`、`/ato`、`/dli`、`/dlv`、`/xpr` |
| GitHub 公开仓库 | 已创建 | `yyswordsman-CN/KMS-Active`，默认分支为 `main` |
| Windows Release 构建 | 已完成 | `v1.0.0` 标签构建运行 `29759895805`：x64、ARM64 均成功 |
| `win-x64` / `win-arm64` ZIP | 已核验 | 发布工作流检查 ZIP 可读且包含 `VolumeActivationConsole.exe` |
| GitHub Release | 已发布 | `v1.0.0` 为 Latest Release；两个 ZIP 和 `SHA256SUMS.txt` 均已上传 |
| Windows 11 UI 与 UAC | 未验收 | 需真机检查启动、DPI、Mica、导航和失败态 |
| 只读授权诊断 | 未验收 | 不应从源码存在推断真实运行成功 |
| 真实 KMS 写操作 | 未执行 | 只有明确授权的隔离测试机和组织 KMS 才允许验证 |

## 6. 已知风险与限制

- `v1.0.0` 是首个公开 Release，尚无跨版本稳定性基线。
- 项目没有自动化测试；主机校验、命令参数拼装、授权状态映射和报告序列化主要依赖人工检查。
- WPF、WMI、Windows 注册表、Mica 和 `slmgr.vbs` 均是 Windows 专用能力，macOS 不能完成等价运行验收。
- 应用清单要求管理员权限，意味着只读查询也会触发 UAC；是否需要进一步降低权限面尚未形成新决策。
- 诊断报告含设备与授权信息，外发前需要用户自行确认脱敏范围。
- 当前构建产物未签名；若进入组织分发，需要确认签名证书、发布渠道和 SmartScreen 策略。
- GitHub Actions 当前对 `actions/checkout@v4`、`setup-dotnet@v4`、`upload-artifact@v4` 给出 Node.js 20 弃用警告；本次构建不受影响，后续应跟随官方稳定版本升级。

## 7. 当前接力点

`v1.0.0` 已完成标签构建、ZIP/EXE 校验、SHA-256 生成和 Latest Release 发布。下一步应在 Windows 11 真机完成只读运行验收，再决定是否继续功能或 UI 迭代。

建议优先级：

1. 在不改授权配置的前提下完成 Windows 11 启动、状态刷新、诊断命令、报告导出和 DPI/窗口布局冒烟测试。
2. 为纯逻辑补最小单元测试，优先覆盖主机校验、授权状态/期限映射和报告输出；真实 `slmgr` 写操作保持人工受控。
3. 若继续扩大分发，补代码签名与 SmartScreen 信誉建设；正式下载统一使用 GitHub Release，不把临时 Workflow Artifact 当长期入口。

任何后续任务完成后，更新本文件的“当前状态”“验证记录”“已知风险”和“当前接力点”。
