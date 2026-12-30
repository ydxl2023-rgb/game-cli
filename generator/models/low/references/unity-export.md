# Unity 角色导出约定

用户提供参考角色时，以当前资源事实为准。RPG3X 本次指定的参考是 `GameCLI/examples/unitys/rpg3x/client/Assets/Data/Art/Heros/Boy01`；它不是要求所有模型采用同一骨架或复制同一套动画。

## 角色包结构

```text
OrcMale/
  OrcMale.fbx
  OrcMale.prefab
  OrcMale.mask
  Materials/
  Texture/
  Animations/
    NoWeapon/OrcMale@Idle.fbx
    NoWeapon/OrcMale@Run.fbx
    SwordShield/OrcMale@Attack1.fbx
    TwoHandSword/...
    Bow/...
    MagicWand/...
    Other/OrcMale@Anim1130_V01.fbx
```

- 使用稳定的 PascalCase 角色名。主模型名、Prefab 名和 Mask 名一致。
- 主 FBX 包含模型、材质槽、蒙皮及绑定姿态，关闭动画导出/导入。
- 每个动作文件只包含相同的骨架及一个 Take，文件名为 `角色名@动作名.fbx`。Clip 名取动作部分，不含角色前缀、Blender 对象前缀或 `Take 001`。
- 变体用明确后缀，例如 `_V01`，并保存完整的源序列/动画 ID/变体/文件/时长映射。
- 按实际可确认的武器动作分类。Boy01 的目录包含 NoWeapon、Bow、DoubleSword、MagicWand、SwordShield、TwoHandSword；不要凭空给另一个模型增加这些武器动作。未知动作保留原 ID 并归入 Other；实际有枪械动作时可使用 Rifle 等明确类别。
- 材质为独立 `.mat`，核对实际材质槽顺序并在 Prefab 的 Renderer 上明确绑定。主 FBX 禁用材质导入时，仅设置重映射不一定会产生正确显示；必须实际渲染验证。纹理依赖放 Texture；纯色模型允许没有图片，不制作虚假贴图依赖。
- 原全动作合并 FBX、JSON、验证日志和脚本保留在制作/历史目录，Unity 角色包根目录只放实际角色资源。

## Avatar 与导入

Boy01 主 FBX 使用 Humanoid/Create From This Model；动画使用 Humanoid/Copy From Other，引用主模型 Avatar。若当前角色符合人体拓扑，应建立并实际验证自己的 Humanoid Avatar，不能引用 Boy01 的 Avatar 来冒充适配。

按源骨骼语义和父子关系建立 HumanDescription；需要时重命名主要关节，并同步顶点组与全部 Action 绑定路径。不要只靠集合顺序或骨骼空间位置猜完所有关节。额外骨骼保留稳定名称/源 ID；骨架不满足 Humanoid 时明确报告差异，不静默将 Generic 当成参考要求已经达成。

检查米制单位、Unity Y-up、角色 +Z 朝前、枢轴、根节点缩放及静止姿态。更换坐标基底应一致地作用于网格和骨架，保留动画的局部基底关系；不要只旋转网格或仅改文件名。

循环用于 Idle、Walk、Run 等确属循环的动作；攻击、受伤和死亡等按片段用途设置。沿用参考适用的根运动、保留原朝向/位置、Mask 和压缩设置，针对具体动作验证。空 AnimatorController 与 Boy01 的资源 Prefab 一致；除非任务需要，不擅自创建业务状态机或替换游戏角色。

## 按参考设计角色自己的动作

用户已纠正 OrcMale 第一版的动作制作方向：Boy01 只作为动作数量、分类、命名和用途的参考，具体攻击应优先使用 OrcMale 自带的攻击动作和原生变体做小幅变化。不得再默认从零编排攻击姿势、程序化 IK 轨迹或夸大的种族发力。优先调整速度、短暂停顿、片段衔接等节奏；保留原动作的身体发力、手脚配合和主要轨迹。基础动作可复用，缺少的基础动作可按骨骼语义重定向，逐项注明来源。

先建立“目标动作 → 原生源动画 ID、变体、Action → 实际修改”的完整映射。源动作种类少时，明确标为同一动作的节奏变体，不把重复动作或改名包装成新设计；没有合适来源时记录缺口，不强行推导。完全重新编排只在用户明确要求时采用，并先用少量动态预览验证方向。原生改制应在 Blender 中比较修改后片段与对应时间的原动作，记录偏差；数值检查通过不能作为动作审美质量的结论。

复用并变速后，同步 Action 的手动起止范围和实际输出帧数，避免沿用源范围而截断导出。原曲线可能同时保留毫秒时间点与帧网格时间点，压缩时间后不要让关键帧更新/去重静默丢弃近邻键；用源时间映射做位姿对照。可移植 TRS 中输出单位四元数；跨工具旋转插值不一致时按约定帧率烘焙，并在同一采样时刻核对实际骨骼位置。

为双手武器保持稳定的持握距离，为原地攻击约束支撑脚，检查握拳、肘膝朝向、回到准备姿态和循环首尾。保存真实 Blender Action 与可复现的制作脚本，重新打开工程进行全量姿势采样并渲染动作阶段图。原始动作保留在版本工程及 `Animations/Source` 等明确的源分组，Unity 中迁移用 AssetDatabase 保留既有 GUID。新设计片段使用标准武器分组和 `角色名@动作名.fbx`，独立清单记录原参考、制作方法和接触阶段；没有接入业务时不把这些阶段当作已配置的游戏伤害事件。

跨骨架重定向必须纳入参考 Armature 对象的 `matrix_world`、单位缩放和轴向。不能把源骨骼的局部 `PoseBone.matrix` 或位移直接当成目标世界空间；厘米和米的差异会产生严重错位。骨长和头身比变化后，检查脚底、翻滚和起身的地面接触，必要时在 Blender 中另做支撑面修正。有限坐标、Avatar 有效或文件数量正确，都不能替代模型范围和实际预览检查。

## Unity 中的实际验证

通过 UnityCLI 可用的命令进入项目、检查编译及 Console。CLI 不支持 ModelImporter 或 Humanoid 配置时，沿用项目已有的 Editor 作者工具，以 AssetDatabase、ModelImporter、PrefabUtility、AvatarMask 等实际 Unity API 完成；不要手写 `.meta`、`.prefab`、`.mask` 或 `.mat`。

验证主 Avatar `isValid`、`isHuman`，动画均为 Humanoid 且引用同一个 Avatar；核对完整动作映射与文件数量。用隔离预览场景采样并检查 SkinnedMeshRenderer 的真实变形，渲染代表动作；不改动用户已打开的场景，也不以文件命名正确替代导入验证。

Humanoid 采样应使用实际 Animator 和受控的 PlayableGraph，保持 Graph 存活至 BakeMesh/渲染结束。比较待机和奔跑等不同动作的实际顶点位移，避免将全部停在绑定姿态的有限数值误认为播放成功。静态预览还需检查材质颜色和姿势；必要时用 BakeMesh 结果生成临时静态预览，以排除编辑器 GPU 蒙皮缓存。

资源移动使用 AssetDatabase 保留已存在的 GUID。生成新角色包时保护参考角色，只向约定的新目录写入。实际 Unity 导入生成的材质、Mask、Prefab 和 `.meta` 可随 FBX 回收成可移植角色包；发布包放到任意项目时其内部 GUID 依赖应保持完整。
