# Volume Activation Console

一个界面精致、功能克制的 Windows 11 批量授权状态与企业 KMS 管理工具。

> 本项目仅用于组织已合法取得 Microsoft 批量许可的环境。它不提供公共 KMS 地址、产品密钥库、版本转换、Office 激活或任何许可证绕过功能。

## 功能

- 读取 Windows 版本、Build、授权状态、授权通道和部分密钥尾号
- 显示手工配置及自动发现的 KMS 主机信息
- 测试组织 KMS 主机 TCP 端口连通性
- 设置组织授权的 KMS 主机（`slmgr.vbs /skms`）
- 恢复 DNS 自动发现（`slmgr.vbs /ckms`）
- 向当前合法授权源请求激活（`slmgr.vbs /ato`）
- 运行 `/dli`、`/dlv`、`/xpr` 并导出 TXT/JSON 诊断报告
- Windows 11 Mica 背景、圆角卡片和高 DPI 支持
- 本地运行，无遥测、无服务器端、无敏感信息上传

## 为什么没有“一键激活”和内置密钥

Microsoft 的 KMS 是企业批量许可机制。GVLK 只是 KMS 客户端设置密钥，不是零售许可证，必须配合组织拥有并正确激活的 KMS 主机使用。把设备指向未知公网 KMS 主机既存在合规风险，也把设备的授权请求交给不受信任的第三方。

因此本应用明确不包含：

- `skms.netnr.eu.org` 或其他公共 KMS 服务器
- Windows / Office GVLK 密钥列表
- `/ipk` 版本转换或密钥安装
- Office `OSPP.VBS` 激活
- 自动下载 `vlmcsd`、MAS 或其他激活脚本

## 构建要求

- Windows 11（Windows 10 可运行，但没有完整 Mica 效果）
- .NET 8 SDK
- PowerShell 7 或 Windows PowerShell 5.1

### 一键构建 x64

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\build.ps1 -Runtime win-x64
```

产物：

```text
artifacts/VolumeActivationConsole-win-x64.zip
```

### ARM64

```powershell
.\build.ps1 -Runtime win-arm64
```

## 运行

1. 解压构建产物。
2. 双击 `VolumeActivationConsole.exe`。
3. 接受 UAC 管理员权限提示。
4. 先在“概览”确认当前授权通道。
5. 只有在组织 IT 管理员提供 KMS 地址并确认批量许可有效时，才使用“企业 KMS”。

## 安全与隐私

- 管理员权限通过应用清单明确声明，不使用提权绕过。
- 状态查询来自 Windows 注册表和 `SoftwareLicensingProduct` WMI 类。
- 写操作调用系统自带 `%WINDIR%\System32\slmgr.vbs`。
- 主机输入经过格式和端口范围校验；不支持 IPv6，避免 `slmgr` 的冒号解析歧义。
- 不保存用户输入的 KMS 地址到应用配置；Windows 自身在授权配置中保存该值。
- 不执行 PowerShell 脚本、不下载远程代码、不关闭 Defender。

## GitHub Actions

仓库包含 `.github/workflows/build.yml`，在 `windows-latest` 上构建 `win-x64` 和 `win-arm64` 单文件版本并上传 Artifact。

## 许可证

MIT。此应用没有复制 `netnr/kms` 的代码；该仓库只作为评审对象和需求来源。
