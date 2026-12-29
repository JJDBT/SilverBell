# 银铃完整帧播放器 · Windows 和 macOS

发行版使用 23 个动作。两端共用一份清单，8 项循环、15 项单次。medal 是可选动作。内置包的来源、署名、复核与构建分别见 [NOTICE.md](NOTICE.md) 和 [RELEASE.md](RELEASE.md)。

## 给素材制作者

1. 优先交付 **每张都是完整画布的透明 RGBA8 PNG** 和逐帧时长。相同动作固定画布、人物比例、落脚点和视线。推荐先试 512×512。允许非方形，按比例居中、底部对齐，不裁内容。旧图集只能用于现有静态兼容显示，不得作为新原画基准。
2. 透明 GIF 可在本机解码成完整帧。白底视频可先提取完整帧、做背景分割及边缘透明化、按需要重采样或调整时序；保持白发、浅色衣服和装饰不缺失，深浅背景实测通过后再投放。不要直接投入白底视频、无真实透明区域的 PNG 或全透明空帧。保留原件、授权来源、校验值与处理后的独立候选。
3. 优先准备 idle、thinking、work 三个动作，再补 drag、land、entry 和点击动作。先验收一个代表动作。特别检查低头时头发、角和整颗头的关系，敲键盘时衣服和电脑要稳定。
4. 原件、候选帧和预览仅在本机保存。先审核素材许可，再单独决定是否打包。本分支不自动收集或发布资源。

## 格式 v1

Windows 按顺序选择一个 v1 清单。进程环境变量 `SILVERBELL_ANIMATIONS` 可显式指定隔离包的本机绝对目录。未指定时，2.0.91 完整包用程序旁的 use-bundled-art 标记优先读取内置清单。无标记的开发版本优先查找 `%LOCALAPPDATA%\SilverBell\animations\v1\manifest.json`，不存在再查 Codex 的重定向目录，最后查找 DragonDock.exe 同级的 `animations/manifest.json`。路径指向含清单的目录，禁止写入插件缓存。清单使用 UTF-8，启动读取一次。更新素材前完全退出桌宠，保留旧目录备份，重启后生效。正式安装包不含个人动画。

以下文件名仅为示例。

```json
{
  "version": 1,
  "clips": {
    "work": {
      "loop": true,
      "fallback": "work",
      "frames": [
        {"file":"work/0000.png","ms":80},
        {"file":"work/0001.png","ms":120}
      ]
    },
    "tap_head": {
      "loop": false,
      "fallback": "happy",
      "frames": [
        {"file":"tap_head/0000.png","ms":100},
        {"file":"tap_head/0001.png","ms":140}
      ]
    }
  }
}
```

- 每个动作的 frames 按数组顺序播放。ms 是 1–60000 的整数，表示该帧占用的毫秒数。loop 是布尔值。动作切换从第一帧开始，同一点击动作再次触发也从头开始。按单调时钟采样，渲染延迟后按真实时间定位，不逐个补画。单次动作结束后显示 fallback，直到状态机切换。单次事件由界面计时。普通点击最多 1000 ms，连击、唤醒和入场 1200 ms，落地 667 ms，完成 2000 ms。原速截取，不拉伸。可在独立候选单次 clip 中指定整数 `startMs` 和 `playMs`，默认从 0 开始，起点必须在片段内，播放长度为正且不超过上述上限和剩余时长。循环不变。无适用片段时保持原有计时，例如点击约 3000 ms、入场 1580 ms、落地约 667 ms。新任务和交互可中断。窗口吸附、气泡、状态条和 UI 装饰单独处理。
- 仅允许包内相对路径，使用 /、英文字母、数字、下划线和短横线，扩展名 .png。拒绝外部链接和目录穿越。每个文件最多 8 MiB，边长最多 2048 像素，单动作 1–600 帧，清单最多 256 KiB。每段和播放器全局的常驻解码缓存上限均为 192 MiB（宽 × 高 × 4，重复引用按帧计）。包总量可以超出此值。后台按需校验。Windows 保持上次画面直到新动作首张验证合格的画面可用，直接复用同一预算里的帧。若后续帧损坏，在发现前可能显示已验证的画面，发现后整段回退。Windows 预留整段预算，再用至多 4 路解码，按最近使用时间驱逐，收起后异步释放。Mac 源码使用串行队列保留一个活动片段。预算不含解码器临时存储、托管堆和窗口等开销。推荐 512 方形一帧约 1 MiB。不要直接投入几百张 1024 原尺寸帧。
- 校验每帧的 PNG 结构、校验值、画布尺寸和实际透明度。任一帧损坏会让整个动作回退，不跳过坏帧拼接。空目录、未知版本或清单无法解析时全部使用内置静态姿势。合法动作可独立播放。GIF、APNG、视频不直接进入运行时。

## 动作与静态回退

| 清单动作名 | 默认静态姿势 |
| --- | --- |
| idle、thinking、entry、drag、land | idle 托腮 |
| work、tap_laptop | work 电脑 |
| low、stopped、tap_rapid | low 泪眼 |
| done | done 庆祝 |
| sleep、night | sleep 休息 |
| medal | medal 勋章 |
| happy、tap_head、tap_hold、tap_curl、tap_horn、tap_ear、tap_left_cheek、tap_right_cheek、tap_hand、tap_wake | happy 微笑 |

