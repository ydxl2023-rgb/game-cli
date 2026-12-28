---
name: rpg3x-ui
description: RPG3X 项目中迁移旧 UGUI 预制、Widget、VM 和主界面，处理竖屏布局、图标、九宫格与摇杆。
---

# UIStudio 与 Unity UI

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

由 UIStudio 发起时先按 GameCLI/AGENTS.md 验证绑定及 ProjectSettings/GameCLIProject.json 双 ID。读取 [Widget](../widget/SKILL.md) 和 [页面管理](../widget-extension/SKILL.md)。比对旧 prefab 层级、图集、Sprite Border、Image 类型、字体及点击区。

## 实施

在 Assets/Data/Widgets 下用 Unity 工具迁移依赖，保留 GUID 关系并替换旧 Lua 绑定。以 1080×1920 竖屏和安全区布局。Home 货币贴顶，头像和 ID 在下方，移除遮挡底板。摇杆为共享控件，阻止输入穿透。

库存、余额和说明等静态信息优先直接排在页面底图上，用留白或细分隔线组织内容，少用亮色底板和圆角描边。邮箱选项只给选中行添加无描边底色，保留圆形选择标记。

## 验收

在 Game 视图检查长文本、滚动裁剪、已学和未学状态、关闭重开、实际点击结果。用不同宽高比复查，不能只验 Scene。

按需查阅 [home-ui](../../../examples/unitys/rpg3x/migration/modules/home-ui)、[common-joystick](../../../examples/unitys/rpg3x/migration/modules/common-joystick/README.md)、[skill-learning](../../../examples/unitys/rpg3x/migration/modules/skill-learning)。
