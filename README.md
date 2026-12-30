# Account Dock · Google 账号中心

Windows x64 桌面工具，按账号隔离浏览器配置，集中管理网站关联、订阅、2FA 和辅助邮箱。

[下载 Windows x64 预编译包](https://github.com/jianjianzhu/account-dock/releases/latest) · [版本说明](https://github.com/jianjianzhu/account-dock/releases) · [MIT 许可证](LICENSE)

![使用模拟账号的主窗口](docs/dashboard.png)

## 安装或升级

需要 Windows x64、PowerShell 和 [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/10.0)。下载 Release 中的 ZIP，解压到安装目录以外的空文件夹，在该文件夹打开 PowerShell。预编译程序未签名，请核对 Release 的 SHA-256。

- 首次安装运行 `.\build.ps1 -Install`。
- 已有安装请先导出加密备份，关闭主窗口、验证器及扩展弹窗，再运行 `.\build.ps1 -Upgrade`。脚本按文件清单替换程序，保留 Data、原有浏览器配置和其他文件。遇到文件占用时会尝试回滚。完成后在扩展管理页重新加载扩展。
- 启动 `%LOCALAPPDATA%\Programs\AccountDock\AccountDock.exe`。默认按 Chrome、Edge、Brave 的顺序检测。点击「浏览器设置」选择本机可信的 chrome.exe、msedge.exe 或 brave.exe，可恢复自动检测。不同浏览器各用独立的账号目录，首次切换需要重新登录。
- 浏览器扩展可选。脚本为当前用户注册本机通信主机。打开 `chrome://extensions/`、`edge://extensions/` 或 `brave://extensions/`，开启开发者模式，加载 `%LOCALAPPDATA%\Programs\AccountDock\Extension`。扩展打开账号时也遵循桌面端的浏览器设置。

## 快速使用

- 默认使用列表视图。右上角可切换卡片视图，侧栏可切换深浅色。编辑、复制邮箱和归档都在账号旁的「···」菜单中。
- 如果 Chrome 工具栏仍显示灰色的 A，请打开 `chrome://extensions/`，在 Account Dock 卡片上点「重新加载」，核对版本号。

- 点击账号卡片的「详情」设置状态、逗号分隔的标签、订阅和六项安全清单。默认未标记，安全进度由本人核对，不表示 Google 官方风险评分。
- 点击顶部统计项筛选账号。订阅按本机日历计算，首页显示今天至 7 天后的订阅数量（包含自动续费）；打开程序或扩展即可查看，退出后不推送。过期订阅在状态筛选里查找。
- 点击邮箱复制地址。验证器解锁后可以复制当前验证码，15 秒后仅在剪贴板序号未改变时尝试清除，不保证清除第三方剪贴板历史。
- Chrome 扩展支持按标签、服务、网站搜索，显示状态、检查进度和订阅摘要。点击「管理账号」编辑详情。扩展和主窗口可以分别切换深浅色。

## 迁移到新电脑

1. 关闭其他验证器窗口，点击「加密备份」。有主密码时先输入主密码，再设置独立的备份密码（至少 12 个字符）。妥善保管 .adbackup 文件和备份密码。
2. 备份包含已归档和未归档的账号资料、关联网站、标签、订阅、安全清单及已保存的 2FA 和辅助邮箱。使用 AES-256-GCM 与 PBKDF2-SHA256；不复制浏览器数据、登录会话或旧的 Windows 本机主密码。
3. 在新电脑安装后点击「恢复备份」。输入备份密码和新本机主密码；已有主密码则使用当前本机主密码。核对数量再确认。恢复替换整份清单，不合并。原目录保留为同级 Data.old-日期时间。换机后需在浏览器中重新登录。

## 构建与校验

[![Windows CI](https://github.com/jianjianzhu/account-dock/actions/workflows/windows.yml/badge.svg)](https://github.com/jianjianzhu/account-dock/actions/workflows/windows.yml)

每次推送和拉取请求都会在 Windows 上编译、运行桌面端与验证器自测、打包，并从解压后的 ZIP 测试安装、升级、数据保留和回滚。只有推送与 `Directory.Build.props` 版本匹配的 `v主版本.次版本.补丁号` 标签才发布 Release。构建脚本将版本写到输出目录的扩展清单中。直接加载源码目录时使用仓库内的清单。

请从同一版本的 Assets 下载 ZIP 和同名的 `.zip.sha256` 文件。在下载目录运行以下命令并核对结果。校验值用于检查文件是否一致，程序仍未签名。

```powershell
$zip = Read-Host '请输入下载的 ZIP 文件名'
(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -eq ((Get-Content -LiteralPath "$zip.sha256" -Raw) -split '\s+')[0]
```

## 从源码构建

安装 .NET 10 SDK，在仓库目录运行 `.\build.ps1` 编译桌面端、通信桥和验证器并运行自测。首次构建从 NuGet 按锁文件恢复 Otp.NET。使用 `-Package` 生成 ZIP，或使用上面的安装和升级参数。可用 `.\Test-Upgrade.ps1 -Source '构建输出的 app 绝对路径'` 测试安装、回滚和数据保留，测试不写注册表。

## 2FA 与辅助邮箱

通过桌面卡片或扩展的「2FA / 辅助」打开独立本机窗口。首次创建所有账号共用的主密码（至少 6 个字符），点击创建即生效。之后打开任一账号只需输入同一个主密码。解锁后，填写自己的 Base32 验证器密钥或辅助邮箱，点击保存。可只保存其中一项。绑定后请勿把配置转给另一个账号。密钥来自设置验证器时的手动设置页面，不能使用 OAuth 刷新令牌。

窗口支持 30 秒、六位、SHA-1 的 TOTP。点击「显示 10 秒」查看密钥和辅助邮箱。切出时立即遮挡并锁定，输入主密码可继续编辑。草稿只保存在内存中，从首次解锁起 3 分钟后窗口关闭，未保存的内容会丢失。软件不更改 Google 安全设置。请先在 Google 官方页面完成绑定，保留独立恢复方式。

点击「修改主密码」，输入原密码并两次输入新密码。程序在临时目录重新加密并逐一校验当前记录及 .vault.bak，再切换目录。已有的导出备份、历史 Data.old 目录仍使用原来的密码，请单独保管。

主密码校验文件为 Data/master.dat，请与记录一同备份。记录在 Data 下的 .vault 文件内，修改前的密文备份为 .vault.bak。使用 Windows 当前用户 DPAPI，附加由口令和随机盐通过 PBKDF2-SHA256 派生的熵及账号 ID。扩展不接收密钥、验证码或辅助邮箱。丢失口令或 Windows 用户资料可能导致无法恢复，归档不会清除密钥。与浏览器同机存放有风险，重要账号可选择独立设备或安全密钥。

## 关联网站

点击账号旁的「···」→「打开 GitHub」，即可用该账号的独立浏览器配置访问 GitHub 登录页。其他内置网站可在「关联网站」中选择后点「打开网站」，或双击已有记录。登录和授权需要在网站上完成。自定义名称只用于本机记录。

要保存关联记录，请用以下任意方式添加，核对后点「保存关联」。

1. 点击「查看 Google 授权」，核对右上角邮箱。复制页面的应用列表，粘贴到窗口，点「识别关联名称」。仅识别独占一行的已知名称。该页展示第三方连接，无法覆盖全部注册网站。
2. 在「Gmail 导出页」仅选择邮件，下载并解压 Google Takeout 归档。点击「分析邮件文件」，选择 MBOX 或 EML。程序遍历本地文件，只根据收件地址、发件域名和中英文注册类主题匹配。MBOX 正文行只用于定位下一封邮件，不保存原文。也可用「搜索注册邮件」在 Gmail 内手动核对。
3. 输入自定义网站名或从下拉框选择，点「手动添加」。可多选已有行确认或移除。YouTube 属于 Google 服务，使用 Google 账号不代表已创建 YouTube 频道。

同一网站合并证据。卡片优先显示手动确认 ✓，其次是 Google 关联，最后是邮件线索（疑似）。历史邮件可能由他人触发，发件地址也可能伪造。未命中不代表没有账号。没有在线探测、后台扫描或 Gmail API 访问。

在桌面端或扩展搜索网站名可反查账号。「导出关联 CSV」导出当前列表中账号的全部关联，包含邮箱和分组，请妥善保管明文文件。扩展通过本机通信额外接收网站名和状态摘要。

## 数据与权限

- 名称和邮箱是本地标签，无法验证当前 Google 登录状态。登录过期后请在浏览器中重新登录。
- 账号清单使用当前 Windows 用户的 DPAPI 加密，保存在安装目录的 Data 子目录中。独立浏览器数据位于 `%LOCALAPPDATA%\GoogleLite\Profiles`。不同配置隔离浏览器会话，无法防止同一 Windows 用户访问。
- 首次启动如有本机 Gmail Desk 配置，会复制账号标签并沿用对应浏览器目录。归档只隐藏卡片，登录数据仍保留。
- 扩展仅声明 nativeMessaging 权限。本机组件向扩展提供未归档账号的 ID、名称、邮箱、分组及收藏状态。无需 Gmail API。清单中的 key 是固定扩展 ID 用的公钥。
- 卸载前备份 Data 和浏览器目录。在各浏览器移除扩展，关闭管理器，移除注册表项 `HKCU\Software\Google\Chrome\NativeMessagingHosts\local.accountdock.launcher` 及 Microsoft\Edge 和 BraveSoftware\Brave-Browser 下的同名主机项，最后移除安装目录。请保留其他工具仍在使用的浏览器目录。
