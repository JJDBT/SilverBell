# 许可与素材说明

## 代码、脚本与文档

`source/`、`setup/`、`plugins/` 下的程序源代码、构建与测试脚本（`Test.ps1`、`Verify.ps1`）及文档，按 [MIT 许可](LICENSE) 授权，原有代码版权归 JJDBT 所有。macOS 移植由 [@18103735510](https://github.com/18103735510) 在 [Issue #1](https://github.com/JJDBT/SilverBell/issues/1) 提交，保留贡献者署名。

## 角色原画与图像素材

- 角色「银铃」的原画与表情来自 B 站作者「-洛洛i-」发布的《gpt娘》图集：<https://www.bilibili.com/opus/1267049901094600705>。
- `source/`、`docs/`、`plugins/silverbell/assets/` 下的角色图像（含白底原图、历史合成/分层素材及其衍生图），以及可执行文件和打包好的 zip 中内嵌的角色图像，版权归原作者所有，**不在 MIT 许可覆盖范围内**。
- 维护者于 2026-12-28 确认，原作者允许本项目在保留署名的前提下，非商业公开分发原有角色图与 23 个衍生动作。动画使用 AI 辅助生成与逐帧处理，包含 8 组循环、15 个单次动作。此许可限于本项目，不包含商业授权。
- 本测试分支的打字动作采用 P5b 双手版，沿用原画 10、14、15 的造型与配色，由项目组使用 AI 辅助制作。`artwork/typing/` 仅存 136 张最终运行帧，同样保留原作者「-洛洛i-」署名，仅在本项目内非商业使用。
- 每张原画的来源与 SHA-256 见 [ARTWORK.md](ARTWORK.md) 与 [originals.csv](originals.csv)。这些哈希只用于追溯文件，不代表授权。

若要另行分发角色素材或用于商业用途，请先联系原作者取得许可。

## 第三方软件

Windows 版依赖 .NET Framework 4.x，macOS 版使用系统 AppKit 和 SQLite，均需另行安装 Codex 桌面版。本项目未包含它们的二进制文件，也与官方无关。
