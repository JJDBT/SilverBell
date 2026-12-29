> **测试分支 2.0.91**　请先读[双端启动说明](LIFECYCLE.md)。本分支不添加开机启动项。右键可查版本和启动方式，选择「试播双手打字」可以直接检查动作。与 [正式版 2.0.2](https://github.com/JJDBT/SilverBell/releases/tag/v2.0.2) 共用 [P5b 双手打字](docs/typing-p5b.png)。下方下载和对照表仅适用于已发布的 2.0.1。

<div align="center">
<img src="docs/idle-201.png" alt="银铃的待机姿势" width="180">

# 银铃 SilverBell

**跟着 Codex 窗口走的银龙桌宠。** 她思考、敲键盘，也会在一轮任务结束时挥手。点开底栏可以查看上下文、额度和估算输出速度。

[下载 2.0.1](https://github.com/JJDBT/SilverBell/releases/tag/v2.0.1) · [使用细节](DETAILS.md) · [测试记录](PROGRESS.md) · [美术署名](NOTICE.md)
</div>

## 选你的系统

| 平台 | 安装包 | 第一次打开 |
| --- | --- | --- |
| Windows 10 / 11 x64 | [下载安装向导](https://github.com/JJDBT/SilverBell/releases/download/v2.0.1/SilverBell-2.0.1-windows-x64.exe) | 打开 Codex，再运行向导，确认安装并启用。以后随 Codex 窗口出现。[更新和卸载](INSTALL.md) |
| Apple Silicon · macOS 13 及以上 | [下载 Mac ZIP](https://github.com/JJDBT/SilverBell/releases/download/v2.0.1/SilverBell-2.0.1-macOS-universal.zip) | 解压，进入 `plugins/silverbell-mac`，将 **SilverBell.app** 拖到「应用程序」。打开 Codex 后手动启动银铃。[Mac 指南](macOS/README.md) |

两端都需要 Codex 桌面版。每个安装包都含 23 个动作，无需另装美术包。Windows 安装器未签名。Mac 应用使用本地临时签名，未经 Apple 公证，系统可能阻止打开。请核对 [SHA-256 清单](https://github.com/JJDBT/SilverBell/releases/download/v2.0.1/SHA256SUMS.txt)，保留系统防护。Mac 为通用二进制，使用目标为 Apple Silicon。未验证 Intel Mac 的 Codex 联动。

## 试试这几个动作

| 工作中 | 摸头 | 陪伴手账 |
| :---: | :---: | :---: |
| <img src="docs/work-201.png" width="166" alt="键盘动作和底栏"> | <img src="docs/tap-201.png" width="166" alt="摸头闭眼笑"> | <img src="docs/journal-201.png" width="214" alt="Windows 手账、信件与便签"> |

图为 Windows 2.0.1 程序预览与隔离测试画面，数字和便签是示例。Mac 界面和手账布局有所不同。

- **摸摸她**。点额头、角、耳朵、脸或手。按住约半秒再松开，或在同一处快速点三次。工作时还能碰电脑。
- **换个位置**。把她拖离窗口自由摆放，拖回左右边缘重新吸附。右键可在 75% 至 130% 之间选五档大小。
- **专心一会儿**。右键收起，点击铃铛恢复。Windows 的铃铛在输入框附近，Mac 在窗口边缘。收起时仍跟踪任务。
- **看看进度**。完成或中止后可在底栏看到提示。完成只表示一轮对话结束，结果请回到 Codex 核对。

## 两个平台能做什么

| 功能 | Windows | macOS |
| --- | --- | --- |
| 待机、思考、执行、完成、中止和低额度 | 支持 | 支持 |
| 本地用量、5 小时及每周额度、估速 | 配对输出片段估算 | 最近有效请求估算 |
| 点击、拖放、召回、问候、铃音 | 支持 | 支持 |
| 陪伴手账 | 好感度、来信、七日记录、明日便签 | 最近七个记录日、次数、便签 |
| 台词 | 内置，另有可选模型定制 | 内置 |
| 启动 | 向导经确认启用当前用户登录监听器 | 手动启动，无登录项 |

## 数据与边界

银铃是独立的非官方项目。通过本机 Codex 路由、SQLite 和会话日志显示状态。只在能确认单个窗口和唯一的本地对话时关联。多窗口、远端会话、记录缺失或格式变化时可能显示未知或横线。速度由结算事件估算，两个平台的时间口径不同。

偏好与手账保存在本机。日常互动不会请求模型。Windows 的定制彩蛋仅在你确认后调用本机 Codex，会消耗模型额度。进度原文可能包含隐私，请在分享屏幕时关闭相关选项。详见 [使用与数据说明](DETAILS.md)。

## 开发与致谢

- [从源码构建、验证和回退](RELEASE.md) · [动画格式](ANIMATION.md) · [Mac 实机测试清单](macOS/TESTING.md)
- [更新说明](RELEASE_NOTES-2.0.1.md) · [旧版本](https://github.com/JJDBT/SilverBell/releases)
- 感谢 [@18103735510](https://github.com/18103735510) 在 [Issue #1](https://github.com/JJDBT/SilverBell/issues/1) 贡献 Swift / AppKit 移植。
- 原画为 B 站作者 [「-洛洛i-」的《gpt娘》图集](https://www.bilibili.com/opus/1267049901094600705)。角色图和衍生动画限本项目非商业分发，保留原作者署名。代码使用 [MIT 许可](LICENSE)，美术单独见 [素材说明](NOTICE.md)。
