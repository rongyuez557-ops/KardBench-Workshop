# 从源码构建 Windows 工坊

[返回首页](../README.md) · [积木和编译器开发文档](developer.md) · [GPL-3.0-only](../LICENSE)

这里提供桌面服务、积木编辑器、卡面工作台、规则定义、积木编译器和资源登记工具的源码。只想造卡可以直接[下载 Windows 成品](https://github.com/rongyuez557-ops/KardBench-Workshop/releases/download/v1.0.0-beta.1/KardBench-Workshop-Windows-x64.zip)。

## 构建准备

在 Windows x64 上安装 Git、Python 3 和 .NET 8 SDK。验证环境为 Python 3.14、PyInstaller 6.22.3、.NET SDK 8.0.404。请用 `dotnet --list-sdks` 确认存在 8.0 SDK。只有运行时无法编译。

构建需要原版 `v1.0.0-beta.1` 发行 ZIP 里的依赖、模板和配套数据。以下命令只下载到本地，不会向游戏目录写文件。若已有原版 ZIP，可以跳过下载并在构建命令中传入文件路径。

```powershell
git clone https://github.com/rongyuez557-ops/KardBench-Workshop.git
Set-Location KardBench-Workshop
py -3.14 -m venv .venv
.\.venv\Scripts\python.exe -m pip install PyInstaller==6.22.3
New-Item -ItemType Directory -Force build | Out-Null
Invoke-WebRequest -Uri 'https://github.com/rongyuez557-ops/KardBench-Workshop/releases/download/v1.0.0-beta.1/KardBench-Workshop-Windows-x64.zip' -OutFile build\runtime.zip
.\.venv\Scripts\python.exe -X utf8 build.py build\runtime.zip
.\.venv\Scripts\python.exe -X utf8 smoke.py 'build\local\积木工坊'
```

测试通过会打印 `OK 26 cards, 109 files`。打开 `build\local\积木工坊\积木工坊.exe` 即可运行。再次构建时指定新目录，例如 `build.py build\runtime.zip --out build\second`。脚本会拒绝覆盖已有输出目录，以免损坏作品。

## 代码入口

| 位置 | 作用 |
| --- | --- |
| [src/web](../src/web) | 页面、积木箱、规则提取、官方牌复用和卡面编辑 |
| [src/data](../src/data) | 事件、动作目录和 26 个默认卡槽 |
| [src/desktop](../src/desktop) | Windows 本地服务、手动开启装包、外部工具入口 |
| [src/Blocks](../src/Blocks) | .NET 8 积木编译器、事件与条件、蓝图处理和布局校验 |
| [src/ArTool](../src/ArTool) | 更新卡牌资源登记表 |
| [build.py](../build.py) | 校验依赖包、编译两个 .NET 工程、同步前端与规则、生成桌面程序 |
| [smoke.py](../smoke.py) | 用临时副本启动桌面程序，检查 26 个卡槽和 109 个 PAK 文件条目 |

## 源码与依赖的边界

构建脚本校验下载包的 SHA-256，跳过原有桌面程序、Python 运行目录、Blocks 和 ArTool 的程序集，用源码重新生成这些文件。构建时从 `src/web` 覆盖工坊界面，从 `src/data` 更新规则定义及初始状态。运行依赖中另有 Blockly、.NET 运行时、UAssetAPI、Newtonsoft.Json、ZstdSharp、repak 和可选的 KMod Studio，以及编译模板、卡面素材和官方牌索引。没有发行 ZIP 时不能按上述流程构建完整应用。

本仓库的自研代码使用 **GPL-3.0-only**。第三方软件、字体、游戏资源及数据的权利归各自权利人，仓库许可证不授予这些内容的额外使用权。公开的代码不包含游戏客户端、服务器、账号、个人作品或第三方工具的源代码。

## 与原内测版的差别

原发行版的标签保留当时内容。获取当前源码请使用 `main` 分支。当前源码关闭 Windows 端口复用，普通启动从 19825 向上找可用端口，`--check` 验证进程从 19844 向下找。这样可减少多个工坊副本互相干扰。已发布的原始 ZIP 保持不变。

`smoke.py` 仅处理临时目录中的默认卡槽，不触发客户端安装。它验证启动、读取、编译和 PAK 文件计数。修改前端后，还需要手工对照[三道拼图](puzzles.md)，检查保存重开后目标、条件和分支是否仍然一致。游戏内效果需要另行测试。
