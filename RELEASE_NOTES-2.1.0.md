# 银铃 SilverBell 2.1.0

这次主要改进了银铃怎样跟着 Codex 出现、怎样收起。双手打字、戳电脑和其余 21 个动作与 2.0.2 一致。

## Windows

- 运行安装向导后，照常点 Codex 的图标。Windows 用当前用户的应用启动事件唤起银铃，无需开机常驻的银铃监听器。已打开 Codex 时可在向导点「一起打开」。
- 等输入框可见且可输入后，银铃从状态条后探出。没有输入框的页面约 18 秒后回退。最后一个主窗口消失时先隐藏，给窗口重建留出时间，再退出。
- 保留个人数据。升级时识别并清理同一配置下由旧版向导建立的登录项，包括 2.0.2。卸载前重新打开向导，选「移除跟随任务」，再退出银铃并卸载本地插件。
- 依赖 Windows 的 Codex 应用启动事件。系统未提供事件或只从托盘恢复时，自动显示可能不触发。详见 [安装与回退](https://github.com/JJDBT/SilverBell/blob/v2.1.0/INSTALL.md)。

## macOS

- 直接打开 SilverBell.app 可一起打开 Codex。已启用的本地插件在连接时也会尝试唤起银铃。单独打开 Codex 空白首页不保证触发。最后一个窗口关闭后银铃会退出。
- 多账号用户可指定一个本地对话来绑定对应账号，亦可解绑。切换账号后请检查绑定。保留多窗口显示未知的保护。感谢 [@18103735510 的贡献](https://github.com/JJDBT/SilverBell/pull/3)。
- 通用应用含 arm64 和 x86_64。面向 macOS 13 及以上的 Apple Silicon Mac。安装方法和多账号命令见 [Mac 指南](https://github.com/JJDBT/SilverBell/blob/v2.1.0/macOS/README.md)。

## 两个平台

右键可查看版本、启动方式和试播双手打字。试播只播放本机动画，不发送消息或消耗模型额度。会话速度仍是估算值。

Windows x64 请下载 SilverBell-2.1.0-windows-x64.exe，Mac 请下载 SilverBell-2.1.0-macOS-universal.zip。请与同一发布页的 SHA256SUMS.txt 核对。Windows 安装器未签名，Mac 使用临时签名且未经公证，请保留系统防护。

原画为 B 站 -洛洛i- 的《gpt娘》，角色与衍生动作限本项目非商业分发。详见 [素材授权](https://github.com/JJDBT/SilverBell/blob/v2.1.0/NOTICE.md)。
