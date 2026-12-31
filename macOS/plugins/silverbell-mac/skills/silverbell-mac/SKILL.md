---
name: silverbell-mac
description: 用户明确要求启动 Mac 版银铃 SilverBell 或询问其用法、连接状态时使用。
---

用户要求启动时，从本 SKILL.md 所在文件夹运行 `open "../../SilverBell.app"`。查询连接时使用 `"../../SilverBell.app/Contents/MacOS/SilverBell" --status`。应用未打包时请参阅开发仓库的 macOS/README.md。打开银铃可以同时唤起 Codex。已启用的本地插件也会在连接时尝试显示桌宠，空白首页不保证触发。可右键试播打字。多账号可按说明用 --bind-thread 选择或 --unbind-account 解绑，用户未要求时保留默认自动识别。

单击银铃底栏查看用量。拖动可自由停放，右键可选择跟随 Codex 窗口、调整大小、打开手账、收起或退出。收起后点窗边的铃铛即可恢复。不会自动登录启动。