fallback 只能是表右侧的英文姿势名。固定使用 pet.png 和 extra.png 已定义的 2×2 完整 627 像素格，依次对应格号 0、1、2、3、4、5、7，不使用格 6。思考、拎起、探头等白底原件没有直接可用的透明版。不同动作可暂时共用姿势，交互、声音、文字和计时仍独立。旧去底、五官覆盖、手部旋转和整图摆动依赖已隔离在 legacy/windows，不参与构建。

## 自选 PNG 包

只用已审定、停止写入的完整目录。用审定记录的清单哈希，另核对 PNG 的验收清单，清单哈希本身不包含帧内容。请勿直接对生成中的目录执行。运行下列命令前在仓库根目录打开 PowerShell。示例通过交互输入路径和 64 位 SHA-256，取消可按 Ctrl+C。

```powershell
$pack = Read-Host 'Approved folder containing manifest.json'
$sha = Read-Host 'Approved manifest SHA256'
$to = Join-Path $env:LOCALAPPDATA 'SilverBell\animations\v1'
if ($sha -notmatch '^[0-9a-fA-F]{64}$') { throw 'Missing SHA256' }
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\Test-Animation.ps1 -Pack $pack -ExpectedManifestSha256 $sha -ImportTo $to
if ($LASTEXITCODE) { throw 'Animation import failed' }
```

省略 `-ImportTo` 只校验。导入仅复制清单及所引用 PNG，临时同级目录通过播放器全量验证后再改名。目标已存在时拒绝覆盖。失败的 `.staging-*` 目录不参与加载，排查后单独处理。更新或回退时，在完全退出后把现有 v1 文件夹改为唯一的备份名，再导入或恢复旧 v1。移开 v1 并取消开发环境变量后，正式版使用内置 23 个动作，静态开发包使用回退图。安装器不会导入或清理个人动画。

## GIF 开发导入和校验

在仓库根目录运行 Windows PowerShell 5.1。手工放入 PNG 清单可直接执行第二条。第一条依赖本机已有的 ffprobe 和 ffmpeg，不联网；未提供 -Loop 时为单次播放。输出目录必须不存在，父目录必须存在。多个动作先各自导出到不同的新目录，再把动作子目录和对应 clips 条目合入同一开发包，重新校验。失败不会覆盖已有包。

```powershell
powershell.exe -NoProfile -File .\tools\Import-Gif.ps1 -Gif D:\approved\work.gif -Action work -Fallback work -Loop -Destination .\source\animations
powershell.exe -NoProfile -File .\tools\Test-Animation.ps1 -Pack .\source\animations
.\source\build.cmd
```

导入器只处理可信且已获授权的透明 GIF，按源的帧顺序和解码时长合成完整 RGBA 画布。建议使用明确的非零帧延迟。它不会修复原素材的瑕疵。导入失败时新建的 .silver-stage-* 目录可供本地排查。

## 验收与回退

```powershell
powershell.exe -NoProfile -File .\tools\Test-Gif.ps1
powershell.exe -NoProfile -File .\Test.ps1
```

- 测试只用临时合成色块、模拟对话和已登记静态资源。Test.ps1 验证新编译文件的隔离插件副本，并复查解出的安装器载荷。检查模式使用隔离数据路径，不加载个人动图包。测试不等于正式包已更新。
- 真素材到位后，在独立测试实例对照完整原件，检查实际桌宠大小、100%/150%、浅深背景、首末帧和相邻帧，正常速度与慢放；验证长时间循环、动作中断、同一动作重触发、掉帧、缺帧、回退和多屏吸附。核对锚点、边缘、比例、闪烁、穿帮和状态栏无遮挡。未经视觉验收不标注为角色动画完成。
- 移开开发实例的 animations 目录并重启即可恢复静态回退。旧版在 Git 基线 76c2286 保留；需要完整旧运行链时从基线另建工作树，勿覆盖用户工作区。

## 给 macOS 维护者

Swift 端已实现同一清单、动作名、时长和回退表，在 Apple Silicon 运行器上验证。明确指定 SILVERBELL_ANIMATIONS 绝对路径时使用该目录，其他情况优先读取应用内 Resources/animations。没有内置清单时才查找独立的 `~/Library/Application Support/SilverBell/animations/v1/manifest.json`。不要修改已签名的应用。以 monotonic uptime 取样，事件序号重触发，状态机独立管理提醒和拖动。使用完整帧、等比缩放和相同底部锚点，AppKit 坐标方向单独换算。不要在 UI 测试中读用户默认设置。

对齐用例：30/70 ms 两帧循环在 0、29、30、99、100 ms 应为 A、A、B、B、A；单次 100 ms 起应回退。覆盖重新点击、失效清单、越界路径、缺透明通道、混合画布和坏帧。Mac 原生构建与 AppKit 测试见 macOS/package.sh，实机复核见 [测试清单](macOS/TESTING.md)。
