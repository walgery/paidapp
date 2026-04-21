# Windows License App Ops Notes

## 关键数据表

| 表 | 用途 |
| --- | --- |
| `Users` | 账号主体，含 `Tier` (`free` / `pro_personal`) |
| `EmailVerificationTokens` | 邮箱验证 6 位码，15 分钟过期 |
| `ActivationCodes` | 激活码 hash，一码绑定一个账号 |
| `LicenseGrants` | 当前生效的 license 条目 |
| `UserDevices` | 设备列表，`InstallationId` 唯一 |
| `UserSessions` | 登录会话，带 `LastHeartbeatAt` / `DeviceId` |

## 支持工单常见操作

### 用户说"旧设备坏了，新设备登录不上"

1. 让用户在新设备登录一次（即便 check-in 返回 409，`RecoveryToken` 也会签发给客户端）
2. 客户端用 `RecoveryToken` 进入 Device Center，查看设备列表
3. Revoke 旧设备 → 槽位释放 → 重新 check-in 即可

如果用户说客户端没有 Device Center 入口，或客户端卡死：

- 后台直接把对应 `UserDevice.RevokedAt = NOW()`
- 同时把该设备的 `UserSession.RevokedAt = NOW()`

### 用户忘记密码 / 邮箱也访问不了

- 要求用户提供订单号、支付邮箱、激活码（如有）
- 人工核验购买证据后，直接在后台：
  - 重置密码
  - 清空所有 `UserDevice` 的绑定
  - 撤销所有活跃 `UserSession`

### 激活码被公开分享

- 把对应 `ActivationCode.RevokedAt = NOW()`
- 相关账号的 `LicenseGrant` 也要 revoke
- 把已绑定账号的 `Tier` 回退到 `free`（如果业务规则如此）

## 需要监控的异常信号

- 同一账号 24 小时内 device check-in 超过 3 次
- 同一 IP 短时间内多个账号登录
- 大量激活码尝试失败（可能是暴力破解）
- 频繁的 `ForceTakeover` 行为（典型的多人共用）
- 同一 `InstallationId` 在多个账号下出现（疑似倒卖）

## 可调节参数

| 参数 | 位置 | 默认值 |
| --- | --- | --- |
| 验证码有效期 | `AuthEndpoints.RegisterAsync` | 15 分钟 |
| 访问 token TTL | `JwtOptions.AccessTokenMinutes` | 15 分钟 |
| 刷新 token TTL | `JwtOptions.RefreshTokenDays` | 30 天 |
| 活跃会话窗口 | `DeviceEndpoints.ActiveSessionWindow` | 15 分钟 |
| 离线宽限期 | `EntitlementService.BuildSnapshot` | 7 天 |
| Free 设备数 / 会话数 | `EntitlementService.BuildSnapshot` | 1 / 1 |
| Pro 设备数 / 会话数 | `EntitlementService.BuildSnapshot` | 3 / 1 |

## 扩展方向

- **企业席位**：在 `LicenseGrant` 上加 `SeatCount`，`UserDevices` 按组织分池
- **订阅续费**：加 `Subscription` 表，定期校验状态并更新 `Users.Tier`
- **签名升级**：当前 `EntitlementSnapshot.Signature` 是占位；换成 RSA/ECDSA 签名
- **离线许可证**：对长期断网用户，发放独立签名的许可证文件（复用 JWT/JWS 结构即可）
