<div align="center">
<img src="docs/thinking.png" width="180" alt="银铃在思考，底栏显示输出速度和上下文占用">

# 银铃 SilverBell · Codex 的 GPT娘桌宠

**在另一个窗口等 Codex 干活时，抬眼就能知道这一轮结束了没有。**

macOS 预览版 1.6.0 · Windows x64 1.5.4 · Codex 桌面版

`gpt娘桌宠` · `银龙桌宠` · `桌面宠物` · `Codex 插件`

[下载安装](#选择你的系统) · [使用细节](DETAILS.md) · [验收记录](PROGRESS.md) · [素材来源](ARTWORK.md) · [许可与素材](NOTICE.md)
</div>

## 选择你的系统

| 系统 | 下载与启动 | 使用说明 |
| --- | --- | --- |
| macOS 13+ · Apple Silicon | [下载 Mac 预览版 1.6.0](https://github.com/JJDBT/SilverBell/releases/download/v1.6.0/SilverBell-1.6.0-macOS-arm64.zip)，解压后将 SilverBell.app 拖入「应用程序」，手动打开 | [安装、校验与源码构建](macOS/README.md) |
| Windows x64 | [下载 Windows 1.5.4](https://github.com/JJDBT/SilverBell/releases/download/v1.5.4/SilverBell-1.5.4-trial.zip)，解压后打开 SilverBell-Setup.exe | [安装、更新与卸载](INSTALL.md) |

**Mac 版首次登场。** 感谢 [@18103735510](https://github.com/18103735510) 在 [Issue #1](https://github.com/JJDBT/SilverBell/issues/1) 贡献 Swift / AppKit 移植。两个平台都能跟随 Codex 窗口、查看任务状态、调整大小和收起到铃铛。Mac 使用静态姿势和窗边铃铛，暂不包含 Windows 的连续动画、自动启动监听器、好感度来信和模型定制台词。Mac 应用使用临时签名，未经 Apple 公证，Intel Mac 和 macOS 13 真机尚未验证。Windows 用户无需重装。

[查看 1.6.0 更新说明](RELEASE_NOTES-1.6.0.md)

### macOS 版界面预览

下面是 Mac 应用在深浅背景上的八种显示状态。截图来自 [Apple Silicon 构建的界面测试](https://github.com/JJDBT/SilverBell/actions/runs/51023441073)，用量数字为演示数据。

<img src="docs/macos-preview.png" width="720" alt="银铃 Mac 版的待机、思考、执行、完成和中止等状态，分别显示在浅色与深色背景上">

## Windows 版体验

银铃（SilverBell）是一只 GPT 娘风格的银龙桌宠，作为本地 Codex 插件跟在 Codex 窗口旁。她会在思考时歪头、执行工具时打字。你可以切去看视频或做别的事。任务结束后，底栏会保留「已完成」或「已中止」，直到你点击她、切换对话或开始下一轮。「已完成」表示这轮对话结束，结果仍要回到 Codex 核对。

### Windows 实机展示

以下为项目实机运行截图；手账等界面里的称呼与数值是演示数据。

|  |  |  |
| :---: | :---: | :---: |
| <img src="docs/egg.png" width="290" alt="gpt娘桌宠银铃的摸头彩蛋气泡"><br>摸头彩蛋气泡 | <img src="docs/greeting.png" width="290" alt="银铃午间定时问候气泡"><br>午间定时问候 | <img src="docs/done.png" width="170" alt="任务完成后底栏保留已完成"><br>完成后底栏保留「已完成」 |
| <img src="docs/states-clicks.png" width="400" alt="银铃八种互动表情：闭眼笑、发呆、戳脸、害羞、托腮、大笑、挥手、鼓嘴"><br>互动表情（8 个姿势） | <img src="docs/states-work.png" width="400" alt="银铃待机、敲电脑打字、思考、被摸头与拎起站立"><br>待机、敲电脑、思考与拎起 | <img src="docs/menu.png" width="170" alt="银铃右键菜单：用量与进度、陪伴手账、切为自由桌宠、偏好设置"><br>右键菜单 |
| <img src="docs/journal.png" width="260" alt="银铃陪伴手账：好感度、最近七天、银铃来信、明日便签"><br>陪伴手账 | <img src="docs/custom-eggs.png" width="320" alt="银铃定制彩蛋窗口"><br>定制彩蛋（确认后调用本机模型） | <img src="docs/recall-button.png" width="51" alt="输入框旁的召回铃铛"><br>输入框召回铃铛 |

## Windows 下载安装

1. 在 Windows 上打开并登录 Codex 桌面版。
2. 打开 [Windows 1.5.4 发布页](https://github.com/JJDBT/SilverBell/releases/tag/v1.5.4)，在 Assets 里下载 `SilverBell-1.5.4-trial.zip`，右键「全部解压」，保留整个文件夹。
3. 双击 `SilverBell-Setup.exe`，阅读启动和数据说明，点「确认安装并启用」。
4. 以后照常打开 Codex 即可看到银铃，无需终端命令。

GitHub 在 Code 按钮里自动生成的 Source code 压缩包只含源码，供开发者使用；安装桌宠请用上面的试用包。安装包未数字签名，Windows 可能提示「未知发布者」；可在解压目录运行 `Get-FileHash .\SilverBell-Setup.exe`，对照 Release 页或 [SHA256SUMS-1.5.4.txt](SHA256SUMS-1.5.4.txt) 给出的 SHA-256。详细步骤、校验方法、更新与故障排查见 [安装指南](INSTALL.md)。

## 试试这几个动作

| 想做什么 | 怎么操作 |
| --- | --- |
| 调整大小 | 右键银铃 → 偏好设置 → 桌宠大小，选 75%、90%、100%、115% 或 130%，保存后生效。 |
| 查看用量 | 单击底部数据条，查看上下文、额度和输出速度估算。 |
| 自由摆放 | 右键切为自由桌宠，也可以拖到 Codex 左右边缘重新吸附。 |
| 暂时收起来 | 右键选「收起到输入框」，再点输入框附近的紫色铃铛恢复。 |
| 找彩蛋 | 试试摸额头、碰角、点耳朵或左右脸。按住约半秒松开，或在同一处快速连点三次。 |
| 写给明天 | 右键进「陪伴手账」，查看好感度、最近七天和解锁的来信，给明天留句话。 |

## 她什么时候会说话？

- **定时问候**按电脑当地时间，在 09、12、21 点这三个小时内各找一次空闲机会。忙着执行任务时会等一等，错过该小时就不补发。可单独关闭。
- **主动搭话**可选关闭、约 38 分钟、18 分钟或 7 分钟。当天初次相见可能先打招呼。打开 Codex 并保持银铃可见，最近 90 秒有键鼠操作，且没有任务、设置窗口或优先提醒时才会闲聊。低额度时暂停。
- **互动彩蛋**有 12 类共 60 句本地台词，随机穿插在普通反应里。打开「陪伴手账 → 定制彩蛋」可另外生成 24 句。只有点击确认才会使用本机 Codex 默认模型和额度，记忆选项默认关闭。日常互动不逐次调用模型。

<details>
<summary>查看偏好设置截图</summary>

<img src="docs/settings.png" width="438" alt="大小和定时问候位于偏好设置最下方">
</details>

## 数据与权限

银铃由本地插件和 Windows 伴侣进程组成。安装向导经确认添加当前用户登录监听器。关闭最后一个 Codex 窗口后，桌宠退出，监听器继续等待。铃铛借助 Windows 辅助功能定位输入框，是独立浮层，不改动 Codex 客户端。

伴侣读取本机 Codex 选中会话、进度和用量记录。称呼、手账、互动偏好和台词保存在 `%LOCALAPPDATA%\DragonDock`。共享屏幕前建议关闭「气泡显示进度」。定制彩蛋会发送哪些信息见 [使用细节](DETAILS.md)。

速度使用已结算输出量与可配对的输出事件估算，包含推理和工具请求。缺少可靠计时会显示横线。多窗口时以最近选中的本地会话为准。独占全屏可能遮挡桌宠。

## Windows 本地构建与测试

在 Windows x64、.NET Framework 4.x 和 PowerShell 环境中，从项目根目录运行以下命令。完整桌面测试需要打开 Codex，会短暂显示测试窗口。

```powershell
.\source\build.cmd
if ($LASTEXITCODE) { throw "Build failed" }
Copy-Item .\source\DragonDock.exe .\plugins\silverbell\bin\DragonDock.exe -Force
.\setup\Build.ps1
.\Test.ps1
```

向导输出到项目上一级的 `SilverBell-Setup.exe`。只检查仓库结构可单独运行 `.\Verify.ps1 -Root .`。测试会在临时副本中执行。请勿把本机测试记录、手账或会话文件提交到仓库。

## 许可与素材

- 代码、脚本与文档采用 [MIT 许可](LICENSE)，版权人 JJDBT。
- 角色「银铃」的原画来自 B 站作者「-洛洛i-」的[《gpt娘》图集](https://www.bilibili.com/opus/1267049901094600705)。原画及 `source/`、`docs/`、插件素材中的角色图像版权归原作者，**不在 MIT 许可范围内**。本项目为非商业的同人桌宠，供个人学习交流使用，未声明获得原作者的商业授权或再分发授权；详见 [许可与素材说明](NOTICE.md) 与 [原图登记](ARTWORK.md)。
- 原作者或权利人如希望下架相关内容，请通过本仓库 Issues 联系维护者。

## 问题反馈

请在本仓库的 Issues 里说明系统版本、芯片架构、银铃和 Codex 版本、显示缩放、复现步骤与期望结果。附截图前请遮住对话、项目名、账号与私密便签；无需上传会话文件、访问令牌或日志目录。
