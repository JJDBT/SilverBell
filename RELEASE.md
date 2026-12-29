# SilverBell 2.0.90 测试分支构建

## 版本和素材

Windows 使用系统 .NET Framework 4.8、WinForms 和 Windows PowerShell 5.1。macOS 使用 Swift、AppKit 和系统 SQLite，预编译目标为 Apple Silicon、macOS 13 及以上。两端共用 Python 3 离线检查和 fixtures 下的样例。原画署名及非商业分发范围见 [NOTICE.md](NOTICE.md)。

从仓库根目录获取固定的 23 动作版本。只需要静态开发包时可以跳过这一段。运行素材单独存放，源码 ZIP 不含动画包。

```sh
git clone --depth 1 --single-branch --branch art/core-23-r1 https://github.com/JJDBT/SilverBell.git runtime
git -C runtime rev-parse HEAD
python3 tools/runtime-pack.py runtime/animations
```

Windows 上可将 python3 换成 python。核对提交 `fb70edc1747ab05095ccd1016dabe78760731e5d`。两个平台都只提取清单和引用的 PNG，并按相对路径与逐文件 SHA-256 复核整个包。构建时只替换 work 动作，使用 artwork/typing 下的 136 张 P5b 双手打字帧。用 python3 tools/runtime-pack.py --candidate 解包后的动画目录 可复核最终摘要。不要把工坊和个人素材放入构建输入。

## Windows

```powershell
python tools/check-release.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Test.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\setup\Build.ps1 -Animations .\runtime\animations -Output .\dist\windows
```

Test.ps1 在临时目录编译，使用合成会话、模拟 CLI 与内存登录项验证安装和回退。最后一条命令生成完整安装器和校验清单，输出目录不得已有同名安装器。省略 -Animations 得到静态开发包，不能与同版本发行包混装。

构建时从 source/Release.cs 读取数字版本，编译 DragonDock 和安装向导。仅嵌入白名单文件，解出后逐文件比对并用原生播放器验证。Verify.ps1 的 Root 是解出的插件市场目录。仓库不再直接维护二进制插件缓存。

## Apple Silicon Mac

```sh
python3 tools/check-release.py
SILVERBELL_UNIVERSAL=1 SILVERBELL_PACK="$PWD/runtime/animations" bash macOS/package.sh
```

从仓库根目录执行。通用包分别编译 arm64 和 x86_64，使用 lipo 合并后签名。省略 SILVERBELL_UNIVERSAL 时只编译本机架构。脚本运行合成会话测试、Swift 编译、临时签名和 AppKit 浮窗测试。在 macOS/build/candidate.* 中输出插件 ZIP 和校验值，解压再查架构、版本、签名、动画内容和断开连接的命令行入口。测试截图与个人配置不进入发行包。

## 发布检查

- 版本来源为 source/Release.cs、两个插件清单及 macOS/Info.plist。应用标识保持不变。新版本还需递增 CFBundleVersion。
- [原生检查](.github/workflows/macos.yml) 在 release 分支和拉取请求上运行，Windows 与 Mac 各产出一个包。截图是独立测试产物。
- v2.0.1 的 [发布工作流](.github/workflows/publish.yml) 仅在维护者推送该标签时运行。要求标签与 main 指向同一提交，且 release/v2.0.1 在该提交有成功构建。复用原始产物，不会二次编译。
- 草稿只附 Windows EXE、Mac ZIP 和 SHA256SUMS.txt。校验 GitHub 回报的三份附件摘要后才公开。若草稿验证失败，保留草稿排查原因，不重写已发布标签。
- 为下一版本更新版本号、标签限制和发行说明。旧包保留在原有 Releases。升级与回退见 [Windows](INSTALL.md) 和 [macOS](macOS/README.md)。
