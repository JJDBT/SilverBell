# 银铃 · SilverBell 1.5.4 试用候选版

Windows x64 · Codex 桌面版

银铃是一只跟在 Codex 窗口旁的银龙桌宠：思考时歪头、执行工具时打字，完成或中止后底栏保留提示；支持五档大小、输入框召回、陪伴手账与 60 句本地彩蛋。

<img src="https://raw.githubusercontent.com/JJDBT/SilverBell/main/docs/states-clicks.png" width="720" alt="银铃八种互动表情：摸头、戳脸、比心、鼓掌等">

<img src="https://raw.githubusercontent.com/JJDBT/SilverBell/main/docs/journal.png" width="330" alt="银铃陪伴手账：好感度、最近七天、银铃来信与明日便签">

## 下载

- `SilverBell-1.5.4-trial.zip`：解压后双击 `SilverBell-Setup.exe`，按向导点「确认安装并启用」。安装、更新与卸载见仓库内 `INSTALL.md`。
- 安装包未数字签名，Windows 可能提示「未知发布者」。请先核对 SHA-256（完整清单见 `SHA256SUMS-1.5.4.txt`）：
  - `SilverBell-1.5.4-trial.zip` → `d12f440d4f4f58311d89263da7f9cf5a3ccb0242c75ed4a4d53d34a68ae4b87e`
  - `SilverBell-Setup.exe` → `5da967866fe3255f5129905cd566f2c864511b7fe67f15e8c41d9f5561303f51`
- 需要 Windows x64 与已登录的 Codex 桌面版，无需另装命令行。
- GitHub 自动生成的 "Source code" 压缩包只供开发者使用；安装请用上面的试用包。

## 本版要点

- 桌宠五档等比大小（75%–130%），点击位置与偏好可恢复，原图未改。
- 49 项问候时间判断测试通过：午间气泡、忙时不触发、重载不重复；60 条内置彩蛋台词均可被抽取。
- 思考状态固定角色绘制坐标，150% 缩放下相邻帧透明度跳变显著降低；结算记录不再触发打字。
- 陪伴手账移除整窗重绘，静置时不再周期性重绘；来信解锁、草稿和光标保留。
- 安装向导可完成首次安装、更新、修复与关闭自启；收起后输入框旁的召回铃铛由独立伴侣窗口显示。

## 已知限制

- 安装包未签名；真实关闭/重启、多显示器异步换屏和不同机器上的长期运行尚未完整实测。
- 独占全屏（含部分视频播放器）可能遮挡桌宠。
- 速度是按已结算输出量做的分段估算，没有逐 Token 实时计时；没有有效样本时显示横线。
- 角色原画来自 B 站作者「-洛洛i-」的《gpt娘》图集，版权归原作者。本项目为非商业同人桌宠，供个人学习交流使用，未声明获得原作者的商业授权或再分发授权；详见 `NOTICE.md`。

## 验收记录

完整条目见仓库内 `PROGRESS.md`；原图来源与校验值见 `ARTWORK.md`。
