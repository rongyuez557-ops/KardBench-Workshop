# 开发文档 · 从积木到 Windows 卡包

适用版本 **v1.0.0-beta.1** · [玩家图文教程](guide.md) · [拼图练习](puzzles.md) · [项目首页](../README.md)

本文给开发造卡工具、检查作品数据和排查编译问题的人使用。[浏览源码](../src) 或先阅读 [Windows 构建与测试](build.md)。下文以这个版本实际保存的「补给班」为例。字段属于当前版本的内部格式，跨版本使用前请重新核对。

## 1. 一张卡经过哪些步骤

```mermaid
flowchart TD
    A["左侧积木或背包"] --> B["Blockly 画布"]
    B --> C["提取事件、条件、动作"]
    B --> D["序列化画布与布局"]
    C --> E["作品/设计.json"]
    D --> E
    E --> F["Blocks.dll 编译 26 个卡槽"]
    F --> G["替换自定义纹理并登记资源"]
    G --> H["repak 打包并校验文件清单"]
    H --> I["本地导出目录"]
    I --> J{"本次是否确认开启装包"}
    J -->|是| K["检查路径和装包记录后写入测试客户端"]
    J -->|否| L["仅保留本地文件"]
```

用户点击「保存全部」时流程停在设计文件。点击「导出 PAK」时先保存，然后启动编译。后续编译或装入出错时，先看失败发生在哪一步，避免再次保存导致上一份设计被轮换。

## 2. 浏览器端从哪里读起

下表是运行目录中 `组件` 下的路径。前端源码在 `src/web`，规则定义在 `src/data`。`refs.json` 等运行资料从发行包读取。建议在副本里调试。

| 文件或函数 | 关注内容 |
| --- | --- |
| `web/index.html` | 主画布、卡槽、工具栏和自动装包开关 |
| `web/studio.js` 的 `register`、`palette` | 积木形状、字段、分类与搜索入口 |
| `web/studio.js` 的 `extract`、`readChain` | 从事件开始提取规则，检查接口和动作链 |
| `web/studio.js` 的 `load`、`importCard` | 恢复已有布局或根据规则重建积木 |
| `web/mix.js` | 官方牌、单块与整串复制、背包、整牌展开 |
| `web/visual.js` | 卡图构图、徽标、预览和导出 |
| `defaults.json`、`events.json`、`catalog.json`、`refs.json` | 默认卡槽、事件、积木目录和引用数据 |
| `tools`、`rt` | 编译与打包工具及随附运行环境 |

## 3. 对照画布读规则

![橙色部署接蓝色抽牌](images/pair.png)

实际保存文件的顶层包含 `cards` 和 `layout`。这个例子使用数组索引 15。以下摘录来自 `cards[15].rules`，不可单独替换整个设计文件。

```json
[{"event":"OnPlayedFromHand","team":"","test":null,"actions":[{"op":"draw","n":1,"target":"allySide"}],"otherwise":[]}]
```

- `event` 指定触发时机。这里是部署。`team` 为空表示这条事件没有额外的阵营选择。
- `test` 是事件级判断。为空时直接执行 `actions`。抽牌动作的 `target` 指我方，`n` 是数量。
- `otherwise` 是事件级的另一条分支。改动手写卡牌介绍不会改变这些字段。

![部署时的总部防御判断](images/branch.png)

加入绿色比较和两条分支后，第一条规则变为下面的对象。

```json
{
  "event": "OnPlayedFromHand",
  "team": "",
  "test": {"left": "hq", "op": "<=", "n": 10, "right": ""},
  "actions": [{"op": "heal", "n": 4, "target": "allySide"}],
  "otherwise": [{"op": "draw", "n": 1, "target": "allySide"}]
}
```

![遍历中的当前牌分别判断是否受伤](images/both.png)

第二条规则在我方回合结束时执行。对照图看，`self` 是查找相邻单位的中心，`item` 是每轮迭代正在处理的对象。

