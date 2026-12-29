# 银铃 SilverBell · macOS 2.0.91 · 启动测试版

由 [@18103735510](https://github.com/18103735510) 在 [Issue #1](https://github.com/JJDBT/SilverBell/issues/1) 贡献，基于 Windows 1.5.4 的素材和台词，采用 Swift、AppKit 和系统 SQLite。

## 安装到 Apple Silicon Mac

1. 在「关于本机」确认芯片为 Apple M 系列。部署目标为 macOS 13 及以上。应用同时包含 arm64 和 x86_64。未验证 Intel Mac 的 Codex 联动。
2. 使用测试分支原生检查中生成的 SilverBell-2.0.91-macOS-universal.zip 和同一构建的 SHA256SUMS-macOS.txt。用 `shasum -a 256 SilverBell-2.0.91-macOS-universal.zip` 核对。
3. 解压后进入 **plugins → silverbell-mac**，把 **SilverBell.app** 拖到「应用程序」。打开银铃即可一起启动 Codex，无需先发送消息。应用内含 23 个动作。要从 Codex 自动唤起，保留完整解压目录，在本地插件市场添加该目录，启用 silverbell-mac。
4. 应用使用临时签名，未经 Apple 公证。系统可能阻止启动。请保留系统防护，必要时从源码构建。请勿直接修改签名应用内的资源。

更新前先退出银铃，留存旧应用，再复制新版本。回退时退出并换回旧应用。卸载只需退出并移走应用。没有登录项，手账和偏好保留在本机。测试反馈可参考同包的 TESTING.md。

## 日常使用

1. 打开 Mac 版 Codex 桌面应用，进入一条本地对话。当前通过应用标识 `com.openai.codex` 识别宿主。
2. 打开银铃。她会跟随可见的 Codex 窗口。边缘空间不足时停在窗口内侧。切到其他应用时，银铃仍会显示。关闭最后一个 Codex 主窗口几秒后会自动退出。单独打开 Codex 时，只有本地插件工具完成初始化才会尝试唤起。停在空白首页时不保证触发。
3. 底栏显示状态和上下文占比。点击底栏查看上下文用量、估算输出速度、5 小时和每周的剩余额度及重置时间。橙色圆点表示至少一项额度剩余不超过 15%。已完成仅表示本轮对话结束。
4. 拖动可改变位置，拖离窗口可以自由摆放。拖回 Codex 左右边缘可重新吸附。右键或按住 Control 点按，可以切换左右侧、自由模式、75% ～ 130% 五档大小、铃音、问候、手账以及退出。
5. 选「收起到窗边铃铛」后，点窗口下方边缘的铃铛展开。铃铛是独立浮窗，位置不依赖输入框的辅助功能信息。
6. 试试摸头、碰角、点脸、按住半秒或连点三下。内置台词来自上游 `source/Surprises.cs`。本地时间 9、12、21 点所在小时，Codex 在前台、最近有操作且任务空闲时可触发一次问候。手账显示最近七个有记录的日期、互动次数、完成轮数和一条便签。

## 本地数据和限制

- 默认在 `~/.codex` 下以只读方式查询 `.codex-global-state.sqlite` 的桌面路由、`state_*.sqlite` 中对应的日志路径，以及相应 `sessions` 日志。可以用 `CODEX_HOME` 指定目录。解析在本地进行，程序没有网络请求，不读取登录令牌，不保存或展示对话正文。
- 银铃仅连接单个可确认的窗口和唯一去重后的本地会话。多窗口、账号路由冲突或无法确认时显示未知。日志初次只读末尾 4 MiB，超大记录可能造成状态暂缺。
- 输出速度按最近 60 秒内最多五段请求的输出 token 数和耗时估算，包括推理和请求等待，尽量排除工具耗时。无有效样本、最近样本已超过 60 秒或任务中止时显示横线。与 Windows 版的流式计时口径不同。
- 偏好、手账和便签使用本机 UserDefaults，域为 `local.silverbell.companion`。未修改 Codex 客户端、未注册开机启动、未自动安装插件，无需屏幕录制或辅助功能授权。
- 按需解码完整透明 PNG，支持动作中断与静态回退。完整测试包优先使用应用内动画。无内置清单时才读取 ~/Library/Application Support/SilverBell/animations/v1。Mac 版没有模型定制台词、好感度来信和后台登录监听器。
- 代码与美术的许可范围分别见 LICENSE 与 NOTICE.md。感谢原画作者「-洛洛i-」。

## 构建和验证

从完整源码构建需要 macOS、Xcode 或其命令行开发工具、Python 3。进入 macOS 目录，运行以下指令。默认只带静态回退。要带 23 个动作，请先按仓库 RELEASE.md 获取运行素材，并将 SILVERBELL_PACK 指向 animations 的绝对路径。

```sh
./test.sh
./build.sh
./ui-test.sh
bash package.sh
open plugins/silverbell-mac/SilverBell.app
# 可选诊断，未连接时返回非零状态
plugins/silverbell-mac/SilverBell.app/Contents/MacOS/SilverBell --status
```

`test.sh` 使用临时数据库和合成事件。界面测试会短暂打开测试浮窗，使用独立偏好域，在 `build/` 下输出深浅背景的 100% 和 150% 预览。重新构建前请先退出运行中的银铃。旧构建保留在 `build/bundle.*/previous.app`。

此目录另含 Mac 本地插件市场清单和 `plugins/silverbell-mac` 插件源目录，构建后应用位于该插件内。插件提供按需启动和状态查询说明。直接打开应用即可使用浮窗，原仓库根目录的 Windows 市场和插件保留不变。
