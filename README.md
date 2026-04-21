# PaidApp Windows License Skeleton

一个最小可运行的 Windows 付费授权壳工程。没有实际业务功能，只打通
"邮箱注册 → 验证 → 登录 → 激活升级 → 设备/会话限制 → 远程解绑" 这一整条链路。

- `src/Contracts` — 前后端共享的 DTO 和 `FeatureFlag` 枚举
- `src/AuthApi` — ASP.NET Core 8 后端，提供账号、激活、设备、会话接口
- `src/DesktopClient` — WPF 8 桌面客户端壳
- `tests/Contracts.Tests` — 合同类型单元测试
- `tests/AuthApi.Tests` — 后端集成测试（xUnit + `WebApplicationFactory`）
- `tests/DesktopClient.Tests` — 客户端单元测试（`FeatureGateService`）

## 前置条件

- Windows 10 或 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) — 如果只装了 Runtime，`dotnet build` 会失败
- 可选：PostgreSQL 14+（生产场景）。默认用 EF Core 内存数据库，无需安装

## 快速开始

### 还原与构建

```bash
dotnet restore PaidApp.sln
dotnet build PaidApp.sln
```

### 运行后端

```bash
dotnet run --project src/AuthApi/AuthApi.csproj
```

默认会在 `http://localhost:5080` 启动，并且：

- 使用内存数据库 `paidapp-dev`
- 自动 seed 两个激活码：`TEST-PRO-2026-0001`、`TEST-PRO-2026-0002`
- 开发模式下 `Swagger` 可用：<http://localhost:5080/swagger>
- `/healthz` 返回 `{ "status": "ok" }`
- SMTP 默认关闭，验证码会打印到服务器日志而不是实际发送邮件

要切到 PostgreSQL：`appsettings.json` 里把 `Storage:UseInMemoryDatabase` 改成 `false`，并配好 `ConnectionStrings:DefaultConnection`。

### 运行 WPF 客户端

另起一个终端：

```bash
dotnet run --project src/DesktopClient/DesktopClient.csproj
```

客户端默认连接 `http://localhost:5080`，可在 `src/DesktopClient/appsettings.json` 修改。

### 跑测试

```bash
dotnet test PaidApp.sln
```

## 手动验证流程

1. 启动后端
2. 启动客户端
3. `Register` 页 — 输入邮箱和密码，点击 Register
4. 查看后端终端，找到类似 `SMTP disabled. Verification code for foo@example.com is 123456.` 的日志
5. `Verify` 页 — 输入邮箱 + 6 位验证码，点 Verify
6. `Login` 页 — 输入邮箱 + 密码，点 Sign in
   - 登录成功后客户端会自动 check-in 当前设备
7. `Dashboard` 页 — 应该看到 `Tier: free`，只有 Basic Shell 按钮可用
8. `Activation` 页 — 输入 `TEST-PRO-2026-0001`，点 Redeem
9. 回到 `Dashboard` 页 — 应该看到 `Tier: pro_personal`，所有功能按钮都可用
10. `Devices` 页 — 点 Refresh 查看当前设备列表，可以远程 Revoke

## 多设备 / 坏设备恢复场景

1. 在机器 A 登录（占用 1 个设备槽位 + 1 个活跃会话）
2. 在机器 B 用同一个账号登录，尝试 check-in：
   - 如果槽位未满：触发 **并发会话冲突**，返回 409，客户端提示“另一台设备正在使用”
   - 如果槽位已满：返回 409 + `RecoveryToken`，客户端提示去 Device Center 解绑旧设备
3. 在机器 B 登录后，去 `Devices` 页，Revoke 机器 A 的设备记录即可释放槽位
4. 机器 A 的旧会话下次心跳时会失效（因为 `RevokedAt` 被打上）

## 设计要点

- 激活码只是“兑换券”，权益挂在账号上
- 客户端只拿**签名后的授权快照**，关键授权靠服务端决定
- 本地缓存带 7 天离线宽限 (`OfflineGraceUntil`)
- 免费账户：1 台设备 / 1 个并发会话 / 基础功能
- Pro 账户：3 台设备 / 1 个并发会话 / 全部功能
- 设备超额时，**不会把用户锁死**，而是发放 `device_recovery_token` 让用户自助解绑

## 生产化前需要换掉的东西

- `Jwt:SigningKey` — 换成强随机密钥，走 User Secrets 或 Key Vault
- `SmtpOptions` — 接真实 SMTP 服务（SendGrid、SES、Postmark 等）
- `EntitlementSnapshot.Signature` — 现在是占位字符串，换成 JWS 或 detached signature
- PostgreSQL 迁移 — 用 `dotnet ef migrations add Initial` 生成
- 速率限制 — 加 `AspNetCoreRateLimit` 或 Redis-based 限流
- 风控观测 — 记录激活、设备绑定、异常登录

详细规划见 [`docs/superpowers/plans/2026-04-21-windows-license-app.md`](docs/superpowers/plans/2026-04-21-windows-license-app.md)。

## GitHub 与 Release

本仓库带 [GitHub Actions](.github/workflows/release.yml)：当你推送 **以 `v` 开头的 tag**（例如 `v0.1.0`）时，会在 `windows-latest` 上自动：

1. `dotnet publish` **AuthApi** 与 **DesktopClient**（均为 `win-x64`、自包含、单文件）
2. 打包为两个 zip：
   - `AuthApi-win-x64-self-contained.zip` — 内含 `AuthApi.exe`、`appsettings.json`、`start-server.cmd`、说明
   - `DesktopClient-win-x64-self-contained.zip` — 内含 `DesktopClient.exe`、`appsettings.json`、说明
3. 创建 **GitHub Release** 并附上上述两个 zip

### 首次上传并打第一个 Release

```bash
git init
git branch -M main
git add .
git commit -m "Initial commit: Windows license shell (AuthApi + WPF client)"

# 需已安装 GitHub CLI 且已登录: gh auth login
gh repo create paidapp --public --source=. --remote=origin --push --description "Windows paid-app license skeleton (ASP.NET Core + WPF)"

git tag v0.1.0
git push origin v0.1.0
```

若 `paidapp` 仓库名已被占用，把 `gh repo create` 里的名字改成你想要的（例如 `paidapp-license-demo`），再执行一次。

推送 tag 后，在仓库 **Actions** 页查看 `Release` 工作流；完成后在 **Releases** 页下载两个 zip。

### 本地自发布（不上 GitHub）

```bash
dotnet publish src/AuthApi/AuthApi.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish/AuthApi
dotnet publish src/DesktopClient/DesktopClient.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish/DesktopClient
copy packaging\AuthApi\* publish\AuthApi\
copy packaging\DesktopClient\README.txt publish\DesktopClient\
```

`publish/` 已加入 `.gitignore`，不会提交到 Git。
