# 生物工坊导入

[Unity 实机图](../../runs/20261230-workshop-monsters/unity.png) · [生物与编号](roster.json) · [初始配置与导表](configuration.md) · [逐个运行记录](../../runs/20261230-workshop-monsters/runtime.txt) · [资源校验](../../runs/20261230-workshop-monsters/validation.json)

## 使用

30 个角色的编号从 28024 到 28053。关卡和 Home 刷怪配置可以直接引用这些编号。本次没有向现有刷怪池追加角色。数值沿用现有职业模板，后续平衡调整以 Excel 为准。

- 源包位于 `art/MonsterWorkshop/Monsters`。每个生物有 2,000 个三角形，保留原骨骼和八段动作。旧版本和英雄装备不参与本批导入。
- `client/Assets/Data/Monsters/<Name>/<Name>.prefab` 是运行时角色。仅需外观时使用 `Prefabs/<Name> Standard.prefab`。材质和调色板在 `Shared` 下共用。
- 原动作保存在 `Animations/Default`，独立控制器覆盖项目标准动作。Attack1 和 Attack2 各有一组对应帧，当前普攻选用 Attack1。导入时采样蒙皮动作计算包围盒，远程用头部或下颌挂点发射。
- 导入和挂点遵循 `tools/warband/WarbandImport.cs` 及 `client/Assets/Editor/TreantAssetSetup.cs`。工具使用 Unity 原生模型导入器、控制器与预制体接口，临时场景独立于当前编辑的场景。

## 复核与再导入

以下路径以 RPG3X 为根目录。已导入的项目无需重复执行。

1. 按 [配置说明](configuration.md) 检查或生成表。运行 `python tools/workshop-monsters/timeline.py` 核对攻击帧，明确需要更新时加 `--write`。
2. 在编辑模式将本目录两个 C# 工具临时复制到 `client/Assets/Editor`，刷新并等待编译。重新导入会更新选中的同名预制体和控制器，操作前先检查这些文件的手工修改。
3. 向 `client/Library/WorkshopMonsterImport.request` 写入空格分隔的英文名，例如 `Wolf Hydra`，或写入 `all`。等待 `client/Library/WorkshopMonsterImport.json` 更新，检查 ok 和 rows。移除工具前复制该报告，移除操作也会写入同名文件。
4. 打开 App 场景，向 `client/Library/WorkshopMonsterProbe.request` 写入 `verify` 后进入播放模式。在登录页等待校验，无需登录。验证通过角色工厂逐一加载，检查配置、攻击、受击窗口、死亡溶解并输出预览。输出目录为 `runs/20261230-workshop-monsters`，重复运行会更新 runtime.txt 和 unity.png。
5. 停止播放，在上述两个 request 文件中分别写入 `remove`。等待 Unity 删除临时脚本并完成编译。工具源码保留在此目录。

全项目 [代码规范](../../runs/20261230-workshop-monsters/gamecli-code.json) 和 [系统依赖](../../runs/20261230-workshop-monsters/gamecli-architecture.json) 仍有既有问题，均位于 Assets/Scripts。报告保留了检查范围及限制。静态检查不覆盖所有生成代码、反射和条件编译分支。本次使用编辑器播放验证，未做正式包测试或关卡数值平衡测试。
