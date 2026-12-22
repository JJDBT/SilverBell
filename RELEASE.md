# SilverBell 发布说明

## 1.6.0 · macOS 预览

- Mac 版的版本号来自 macOS/Info.plist 和 Mac 插件清单。GitHub Actions 执行会话测试、构建、临时签名、AppKit 测试、架构与解压后签名校验。
- 从对应提交的 SilverBell-macOS 工作流产物取出内部应用 ZIP 和 SHA256SUMS-macOS.txt，核对后按 [发布说明](RELEASE_NOTES-1.6.0.md) 发布预览。勿上传包含测试截图的外层工作流压缩包。
- Windows 版继续固定在 v1.5.4。不要把 Windows 安装器改名为 Mac 版或改写已发布的校验值。

## Windows 1.5.4 历史发布流程

在仓库根目录打开 PowerShell。下文保留首次发布记录，示例命令仅适用于 Windows 发布。

> 状态（2026-12-21）：**已发布**到 <https://github.com/JJDBT/SilverBell>，首版提交 `05ffd78`，Release `v1.5.4` 已带 3 个附件。下面步骤保留作维护手册；以后发新版从第 5 节开始。
>
> 发布用的 `SilverBell-1.5.4-trial.zip`（27.5 MB）和 `SilverBell-Setup.exe`（27.8 MB）在**上一级** `..\` 里，不进 Git 仓库（`.gitignore` 已忽略 `*.zip`），只在第 3 步作为 Release 附件上传。仓库里 `plugins\silverbell\bin\DragonDock.exe`（26.7 MB）要随仓库提交，单文件低于 GitHub 的 100 MB 限制，不需要 Git LFS。

## 0. 发布前 3 项确认

1. **静态校验**（刚才已通过，可再跑一次）：

   ```powershell
   .\Verify.ps1 -Root .
   # 期望：PASS: silverbell package verification succeeded.
   ```

2. **许可与署名**：`LICENSE` 里的版权人当前写作 `JJDBT`（你的 Git 用户名），要改真名或常用网名就先改那一行。`NOTICE.md` 已写明角色原画版权归 B 站「-洛洛i-」、不在 MIT 范围内。项目验收记录把素材再分发授权列为待确认项——发布前建议到 B 站向原作者打个招呼确认图片可以公开再分发。

3. **隐藏 QQ 邮箱**（可选但推荐）：本机 Git 当前是 `JJDBT <2282447629@qq.com>`，提交后这个邮箱会公开显示在 GitHub 提交记录里。换成 GitHub 的 noreply 邮箱（在 GitHub → Settings → Emails 里能看到自己的地址）：

   ```powershell
   git config user.email "<你的GitHub数字ID>+<你的GitHub用户名>@users.noreply.github.com"
   ```

## 1. 做第一个提交

确认将纳入 **104 个文件、约 54.85 MB**（原 98 个 + 新增 6 个：`LICENSE`、`NOTICE.md`、`.gitattributes`、`SHA256SUMS-1.5.4.txt`、`RELEASE.md`、`RELEASE_NOTES-1.5.4.md`）：

```powershell
git add -A
git status --short
git commit -m "SilverBell 1.5.4: first public release"
```

`git status` 里不应出现 `*.zip`、`*.log`、`*.jsonl`、手账之类个人文件——`.gitignore` 已经挡住。

## 2. 在 GitHub 上创建空仓库并把 `main` 推上去

### 路线 A：网页建仓库（最直观）

1. 登录 <https://github.com>，右上角 **+** → **New repository**。
2. Repository name 填 `SilverBell`（或 `silverbell`，全站唯一即可）。
3. 选 **Public**。
4. **不要勾** Add a README file / Add .gitignore / Choose a license——仓库里都已经有了，勾了后面 push 会冲突。
5. 点 **Create repository**。
6. 在新仓库页面 "…or push an existing repository from the command line" 处复制地址，然后执行（把 `<你的用户名>` 换成你的 GitHub 用户名）：

   ```powershell
   git remote add origin https://github.com/<你的用户名>/SilverBell.git
   git push -u origin main
   ```

   第一次 push 会弹出浏览器让 Git Credential Manager 登录 GitHub，点授权就行。若改成了要求密码/Token 的方式：密码栏请填 Personal Access Token（GitHub → Settings → Developer settings → Personal access tokens → Tokens (classic) → Generate new token，勾 `repo`），账号密码那一套在这里行不通。

### 路线 B：`gh` 命令行一条龙（少切浏览器）

```powershell
gh auth login
# 依次选：GitHub.com → HTTPS → Login with a web browser → 浏览器里输入它给的一次性码并授权

