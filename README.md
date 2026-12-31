# 像用 Scratch 一样写卡

**项目仓库**　[rongyuez557-ops/KardBench-Workshop](https://github.com/rongyuez557-ops/KardBench-Workshop)

**KARDS 模组相关仓库**　[CCB-TEAM/kmod-docs](https://github.com/CCB-TEAM/kmod-docs) · [CCB-TEAM/KMod-Loader-Windows](https://github.com/CCB-TEAM/KMod-Loader-Windows)

**傻瓜式写卡，拖两块积木就能做出第一个效果。**

把「当 部署」拖到画布，再把「我方抽 1 张牌」扣到下面。想抽两张？直接把白框里的 **1** 改成 **2**。

![两块积木拼出部署抽一张](docs/images/pair.png)

[跟着操作截图做第一张牌](docs/guide.md#first) · [挑战三道积木拼图](docs/puzzles.md) · [开发文档](docs/developer.md)

## main 分支更新

点击画布上方的「造卡脚本」，可导入 KardScript、试编译、应用到积木画布，也可恢复应用前的画布。脚本库收录 421 条卡牌记录，其中 52 条标注「主要效果」，22 条「老兵单面」，10 条「差异待核」，337 条「暂无脚本」。试编译通过只表示生成了卡牌文件，实战效果仍需验证。

本次还修复了静态卡池的山地筛选，并按单位类型设置攻击与摧毁动画。旧模组需要重新导出。请按 [Windows 构建说明](docs/build.md) 获取这些更新，下方 beta.1 成品仍是旧版。

**[下载 Windows x64 内测版（含 KMod Studio）](https://github.com/rongyuez557-ops/KardBench-Workshop/releases/download/v1.0.0-beta.1/KardBench-Workshop-Windows-x64.zip)** · [发行页面](https://github.com/rongyuez557-ops/KardBench-Workshop/releases/tag/v1.0.0-beta.1)

玩家请下载上方 ZIP。GitHub 自动生成的 Source code 压缩包不含可运行程序。

## 开源开发

**[浏览工坊源码](src) · [Windows 构建与测试](docs/build.md) · [GPL-3.0-only](LICENSE)**

前端、桌面服务、积木编译器和卡牌注册工具已公开。开发者请从 `main` 分支获取代码，构建时另需内测版 ZIP 中的依赖和模板。第三方工具及游戏素材沿用各自的许可条件。

## [图文使用手册](docs/guide.md)

| 想做什么 | 打开对应章节 |
| --- | --- |
| 第一次造卡 | [启动工坊](docs/guide.md#start) · [从零拼出部署抽牌](docs/guide.md#first) |
| 借用一张牌的效果 | [拆解官方牌与背包复用](docs/guide.md#reuse) · [条件分支与遍历相邻单位](docs/guide.md#logic) |
| 分享成品或换电脑 | [卡面与 PNG](docs/guide.md#art) · [备份、迁移与恢复](docs/guide.md#save) |
| 在测试环境里使用 | [导出、装入和移除 PAK](docs/guide.md#pak) · [KMod Studio](docs/guide.md#kmod) |
| 遇到问题 | [常见问题与反馈](docs/guide.md#help) |

## 两块入门，十一块做组合效果

| 部署时判断总部防御 | 回合结束时逐一处理相邻单位 |
| --- | --- |
| ![总部防御不超过10就加4，否则抽牌](docs/images/branch.png) | ![受伤则完全修复，否则解除压制](docs/images/both.png) |
| 先选触发时机，再把比较条件塞进六边形。 | 把判断移进遍历里，每个邻居分别结算。 |

两组都用工坊现有积木拼成。想从熟悉的牌入手，可以先[从官方牌只借一个动作](docs/guide.md#reuse)。

## 开始使用

完整解压到可写目录，双击「积木工坊.exe」。首次打开建议从「官方牌积木」选一张熟悉的牌，把动作存进背包，再取到自己的画布上。

## 工坊功能

无需登录，无需安装游戏。程序仅监听本机回环地址，关闭所有工坊页面后约五分钟自动退出。

「官方牌积木」可搜索、拆解和复用效果。「修改卡图与预览」可换图和导出 PNG。

「保存全部」或 Ctrl+S 保存 26 个卡槽，作品目录内保留最近一次保存前的设计。

「导出 PAK」先保存，再编译 Windows 卡包。点「打开目录」查看输出，重复导出保留旧包。

备份时复制整个「作品」文件夹，含卡图和画布。背包和未保存草稿保存在当前浏览器，请勿当成正式备份。

默认载入示例。导出使用工坊固定卡槽和配套卡表，需匹配的测试环境才能在游戏内使用。不要同时挂载多个版本。

此版本不含游戏、账号和启动器，不会同步到服务器。

内测反馈 QQ 群 917829332

### 新手入门

点击顶部 QQ 群 917829332 重新查看提示。官方牌积木里搜索卡名，点选效果后「存一块」，回到自己的画布点「取出积木」。

### 外部工具 · KMod Studio

随包提供的 **KMod Studio 0.5.7 Debug（Windows x64）** 是独立的第三方蓝图编辑器。本项目提供[调用入口](https://github.com/rongyuez557-ops/KardBench-Workshop/blob/main/src/desktop/kmod_desktop.py)。随包说明未注明该版本的源码仓库。

[CCB-TEAM](https://github.com/CCB-TEAM) 维护的 KARDS 模组项目可供参考：

- [kmod-docs](https://github.com/CCB-TEAM/kmod-docs) — KMod 开源文档，可直接[在线阅读中文文档](https://ccb-team.github.io/kmod-docs/)。
- [KMod-Loader-Windows](https://github.com/CCB-TEAM/KMod-Loader-Windows) — Windows 版 KARDS 模组加载器，支持 Lua 和 C++ 模组。

在画布工具栏点击「外部工具 ↗」打开 KMod Studio 或示例。外部工具的工程、输出和工坊卡槽互相独立。

### 自动装包

默认关闭。点击「自动装包 · 关」，从识别结果选择兼容的测试客户端，或粘贴游戏目录检查。核对完整路径后点「确认开启」。

退出游戏，点击「导出并装入」。工坊保留本地导出，并在目标 kards\Content\Paks 下更新 KardBench_Workshop26_1998_P.pak。不会启动或关闭游戏。

刷新页面恢复仅导出，已装文件仍在。要移除时选择原目录，点「移除已装工坊包」。请保留作品里的装包记录，工坊不会覆盖其他来源的同名文件。

目录识别只检查文件结构，无法确认卡表是否与目标客户端及服务器兼容。请勿装入正式游戏或不允许额外 PAK 的客户端。

## 下载校验

SHA-256 `6e96fa730f3e799307d156dc927b12c44404d6bd28331f02fc6a6200a3012418`
