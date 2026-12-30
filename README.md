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

## 关联网站

点击账号卡片的「关联网站」，选择以下任意方式。核对结果后点「保存关联」。

1. 点击「Google 关联页」，核对右上角邮箱。复制页面的应用列表，粘贴到窗口，点「识别关联名称」。仅识别独占一行的已知名称。该页展示第三方连接，无法覆盖全部注册网站。
2. 在「Gmail 导出页」仅选择邮件，下载并解压 Google Takeout 归档。点击「分析邮件文件」，选择 MBOX 或 EML。程序遍历本地文件，只根据收件地址、发件域名和中英文注册类主题匹配。MBOX 正文行只用于定位下一封邮件，不保存原文。也可用「搜索注册邮件」在 Gmail 内手动核对。
3. 输入自定义网站名或从下拉框选择，点「手动添加」。可多选已有行确认或移除。YouTube 属于 Google 服务，使用 Google 账号不代表已创建 YouTube 频道。

同一网站合并证据。卡片优先显示手动确认 ✓，其次是 Google 关联，最后是邮件线索（疑似）。历史邮件可能由他人触发，发件地址也可能伪造。未命中不代表没有账号。没有在线探测、后台扫描或 Gmail API 访问。

在桌面端或扩展搜索网站名可反查账号。「导出关联 CSV」导出当前列表中账号的全部关联，包含邮箱和分组，请妥善保管明文文件。扩展通过本机通信额外接收网站名和状态摘要。

## 数据与权限

- 名称和邮箱是本地标签，无法验证当前 Google 登录状态。登录过期后请在 Chrome 中重新登录。
- 账号清单使用当前 Windows 用户的 DPAPI 加密，保存在安装目录的 Data 子目录中。独立浏览器数据位于 `%LOCALAPPDATA%\GoogleLite\Profiles`。不同配置隔离浏览器会话，无法防止同一 Windows 用户访问。
- 首次启动如有本机 Gmail Desk 配置，会复制账号标签并沿用对应浏览器目录。归档只隐藏卡片，登录数据仍保留。
- 扩展仅声明 nativeMessaging 权限。本机组件向扩展提供未归档账号的 ID、名称、邮箱、分组及收藏状态。无需 Gmail API。清单中的 key 是固定扩展 ID 用的公钥。
- 卸载前备份 Data 和浏览器目录。在 Chrome 移除扩展，关闭管理器，移除注册表项 `HKCU\Software\Google\Chrome\NativeMessagingHosts\local.accountdock.launcher` 和安装目录。请保留其他工具仍在使用的浏览器目录。