```json
{
  "event": "OnEndOfTurn",
  "team": "ally",
  "test": null,
  "actions": [{
    "op": "adj14", "n": 1, "target": "self",
    "children": [{
      "op": "if13", "n": 1,
      "test": {"kind": "is13_damaged", "left": "item"},
      "children": [{"op": "full", "n": 1, "target": "item"}],
      "alternate": [{"op": "unpin", "n": 1, "target": "item"}]
    }]
  }],
  "otherwise": []
}
```

注意两种「否则」的字段不同。事件级分支用 `otherwise`，嵌套的 `if13` 用 `alternate`。工具遍历动作树时，两种分支都要检查，否则会漏掉上图中的解除压制。

## 4. 读取作品与恢复布局

桌面端校验 26 个槽位的顺序，并把每个槽位的 `id`、`code`、`name` 与默认值比较。显示名使用 `title`。请保留原槽位标识。

在这个例子中，`layout["15"]` 保存 `rules` 快照和 `workspace`。加载时，工坊比较布局快照与当前卡牌规则的 JSON 序列化结果。两者相同才尝试载入保存的画布。快照不匹配或画布反序列化异常时，工坊会根据规则重建积木。排查位置丢失时先核对这两份数据。

下面的 Python 3 小工具只读取文件。保存成 `inspect_workshop.py` 放在 `积木工坊.exe` 旁边，运行 `py -X utf8 inspect_workshop.py`。仅用工坊造卡时无需安装 Python。

```python
import json
from pathlib import Path

root = Path(__file__).resolve().parent
data = json.loads((root / "作品" / "设计.json").read_text("utf-8-sig"))
cards, layouts = data["cards"], data["layout"]
print("卡槽数", len(cards))
for i, card in enumerate(cards):
    if isinstance(layouts, dict):
        saved = layouts.get(str(i))
    else:
        saved = layouts[i] if i < len(layouts) else None
    state = "无布局快照"
    if saved:
        state = "规则内容相同" if saved.get("rules") == card["rules"] else "规则内容不同"
    print(i, card["title"], len(card["rules"]), state)
```

此脚本按 Python 对象比较内容，忽略字典键序。浏览器按序列化字符串比较，键序不同也可能触发重建。卡图文件另外保存在「作品」目录，迁移时请连同纹理和装包记录一起备份。

## 5. 编译与验证边界

1. 桌面端在临时目录准备卡表、引用和输入资源，调用 `Blocks.dll` 生成卡牌资源。
2. 对有自定义纹理的卡槽，检查 `1022 × 1022 × 4` 字节的 BGRA 数据。`ArTool.dll` 逐槽更新资源登记表。
3. `repak` 按 V11 和 Zlib 打包。此版本检查清单是否恰好含 109 项，并逐项对照暂存文件集合。109 是当前模板的数量，其他版本应按其实际模板核对。
4. 成功后在「导出」产生带时间戳的 PAK。若随后装入失败，本地 PAK 仍会保留。工坊仅在用户确认后写入目标目录，更新或移除时会核对安装记录和文件摘要。

## 6. 修改积木后的回归清单

| 检查项目 | 预期结果 |
| --- | --- |
| 普通抽牌改为 2，再重开 | 数量仍为 2，只有一条部署事件 |
| 从官方牌存一块抽牌 | 未带出后面串接的自伤动作 |
| 总部防御分别为 9、10、11 | 预期依次加防御、加防御、抽牌 |
| 左邻受伤，右邻完好且受压制 | 预期分别修复和解除压制，施放单位不被误选 |
| 重开进阶练习 | 两条规则，11 块积木。对照两份分支数据与布局快照 |
| 关闭自动装包后导出 | 仅生成本地 PAK，不写游戏目录 |

建议先尝试复用已有动作、目标和数值。只调整分类时保留积木类型与字段名，兼顾旧画布、背包和官方配方。若要新增效果，需同时核对界面、序列化、反向还原与编译器支持，单独添加一个菜单项无法让编译器识别新动作。

本教程的两块版与十一块版均验证了本地导出，十一块版还验证了重新加载。表中的战斗结果是待实测的预期行为。反馈时请附版本、最小积木组合、脱敏后的规则片段和失败步骤。
