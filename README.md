# Account Dock · Google 账号中心

Windows 本地账号管理器和 Chrome 扩展。通过账号卡片在独立 Chrome 数据目录中打开 Google 账号、Gemini、Google Play、云端硬盘或 YouTube。支持分组、搜索、收藏、备注和归档。

## 编译与安装

需要 Windows x64、.NET Framework 4.8、PowerShell 和 Google Chrome。在仓库目录运行以下命令，编译并执行离线自测。

```powershell
.\build.ps1
```

首次安装运行 `.\build.ps1 -Install`。脚本会编译、自测、复制程序并注册当前用户的 Chrome Native Messaging 主机。检测到已有安装时会停止，避免覆盖配置。

1. 打开 `%LOCALAPPDATA%\Programs\AccountDock\AccountDock.exe`，添加账号，在打开的 Chrome 窗口中登录。每个配置只登录一个账号。
2. 在常用 Chrome 窗口访问 `chrome://extensions/`，开启开发者模式，点击“加载未打包的扩展程序”。
3. 选择 `%LOCALAPPDATA%\Programs\AccountDock\Extension`，固定扩展，选择服务并点击账号卡片。

## 数据与权限

- 名称和邮箱是本地标签，无法验证当前 Google 登录状态。登录过期后请在 Chrome 中重新登录。
- 账号清单使用当前 Windows 用户的 DPAPI 加密，保存在安装目录的 Data 子目录中。独立浏览器数据位于 `%LOCALAPPDATA%\GoogleLite\Profiles`。不同配置隔离浏览器会话，无法防止同一 Windows 用户访问。
- 首次启动如有本机 Gmail Desk 配置，会复制账号标签并沿用对应浏览器目录。归档只隐藏卡片，登录数据仍保留。
- 扩展仅声明 nativeMessaging 权限。本机组件向扩展提供未归档账号的 ID、名称、邮箱、分组及收藏状态。无需 Gmail API。清单中的 key 是固定扩展 ID 用的公钥。
- 卸载前备份 Data 和浏览器目录。在 Chrome 移除扩展，关闭管理器，移除注册表项 `HKCU\Software\Google\Chrome\NativeMessagingHosts\local.accountdock.launcher` 和安装目录。请保留其他工具仍在使用的浏览器目录。
