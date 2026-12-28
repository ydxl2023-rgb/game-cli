# 01 明确制作需求

把一句话需求整理成可供第 02 步选参考的角色方案。Agent 负责设计，`init` 只校验和保存 JSON。已有项目先读原配置，复用已有结论，无需再次初始化。

## 从需求到方案

1. 用 `request` 原样保留用户输入。提取制作类型、角色身份、不可改变的特征、指定动作与交付范围。核实项目约定和用户提供的资源，只有缺失信息会改变制作方向且无法合理推断时才询问。
2. 对开放的创作空间提出一套具体设计。先选主题，再让发型、服装、配色、装备和动作表现互相呼应。让角色在游戏尺寸下有可辨识的轮廓。原创角色先在 description 中明确主轮廓、头脸构造和装备形制等身份特征，不能只定主题色和纹样。结合本次需求创作，避免照搬示例。交接时向用户区分明确要求和自主设计。
3. 将用户指定的动作和限制写入 `animations.scope`。有明确动作时，另用可选字符串数组 `animations.required` 按优先级记录动作名，例如跳跃、闪避、施法可写 `["jump","evade","skill"]`。候选动作放入 `suggested`。全套或动作名待核实时留到第 02 步对照主参考确认。静态任务可写“仅原画”，候选动作留空。视角、比例和站姿没有指定时留到第 02 步，暂不决定骨骼和关节接口。
4. 按下方结构一次写入配置。第 01 步只交付 `project.json`，不查库、不生图、不另写报告。

## 示例与调用

用户只说“做一个全新的女法师”时，以下星辰主题、动作与交付物均为 Agent 建议。若已有风格约定，直接写明约定。没有依据时写明待核实的内容。

在项目根目录用 PowerShell 7 执行。输入通过 UTF-8 管道传递，无需中间文件。

```powershell
@'
{
  "id": "astral-mage",
  "request": "做一个全新的女法师",
  "type": "original",
  "character": {
    "name": "星辰女法师",
    "gender": "女性",
    "class": "法师",
    "theme": "星辰魔法",
    "personality": "沉静、神秘",
    "appearance": "深紫长发，弯月形发饰",
    "outfit": "蓝紫渐变法袍，金色星轨沿裙摆展开",
    "weapon": "环形杖头中央悬浮一颗星核",
    "colors": ["深蓝", "紫罗兰", "金色"]
  },
  "style": "沿用项目游戏角色风格，02 核实",
  "animations": {
    "scope": "建议基础战斗动作，02 核实",
    "suggested": ["idle", "move", "attack", "cast", "hit", "death"]
  },
  "features": ["施法时星核旋转", "长发和裙摆跟随身体摆动"],
  "sources": [],
  "deliverables": ["spine", "animations", "preview"]
}
'@ | node .codex/skills/spine-anim-kit/scripts/cli.cjs init
```

已有配置文件时可改用 `init --input 需求.json`。技能独立放置时按实际位置调整脚本路径。输出相对于命令执行目录，示例写入 `output/spine-anim-kit/astral-mage/project.json`，成功时打印绝对路径。若文件已存在，先读取并核对原项目，避免覆盖或重复建项。

## 字段约定

- 示例的顶层字段均需提供。`id` 使用小写英文、数字和单连字符，也可由 `--project` 提供，两处都有时必须一致。
- `character` 至少提供 `name`。其余设计字段按角色填写，无武器或非人形角色无需强填对应特征。可用 `description` 概括已有设计。
- `animations` 包含范围文本和候选动作数组。`features` 记录特殊表现，`sources` 记录已有资源路径或链接，`deliverables` 至少包含一项。所有列表均使用非空字符串作为元素，没有内容时使用空数组。

批量制作以 `animations.required` 为唯一目标清单，写主参考中的准确动作名。已有项目追加动作只更新这个数组，保留原需求记录，先核实原画与绑定能支持新增动作。动作名大小写须一致。用 `action status --project ID` 查看进度，详见 [批量制作](workflow.md)。

用户要求主参考所有动作时设 `"animations":{"scope":"reference-all","suggested":[]}`。第 02 步 inspect 从主参考实际场景填入完整 required。已有项目不必重建，直接运行 `inspect --project ID --scope reference-all`，沿用原参考与原画依据。已有目标缺失时查明场景，不擅自删除。
