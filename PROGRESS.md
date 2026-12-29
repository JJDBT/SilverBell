# 2.0.91 开发验收 · 2026-12-29

- 范围已确认。两端在插件握手早于桌面窗口时异步等待最多 30 秒，多会话只显示一只，最后一个窗口关掉后退出。右键能查运行版本与来源，并在本地试播一轮打字。只在测试分支运行，不替换现用安装或发布。
- 基线。7d79cf1 的 Test.ps1 通过，独立 SILVER_HOST_TEST 先初始化、再 ping、450 毫秒后给窗口信号，3 秒后仍没有桌宠。原回归只在插件启动前提供窗口信号。
- Windows 本机执行 Test.ps1 通过，含 178 项播放器检查、主窗口先到、两条插件连接先到、重复初始化、限时等待、窗口关闭时保持通信打开、试播和真实任务抢占、模拟升级回退。测试进程使用独立配置，窗口信号为模拟，未动现用插件。
- 双端构建及新包结果见[测试分支检查](https://github.com/JJDBT/SilverBell/actions/workflows/macos.yml?query=branch%3Afeature%2Fplugin-lifecycle)。验收时要区分插件已加载但窗口还没出现与客户端根本没有加载插件。仅前者可通过等待补救。已登录的原图标冷启动、真实 Mac 和用户验收仍待实测。

# 2.0.90 启动方式测试 · 2026-12-29

- [范围和手动验收](LIFECYCLE.md)。目标是双端无需发送消息、最后一个窗口关闭后退出、无开机常驻。沿用现有原生应用和 Codex 本地插件接口。
- Windows 的 2.0.1 基线和去除登录项后的 Test.ps1 已通过。独立配置使用真实 Codex app-server 初始化、创建两个本地空会话，未发送用户请求。只靠 SessionStart 没有观察到启动。改用插件本地工具后，两个会话共用一只桌宠。模拟关闭时，测试用标识因路径中额外的点号不一致；规范化路径后，在服务仍运行时桌宠及通信进程均退出。
- 试验范围不等于已登录的桌面冷启动。未登录的独立桌面窗口没有触发插件。保留可选的联合入口解决首页触发不确定性。不更改原图标和现用安装。[首轮 Windows 和 Apple Silicon 构建](https://github.com/JJDBT/SilverBell/actions/runs/52442596569) 的完整包通过了正式素材回归和无宿主通信入口检查。新增 Windows Test.ps1 的 175 项播放检查、双端 tools/check-lifetime.py 合成窗口信号回归，覆盖等待、短暂切换、末窗口退出、通信仍打开时进程终止。本机 Windows 已通过。双端 CI 验证见 [测试分支](https://github.com/JJDBT/SilverBell/actions/workflows/macos.yml?query=branch%3Afeature%2Fplugin-lifecycle)。

- [原生进程回归](https://github.com/JJDBT/SilverBell/actions/runs/52443163773) 中 Windows 和 Apple Silicon 均已通过。用合成窗口信号驱动实际进程，通信保持打开，末窗口关闭后检查退出。测试构建走独立配置，没有关闭真实会话。Mac 通用包解压后验证了两种架构、临时签名及 23 动作，尚未验证个人 Mac 已登录状态。
- 后续本地 Windows `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Test.ps1` 通过 178 项播放器检查和重定向目录升级回退。完整包构建提取并校验 1,009 个文件。两种动作包选择分别渲染，和显式指定同一输入时的 PNG 摘要一致。未在个人电脑安装或设置开机启动。

- [改动前的双架构回归](https://github.com/JJDBT/SilverBell/actions/runs/52443898173) 已在 Windows、Apple Silicon 和 Intel 构建机通过。没有替用户登录或关闭现用桌面。
- 2026-12-29 [第一轮打字修正](https://github.com/JJDBT/SilverBell/actions/runs/52445334985) 在 Windows 和两种 Mac 架构通过。此轮已被下方的 R2 取代。以 2.0.1 的 R1 为底，仅 work 换为 P5b 白发双手敲键盘。对照原试用包核对全部 136 帧和时长。其余 22 个动作的清单及 876 个图片文件逐项一致。Windows 运行 setup/Build.ps1 -Animations 后解出 1,020 个文件，原生播放器校验 23 项通过。对实际便携入口运行 --preview，看到双手，未指定外置目录。完整包合计 1,308 个定时帧、1,012 张图片。两端解包按同一摘要校验，详见 tools/runtime-pack.py 和分支原生检查。

- 2026-12-29 改用项目统一的 [R2 动作包](https://github.com/JJDBT/SilverBell/tree/3c7aac170ac409709d01581067bbf4c23b55a46d) 和对应的静态图集。点电脑时取 P5b 的 23 帧，避免短暂切回旧画风。其余 21 项不变。构建与解包均校验 994 张图片、1,313 个定时帧和两个键盘动作的时长。两端启动流程沿用本测试分支，不引入登录监听器。构建结果见[本分支原生检查](https://github.com/JJDBT/SilverBell/actions/workflows/macos.yml?query=branch%3Afeature%2Fplugin-lifecycle)。

# SilverBell 2.0.1 验收记录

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
