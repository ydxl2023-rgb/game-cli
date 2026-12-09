# 材料副本 201001：原资源输入与现有复用路径

本记录只完成离线资源准备。没有操作 Unity、改写正式 Assets/config、生成场景/材质或实现 C 的玩法、经济规则；不构成 201001 动态验收，也不更新工单为 done。完整身份、原始输入哈希、正式资源 GUID、源配置和捕获时正式输入哈希见同目录 `material-dungeon-resource-inventory.json`，可由 `prepare_material_resource_inventory.py` 重新生成。

## 原包与场景依赖

使用同版 manifest `research/chapter-two-original/DefaultPackage_106.202611191278.bytes`，SHA256 `eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7`。沿现有 `tools/prebattle-fidelity/recover-assets.py` 下载路径校验 MD5、原 CRC、Unity CRC、大小，记录 SHA256。五个包及选择的原序列化对象保存在忽略目录 `client/Library/GameCLI/NextCapabilityBatch/c-resource-preparation/`，不能将该缓存当正式 Unity 导入产物。

| 原包 | 原 MD5 | 字节数 |
|---|---|---:|
| assets_data_models_room | 1f784f05c2a5d9f6ab0f664b90332c36 | 80694 |
| assets_data_models_room_material | 57a8ca212bc066b0abaa28944e6af372 | 5302 |
| assets_data_models_room_mesh | 07194afbe3b0de88ae3c1970d2278619 | 104337 |
| assets_data_models_room_textures | 46ee476e3c6e3138363d5bf028fbad98 | 5607911 |
| unityshaders | a2b76bb03c63e5a4a0d4eb242a8bea75 | 80350 |

原容器 `assets/data/models/room/map_11.prefab`，root GameObject PathID `-8767128742864266561`。完整层级为 13 节点，包含 `rooms/0、1、2`、四个网格对象、`up/down/team_0/team_1`；四个网格均为四顶点、单 submesh，全部引用 `battle-9` 材质（PathID `-6926401812868125129`）。

`battle-9` 使用 `Zombie/UberShader`（PathID `1675720262821590351`）和 `_LIT_UNLIT`。其 `_BaseMap` 是 **rm5**（PathID `5912878297220092523`），不是按地图名推断的 rm11；scale `(1,1)`、offset `(0,0)`。纹理为 1024×1024、format 51、1 mip、colorSpace 1、filter 1、wrap U/V/W 0。原解码图已在 `extracted-resources/assets/data/models/room/textures/rm5.png`，正式 Assets 中没有 rm5 同名候选，也没有 map_11 文件。

原 shader 的压缩程序与已有 `extracted-resources/assets/data/shaders/uberlit.shader.json` 字节一致，ParsedForm 经 JSON 标准化后值完全一致；Python 原始比较中的两个差异仅是 tags 对由 tuple/JSON array 表示。已有 `tools/first-battle/fidelity/exact/source-map-shader/index.json` 的 program 30 和 `client/Assets/Data/Scenes/FirstBattle/Effects/SourceMapUnlit.shader`（GUID `cda2ca1050076324ab1f4fbd4bba5cea`）是可复用路径。现有 battle-12 材质使用另一纹理且 scale `(7,1)`，不能直接替换 battle-9。材质全部 uniforms/render state、实际照明与画面仍须由 M 正式生成并动态检查。

## 怪物、动画与特效

原 201001 配置指定 Normal group 10013、Elite group 20013。WaveRule 为 Normal、Normal、NormalAndElite、Elite、Elite；`BossMonster=[]`。90001 只是 `MonsterShow` 预览身份，即使配置 `Boss=true` 也不能将它另加为 Boss 波。

| 201001 身份 | 已安装原皮肤目录（FirstBattle 下） | 已有攻击 Play |
|---:|---|---:|
| 30085 | moster_1_yezhu | 30001 |
| 30086 | moster_2_yuren | 30002 |
| 30087 | moster_37_zhizhu | 30026 |
| 30088 | moster_4_chailangren | 30004 |
| 30089 | moster_33_heilang | 30030 |
| 30090 | moster_5_chailangren | 30044 |
| 30091 | moster_6_chailangren | 30045 |
| 90001（仅预览） | moster_1_yezhu | 30044 |

七种皮肤的 atlas、skel、png、Skeleton/Atlas 资源、材质链已在正式工程，inventory 保存各自 GUID、哈希与现有身份 aliases。30085..30091 和 90001 **尚未注册于正式 FightModelConfig 或当前 map_0 的 monsterIds**；皮肤存在不表示 201001 身份已接线。七个 Play 的正式 FightPlayConfig 行及当前 BattleLaneView sourceEffectKeys 均存在，对应刀光、齿轮命中、标枪命中/弹道、爪命中、弓箭命中/弹道、弹弓命中原特效 GUID 均可解析。仍需按正式配置/生成通路完成新身份、原 map_11、入口及报告接线；不得通过复制固定战报代替。

## Home 原税点身份

Home 场景 GUID `e16c68617223c404ca3f8004f6872337`。

| 路径 | GameObject localFileID | Transform localFileID | 位置 |
|---|---|---|---|
| /RecoveredBuildingScene/RoadPoint/TaxPoint1 | 968805433 | 968805434 | (-14.86,35.3,11.44) |
| /RecoveredBuildingScene/RoadPoint/TaxPoint2 | 1415543276 | 1415543277 | (-19.79,35.3,16.78) |

RoadPoint 与 RecoveredBuildingScene 均为单位 TRS，故这里局部位置等于世界位置；与原 `Building_sdc` 的 transform 878/GameObject 472、transform 1119/GameObject 534 一致，仅有浮点序列化精度差异。Home 中对这两个 Transform 的入引用只有组件所属 GameObject 和父 Transform children，**没有 MonoBehaviour 业务字段引用**；当前 Home C# 也无 TaxPoint 引用。因此只能确认原锚点存在，不能声称已接真实回村纳税业务。

发现/到期、号角扣除提交和取消失败退款、随机波次分配、金币分账、税率以及未知 Drop 裁剪仍按主任务列为未批准规则。本资源准备不增加任何决定；上述规则未决处和自然章节阻塞须继续保留。
