# v2rayN Tsubasa · Windows x64

[下载 Windows 完整版](https://github.com/brian952700/v2rayN/releases/latest/download/v2rayN-windows-64.zip) · [构建记录](https://github.com/brian952700/v2rayN/actions/workflows/tsubasa-windows.yml)

## Fluent R4.5 · Windows x64

- 左侧选择节点管理、订阅分组、路由、DNS 和运行日志。窗口会记住普通尺寸和最大化状态。
- 顶部显示活动节点、地址、端口及当前延迟。列表用勾号表示活动节点，用高亮表示选中行。分享截图前请遮挡服务器地址。
- 单击系统代理或路由的任意位置可展开列表，按 Esc 放弃本次选择。长路由名称可悬停查看，展开后可换行。
- 使用左下角「检查更新」更新主程序。Yamabiko 单独更新，面板中的「协议 2」指本机内核报告的 Tsubasa 通信协议版本。

## Fluent R2

Windows 版统一了窗口、托盘状态图标、菜单、字体和设置面板。Ctrl+L 聚焦搜索，Enter 筛选，Esc 清空，Ctrl+F 分享选中的节点。手动配置常用协议请选「添加节点 → 按协议添加」。Tsubasa 仍通过剪贴板导入。请在左下角「主题」中选择字号、主题色和明暗模式。

## Fluent R3 · Windows

- 工具栏默认只测试选中的节点。下拉菜单可以测试当前列表，批量下载前会确认。按 Esc 或点击停止按钮可取消。
- 点击顶部诊断按钮可查看内核、本地端口、TUN 虚拟网卡、系统 DNS、出口和真连接延迟。复制摘要不包含节点地址、凭据或出口 IP。
- 清理失败节点仅参考最近十分钟内的真连接测试。保护当前节点、筛选外节点和整批失败的结果。自动清理要求同一次订阅工作流已执行测试。
- 手动移除、去重和故障清理的节点存放在本机 guiNDB.db 回收站，含原始连接凭据。可撤销上次操作、全部恢复或手动清空。不要分享数据库。删除订阅或订阅同步替换不进入回收站。
- 切换失败时优先恢复本次运行内上一个启动成功的节点。检测失败不会自动改动系统路由。更新时保留节点、设置和已有内核，内核可分别更新。

## 首次使用和迁移

解压到可写目录，退出旧版后，将旧版整个 guiConfigs 文件夹复制到新程序旁边。请勿复制 bin、binConfigs，勿上传包含节点和订阅信息的个人配置。8.0.6 预览版仍指向上游，首次换到本分支请手动迁移。以后可从左下角的“检查更新”更新。

复制 tsubasa://PASSWORD@example.org:15300?transport=udp&obfs=tls#Home 并按 Ctrl+V。密码和备注需进行 URL 编码。选中后按 Enter。支持 UDP、obfs=tls 或 none。主节点通过本地 SOCKS5 连接 yamabiko，sing-box TUN 使用进程直连规则。不要同时运行其他 TUN。TCP Ping 对这类节点实际测试代理请求耗时。不支持链式代理或策略组。

## 更新与兼容

主程序仅使用 brian952700/v2rayN 的发布包。升级保留 guiConfigs 和已有内核。Yamabiko 可以单独勾选，检查官方最近 30 个发布，跳过预发布、降级和跨代版本。安装前校验 GitHub SHA-256，并核对新旧程序报告的线协议。替换前会停止代理，完成后重新加载。上一版保存在 bin/yamabiko/yamabiko.exe.bak。需回退时先退出程序，再用备份替换同目录的 yamabiko.exe。

首装包含 Yamabiko 314.03，要求服务端支持线协议 2。更新检查不会向节点发送请求，无法判断远端是否升级。跨协议迁移需先确认服务端版本，再手动更换官方 CLI。主程序升级不会强制迁移内核。

## 发布与许可

推送到 windows-tsubasa 后自动测试并发布 v8.1.运行序号。master 留作上游基线。构建脚本 scripts/tsubasa-release.ps1 仅使用干净的发布目录。源码基于 2dust/v2rayN，遵循仓库 LICENSE。随附各独立程序遵循其各自的许可。

- https://github.com/XTLS/Xray-core
- https://github.com/SagerNet/sing-box
- https://github.com/AFK-in-RL/yamabiko （PolyForm Noncommercial 1.0.0，仅限许可允许的非商业用途，见 bin/yamabiko/LICENSE 和 NOTICE）
Required Notice: Copyright 2026 AFK-in-RL (https://github.com/AFK-in-RL)
