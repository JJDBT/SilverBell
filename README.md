<div align="center">

# 银铃 SilverBell

**一只住在 Codex 窗口边的银龙。**

<p>
  <img src="docs/thinking-201.gif" width="25%" alt="银铃托着脸思考，头顶冒出问号">
  <img src="docs/typing-p5b.gif" width="25%" alt="执行任务时，银铃双手交替敲笔记本键盘">
  <img src="docs/tap-horn-201.gif" width="25%" alt="碰龙角冒出爱心，戳脸颊笑眯了眼">
</p>

她用两只手敲键盘。等回复时，试试碰一下她的龙角。

**[下载 Windows 版](https://github.com/JJDBT/SilverBell/releases/download/v2.1.0/SilverBell-2.1.0-windows-x64.exe) · [下载 Mac 版](https://github.com/JJDBT/SilverBell/releases/download/v2.1.0/SilverBell-2.1.0-macOS-universal.zip) · [2.1.0 正式版](https://github.com/JJDBT/SilverBell/releases/tag/v2.1.0)**

[安装指南](#安装银铃) · [更新说明](RELEASE_NOTES-2.1.0.md) · [用法](DETAILS.md) · [测试](PROGRESS.md) · [原画 -洛洛i-](NOTICE.md)

</div>

## 写代码时，她能帮上什么忙？

- **等一轮回复**。Codex 思考时，她头顶冒出问号。执行时，她敲键盘。一轮结束，她会挥手提醒你回去核对结果。开启提醒后，底栏会保留完成或中止提示。
- **查剩余额度**。点一下底栏，查看上下文用量、5 小时和每周的剩余额度、重置时间与估算输出速度。缺少可靠数据的项目会显示横线。
- **给明天留句话**。在 Windows 的「陪伴手账」里写下“先跑昨天失败的测试”。从第二天起，第一次回到空闲的 Codex 窗口时，银铃会提醒你一次。

## 2.1.0 新功能

- **Windows** 安装后照常打开 Codex。银铃等输入框就绪后从状态条后面探出。关闭最后一个窗口，画面先隐藏，再确认退出。无需开机常驻的银铃监听器。从 2.0.2 升级时，向导会移除同一配置下由旧版银铃创建的登录项。
- **Mac** 打开 SilverBell.app 就能一起打开 Codex。已启用的插件也会在本地工具连接时尝试唤起银铃。多账号用户可用一条本地对话[绑定账号](macOS/README.md#多账号时可选绑定)，之后在同一账号内切换对话，银铃会自动跟随。
- 右键银铃，查看版本、启动方式，或选「试播双手打字」。看一轮动画不用发消息或消耗额度。

## 安装银铃

第一次使用，请先安装并登录 Codex 桌面版。已有旧版银铃？请先保存便签并退出银铃，再按下表更新。[查看全部版本](https://github.com/JJDBT/SilverBell/releases)

| 平台 | 安装包 | 第一次打开 |
| --- | --- | --- |
| Windows 10 / 11 x64 | [Windows x64 · EXE](https://github.com/JJDBT/SilverBell/releases/download/v2.1.0/SilverBell-2.1.0-windows-x64.exe) | 运行向导，点「确认安装」。如果 Codex 已经打开，点「一起打开」。[更新和卸载](INSTALL.md) |
| Apple Silicon · macOS 13 及以上 | [Mac 通用包 · ZIP](https://github.com/JJDBT/SilverBell/releases/download/v2.1.0/SilverBell-2.1.0-macOS-universal.zip) | 解压，进入 `plugins/silverbell-mac`，将 **SilverBell.app** 拖到「应用程序」。打开银铃即可同时启动 Codex。[Mac 指南](macOS/README.md) |

两端安装包都包含 **23 个动作**，无需另装美术包。上方动图展示的双手打字、碰角和点脸与 2.1.0 中的动作一致。

Windows 安装器未签名。Mac 应用使用本地临时签名，未经 Apple 公证，系统可能阻止打开。请核对 [SHA-256 清单](https://github.com/JJDBT/SilverBell/releases/download/v2.1.0/SHA256SUMS.txt)，保留系统防护。Mac 为通用二进制，使用目标为 Apple Silicon。未验证 Intel Mac 的 Codex 联动。

## 试试这几个动作

| 工作中 | 摸头 | 陪伴手账 |
| :---: | :---: | :---: |
| <img src="docs/typing-p5b.png" width="166" alt="键盘动作和底栏"> | <img src="docs/tap-201.png" width="166" alt="摸头闭眼笑"> | <img src="docs/journal-201.png" width="214" alt="Windows 手账、信件与便签"> |

打字图来自 Windows 2.0.2 安装包，摸头和手账沿用 2.0.1 的测试画面。数字和便签是示例。Mac 界面和手账布局有所不同。

- **摸摸她**。点额头、角、耳朵、脸或手。按住约半秒再松开，或在同一处快速点三次。工作时点一下电脑，她会用双手再敲几下。
- **换个位置**。把她拖离窗口自由摆放，拖回左右边缘重新吸附。右键可在 75% 至 130% 之间选五档大小。
- **专心一会儿**。右键收起，点击铃铛恢复。Windows 的铃铛在输入框附近，Mac 在窗口边缘。收起时仍跟踪任务。

## 两个平台能做什么

| 功能 | Windows | macOS |
| --- | --- | --- |
| 待机、思考、执行、完成、中止和低额度 | 支持 | 支持 |
| 本地用量、5 小时及每周额度、估速 | 配对输出片段估算 | 最近有效请求估算 |
| 点击、拖放、召回、问候、铃音 | 支持 | 支持 |
| 陪伴手账 | 好感度、来信、七日记录、明日便签 | 最近七个记录日、次数、便签 |
| 台词 | 内置，另有可选模型定制 | 内置 |
| 启动 | Windows 应用启动事件、插件连接、联合启动 | 插件连接、联合启动，无登录项 |

## 数据与边界

银铃是独立的非官方项目。通过本机 Codex 路由、SQLite 和会话日志显示状态。只在能确认单个窗口和唯一的本地对话时关联。多窗口、远端会话、记录缺失或格式变化时可能显示未知或横线。速度按已结算的输出片段估算，两个平台的计时方式不同。生成过程中可能暂时没有读数。

偏好与手账保存在本机。日常互动不会请求模型。Windows 的「定制彩蛋」仅在你确认生成时调用本机 Codex，会消耗模型额度。使用 Codex 记忆的选项默认关闭。进度原文可能包含隐私，请在分享屏幕时关闭相关选项。详见 [使用与数据说明](DETAILS.md)。

## 开发与致谢

- [从源码构建、验证和回退](RELEASE.md) · [动画格式](ANIMATION.md) · [Mac 实机测试清单](macOS/TESTING.md)
- [启动与退出](LIFECYCLE.md) · [旧版本](https://github.com/JJDBT/SilverBell/releases)
- 感谢 [@18103735510](https://github.com/18103735510) 在 [Issue #1](https://github.com/JJDBT/SilverBell/issues/1) 贡献 Swift / AppKit 移植，并在 [PR #3](https://github.com/JJDBT/SilverBell/pull/3) 增加 Mac 可选账号绑定。
- 原画为 B 站作者 [「-洛洛i-」的《gpt娘》图集](https://www.bilibili.com/opus/1267049901094600705)。角色图和衍生动画限本项目非商业分发，保留原作者署名。代码使用 [MIT 许可](LICENSE)，美术单独见 [素材说明](NOTICE.md)。
