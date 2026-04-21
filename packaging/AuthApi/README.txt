PaidApp AuthApi (self-contained, from GitHub Release zip)
===========================================================

解压 AuthApi-win-x64-self-contained.zip 后，双击 start-server.cmd。

默认
----
- 监听 http://0.0.0.0:5080（所有网卡，见 appsettings.json 的 "Urls"）
- 内存数据库，进程退出后数据清空
- SMTP 关闭，验证码打印在本控制台

客户端连接
----------
在另一台机器的 DesktopClient 的 appsettings.json 里设置：
  "BaseUrl": "http://<本机局域网IP>:5080"

防火墙
------
首次运行允许访问专用网络。若被拦截，管理员 PowerShell：
  New-NetFirewallRule -DisplayName "PaidApp AuthApi" -Direction Inbound `
    -LocalPort 5080 -Protocol TCP -Action Allow
