# 银铃 SilverBell · macOS 1.6.0 预览版

由 [@18103735510](https://github.com/18103735510) 在 [Issue #1](https://github.com/JJDBT/SilverBell/issues/1) 贡献，基于 Windows 1.5.4 的素材和台词，采用 Swift、AppKit 和系统 SQLite。

## 安装到 Apple Silicon Mac

1. 在苹果菜单的「关于本机」确认芯片是 Apple M 系列。部署目标为 macOS 13 及以上，Intel Mac 不适用这个预编译包。
2. 从 [v1.6.0 发布页](https://github.com/JJDBT/SilverBell/releases/tag/v1.6.0) 下载 **SilverBell-1.6.0-macOS-arm64.zip**。如需校验，在下载目录运行 `shasum -a 256 SilverBell-1.6.0-macOS-arm64.zip`，与同页的 SHA256SUMS-macOS.txt 对照。
3. 双击 ZIP 解压，将 **SilverBell.app** 拖入「应用程序」。打开 Codex 桌面版，进入本地对话，再双击银铃。右键银铃可打开菜单，点底栏查看进度。
4. 应用使用临时签名，未经 Apple 公证。若 macOS 阻止启动，请保持系统安全设置，选择下方源码构建方式。预编译包无需额外安装 Xcode 或 Python。

更新时先右键退出银铃，再替换应用。卸载时退出银铃，将 SilverBell.app 移到废纸篓。本机偏好与手账会保留。没有登录启动项需要移除。

## 日常使用

1. 打开 Mac 版 Codex 桌面应用，进入一条本地对话。当前通过应用标识 `com.openai.codex` 识别宿主。
2. 打开银铃。她会跟随可见的 Codex 窗口。边缘空间不足时停在窗口内侧。切到其他应用时，银铃仍会显示。找不到宿主窗口时，她会停在桌面。完全退出宿主应用后，已连接过的银铃也会退出。下次需要手动打开。
3. 底栏显示状态和上下文占比。点击底栏查看上下文用量、估算输出速度、5 小时和每周的剩余额度及重置时间。橙色圆点表示至少一项额度剩余不超过 15%。已完成仅表示本轮对话结束。
4. 拖动可改变位置，拖离窗口可以自由摆放。拖回 Codex 左右边缘可重新吸附。右键或按住 Control 点按，可以切换左右侧、自由模式、75% ～ 130% 五档大小、铃音、问候、手账以及退出。
5. 选「收起到窗边铃铛」后，点窗口下方边缘的铃铛展开。铃铛是独立浮窗，位置不依赖输入框的辅助功能信息。
6. 试试摸头、碰角、点脸、按住半秒或连点三下。内置台词来自上游 `source/Surprises.cs`。本地时间 9、12、21 点所在小时，Codex 在前台、最近有操作且任务空闲时可触发一次问候。手账显示最近七个有记录的日期、互动次数、完成轮数和一条便签。

## 本地数据和限制

- 默认在 `~/.codex` 下以只读方式查询 `.codex-global-state.sqlite` 的桌面路由、`state_*.sqlite` 中对应的日志路径，以及相应 `sessions` 日志。可以用 `CODEX_HOME` 指定目录。解析在本地进行，程序没有网络请求，不读取登录令牌，不保存或展示对话正文。
- 初次连接遇到多个账户的路由时，取候选中最近写入的本地会话，随后优先跟踪新出现的路由。多个账号或多个窗口并行、远程会话、客户端更改日志格式时，可能跟错会话或显示未连接。日志初次只读末尾 4 MiB，超大记录可能造成状态暂缺。
- 输出速度按最近 60 秒内最多五段请求的输出 token 数和耗时估算，包括推理和请求等待，尽量排除工具耗时。无有效样本、最近样本已超过 60 秒或任务中止时显示横线。与 Windows 版的流式计时口径不同。
- 偏好、手账和便签使用本机 UserDefaults，域为 `local.silverbell.companion`。未修改 Codex 客户端、未注册开机启动、未自动安装插件，无需屏幕录制或辅助功能授权。
- 沿用上游 `source/pet.png` 和 `source/extra.png` 的完整透明状态帧及插件图标。角色图像为历史素材，原始白底图留在 `source/Album`，未改动。思考和普通待机共用托腮姿势，执行时显示电脑姿势。拖动与吸附只移动窗口。没有重制眨眼、连续打字和拎起动作，也未移植模型定制台词、好感度来信和后台启动监听器。
- 本机产物为 Apple Silicon 原生应用，使用本地临时签名，未经 Apple 公证。仅供个人本地使用。代码许可与角色图像授权范围分别见 [LICENSE](../LICENSE) 和 [NOTICE.md](../NOTICE.md)。

## 构建和验证

在 `macOS` 目录运行以下命令。构建需要 macOS、Xcode 或命令行开发工具、Python 3。默认针对当前 Mac 的架构，最低部署版本设置为 macOS 13。贡献者在 Apple Silicon 上验证了原始移植。当前版本另有 GitHub Actions 构建与测试，尚未验证 Intel Mac 和 macOS 13 真机。下载并解压完整仓库源码，再进入其中的 macOS 目录。如缺少脚本执行权限，可分别使用 bash test.sh、bash build.sh、bash ui-test.sh。

```sh
./test.sh
./build.sh
./ui-test.sh
open plugins/silverbell-mac/SilverBell.app
# 可选诊断，未连接时返回非零状态
plugins/silverbell-mac/SilverBell.app/Contents/MacOS/SilverBell --status
```

`test.sh` 使用临时数据库和合成事件。界面测试会短暂打开测试浮窗，使用独立偏好域，在 `build/` 下输出深浅背景的 100% 和 150% 预览。重新构建前请先退出运行中的银铃。旧构建保留在 `build/bundle.*/previous.app`。

此目录另含 Mac 本地插件市场清单和 `plugins/silverbell-mac` 插件源目录，构建后应用位于该插件内。插件提供按需启动和状态查询说明。直接打开应用即可使用浮窗，原仓库根目录的 Windows 市场和插件保留不变。