gh repo create SilverBell --public --source=. --remote=origin --push
```

推完打开 `https://github.com/<你的用户名>/SilverBell`，应看到 README 渲染正常、约 100 个文件。若以后想改仓库名，网页 Settings 里改名即可，README 内都是相对链接，不受影响。

## 3. 建 Release 并上传安装包

先核对两个附件的 SHA-256 是否仍与仓库里的清单一致（重新打包过才需要更新清单）：

```powershell
Get-FileHash ..\SilverBell-1.5.4-trial.zip -Algorithm SHA256
# 应为 D12F440D4F4F58311D89263DA7F9CF5A3CCB0242C75ED4A4D53D34A68AE4B87E
Get-FileHash ..\SilverBell-Setup.exe -Algorithm SHA256
# 应为 5DA967866FE3255F5129905CD566F2C864511B7FE67F15E8C41D9F5561303F51
```

### 网页方式

1. 仓库页面右侧 **Releases** → **Draft a new release**。
2. **Choose a tag** 输入 `v1.5.4` → 点 **Create new tag on publish**；Target 选 `main`。
3. **Release title** 填：`银铃 SilverBell 1.5.4 试用候选版`。
4. **Describe this release** 里粘贴 [RELEASE_NOTES-1.5.4.md](RELEASE_NOTES-1.5.4.md) 的全部内容。
5. 把附件拖进 "Attach binaries by dropping them here"：
   - `..\SilverBell-1.5.4-trial.zip`（必须）
   - `..\SilverBell-Setup.exe`（可选，方便只下安装器的人）
   - `.\SHA256SUMS-1.5.4.txt`（校验清单）
6. 勾上 **Set as the latest release** → 点 **Publish release**。

### `gh` 方式（已 `gh auth login` 后，在仓库目录运行）

```powershell
gh release create v1.5.4 ..\SilverBell-1.5.4-trial.zip ..\SilverBell-Setup.exe .\SHA256SUMS-1.5.4.txt --title "银铃 SilverBell 1.5.4 试用候选版" --notes-file RELEASE_NOTES-1.5.4.md
```

## 4. 发布后自查

- [ ] 仓库首页：顶部 `docs/thinking.png`、两张气泡图和设置截图显示正常；右侧 License 显示 MIT。
- [ ] README 顶部的 "Releases" 链接跳到了刚发布的 v1.5.4 页面。
- [ ] Release 页能看到 3 个附件并可以下载。
- [ ] 另开一个目录做一次干净克隆，确认仓库自包含：

  ```powershell
  cd $env:TEMP
  git clone https://github.com/<你的用户名>/SilverBell.git SilverBell-check
  cd SilverBell-check
  .\Verify.ps1 -Root .
  ```

- [ ] 在一台没参与开发的 Windows 上按 `INSTALL.md` 安装试用包实测（项目验收记录里"全新系统实测"仍是未完成项，如实写进 Release 或 Issues 即可）。

## 5. 以后发新版（简版）

1. 改 `plugins\silverbell\.codex-plugin\plugin.json` 的 `version`，同步改 README / INSTALL / 试用说明里的版本号与文案。
2. 按根目录 README 的"本地构建与测试"重新编译、打包，重新计算两个附件的 SHA-256，更新 `SHA256SUMS-<版本>.txt` 与新的 `RELEASE_NOTES-<版本>.md`。
3. `git add -A; git commit -m "SilverBell x.y.z"; git push`。
4. 用网页或 `gh release create vX.Y.Z <附件...> --notes-file RELEASE_NOTES-X.Y.Z.md` 建新 Release；tag 每次用新版本号。

## 常见故障

| 现象 | 处理 |
| --- | --- |
| push 报 403 / Authentication failed | 密码栏改用浏览器授权或 Personal Access Token（勾 `repo`）；确认仓库在你的用户名下 |
| 报 `remote origin already exists` | `git remote set-url origin https://github.com/<你的用户名>/SilverBell.git` |
| 报 `failed to push some refs` / 提示远端有本地的提交没有 | 建仓库时不小心勾了 README/license；在网页删掉那个空仓库重建（不勾任何初始化项），或 `git pull --rebase origin main` 合并后推 |
| 报 `src refspec main does not match any` | 还没 commit：回第 1 步执行 `git add -A; git commit ...` |
| 某文件超过 100 MB | 目前最大 26.7 MB，不会触发。以后加入大素材改用 `git lfs track "*.mp4"` 或把它放到 Release 附件 |
| README 的 Releases 链接 404 | 确认第 3 步已发布 Release；相对路径 `../../releases/latest` 依赖仓库名与用户名，仓库改名不受影响 |
| 仓库里出现个人文件 | 立即 `git rm --cached <文件>` 并补 `.gitignore`；已经推送过的要重写历史（filter-repo）或删仓库重推 |
