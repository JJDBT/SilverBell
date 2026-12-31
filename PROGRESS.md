# SilverBell 2.1.0 正式版 · 2026-12-31

[下载与更新说明](https://github.com/JJDBT/SilverBell/releases/tag/v2.1.0) · [原生构建与测试](https://github.com/JJDBT/SilverBell/actions/runs/52915706518) · [发布校验](https://github.com/JJDBT/SilverBell/actions/runs/52917278615)

本次发布使用提交 `8f9219b` 的原始构建产物。已从公开下载地址取回 Windows x64 安装包、Mac 通用包和 SHA256SUMS.txt，三份文件的 SHA-256 均与发布前留存的文件一致。

- **Windows** 修复从 2.0.2 升级时可能遗留旧登录项的问题。隔离测试覆盖原有数据保留、重复移除、其他启动项保护、安装回退和窗口重建。首装与升级向导在 100% 和 150% 缩放下完成界面复核。
- **Mac** 合入 [PR #3](https://github.com/JJDBT/SilverBell/pull/3) 的账号绑定和回归测试。Apple Silicon 和 Intel 构建机均通过路由与账号切换、插件连接、窗口生命周期、AppKit 渲染和通用应用解包检查。
- **动画** 两端与 2.0.2 的 994 张 PNG 及清单逐个比对一致。共 23 个动作、1,313 个定时帧，其中 136 张双手打字图也用于戳电脑。
- **验证范围** 本地执行 `python tools/check-release.py`、`Test.ps1` 和 [完整安装包构建](RELEASE.md)。窗口时序采用受控测试。真实用户配置的升级、物理双屏和 Mac 上的 Codex 账号切换仍需实机验证。

# SilverBell 2.0.2 键盘动作修正

2026-12-29。以 2.0.1 为底，替换双手打字和戳电脑的画面，静态工作格同步。其余 21 项逐帧核对，清单和图像保持一致。原有自动启动、手账和数据格式不变。

- R2 清单共 23 项、1,313 个定时帧和 994 张透明 PNG。核对 work 的 136 个时间点与 tap_laptop 的 23 个时间点，旧 work 目录已移除。
- Windows 独立目录运行 Test.ps1、完整打包、解包核验、程序预览和播放器测试。100% 与 150% 共 2,626 次绘制。模拟升级和回退不写入真实登录项。预览示例读数不用作测速结论。
- [原生构建记录](https://github.com/JJDBT/SilverBell/actions/workflows/macos.yml) 以 release/v2.0.2 分支的运行结果为准。真实 Codex 用户会话与 Mac 安装体验另行验收。

# SilverBell 2.0.1 历史验收记录

2026-12-28。以公开的 Windows 1.5.4、macOS 1.6.0 预览版和本地 RC4 为基础。保留原生插件入口和本地数据格式。首要目标是两端能随窗口停靠、展示可信的任务状态、响应触摸，并在收起后通过铃铛召回。好感度来信、模型定制和登录监听器保留为 Windows 扩展。

## 已实现和已测

| 范围 | 证据 |
| --- | --- |
| Windows | Test.ps1 通过 174 项播放器检查、80 对鼠标消息、16 步任务状态、收起完成和中止、手账与设置恢复、模拟升级失败和回退。当前回归覆盖单屏六处定位，另有负坐标测试。 |
| Windows 完整动作 | 在测试生成的目录运行 Probe.exe 并传入 R1 目录。23 个动作共 1,317 帧，100% 和 150% 合计 2,634 次绘制。一次本机测试绘制耗时 P95 为 3.21 ms，缓存峰值 198,049,792 字节。摸头松开至首个正确画面冷 49 ms、热 15 ms。窗口消息与渲染耗时不含物理显示延迟。 |
| Windows 安装 | [Windows 原生构建](https://github.com/JJDBT/SilverBell/actions/runs/52307613934/job/161769869986) 验证 23 个动作、解包后预览和 1,009 个文件。本地复测同样的文件清单。独立 CODEX_HOME 使用真实 Codex CLI 注册 2.0.0，再升级至 2.0.1。缓存 1,008 个文件与包内一致。包内 DragonDock.exe --preview 通过。另在临时账户目录调用完整向导的 Install 方法，两次独立构建首次安装分别约 12 秒与 19 秒，复查均约 0.8 秒。向导取消检查没有写入。未修改真实账户或注册实际登录项。 |
| macOS | [macOS 15 Apple Silicon 原生回归](https://github.com/JJDBT/SilverBell/actions/runs/52304762102) 验证 Swift 编译、SQLite 会话、分块日志、AppKit 浮窗、触摸、收起与两档比例的渲染，以及临时签名和 ZIP 解包。这次基线使用合成动画。 |
| 运行素材 | 13 张原画摘要、2 张回退图集、两端支持的 24 个动作名。23 个必需动作有 1,002 个不同路径的透明 PNG，medal 是可选静态姿势。维护者已确认本项目的非商业分发范围，见 [署名](NOTICE.md)。 |
| 完整包 | [按提交查看 Windows 和 macOS 15 原生构建](https://github.com/JJDBT/SilverBell/actions/workflows/macos.yml)。Windows 复验安装器内嵌文件及播放器，Mac 重读应用内 23 个动作，核对首末帧、时长、循环和重触发，并检查解压后启动入口。发行附件复用同一提交通过的两个构建。Mac 通用包在 macOS 15 x86_64 上跑完整素材与解压启动测试，并检查两个架构的签名。此前 Apple Silicon 使用相同 Swift 源码通过了合成动画回归。 |

## 已修复

- 修复 Mac 清单变量遮蔽，避免编译失败。512 像素测试图使用确定的 RGBA8 格式。Windows 的验收工具改为检查每个动作内部画布一致，允许不同动作分别采用 384 与 512 像素。
- 任务开始、中止、并行调用、快速重触发与会话切换分别回归。多路由或多窗口不确定时显示未知。Mac 完成动作播完保留提示，避免切换动作时短暂闪回旧静态图。
- Windows 安装器允许旧市场清单只存在 CRLF 和 LF 差异。拒绝内容改变、同名启动项冲突以及自定义目录覆盖。版本升至 2.0.1，避免不同内容复用 2.0.0 缓存。
- 原始项目已提供 Windows 和 Swift 原生实现，沿用系统框架、现有插件协议、[标准 GitHub 运行器](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) 与受许可的美术。无需额外商业服务。运行包分开存放，构建锁定提交和逐文件摘要。

## 实机边界

未在个人账号做真实登录、系统重启、长时间高负载或跨机型测试。未在实体 Mac 上登录 Codex 做窗口联动，也未覆盖 macOS 13 实机、Intel Mac 与 Codex 的联动、混合 DPI 热插拔和所有独占全屏程序。Windows 未数字签名，Mac 仅本地临时签名，未经公证。实机复核可按 [Mac 测试清单](macOS/TESTING.md) 操作。

构建入口和回退见 [RELEASE.md](RELEASE.md)。
