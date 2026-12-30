# 暮色森林的植被与遗迹

打开 `client/Assets/Scenes/Levels/Chapter001.unity` 直接编辑。Harvest 下的每株采集物独占一个半单位网格，移动时连同父节点一起移动，保留至少一个可到达的相邻格。LevelPlant 的 Resource 填材料编号，0 代表直接食用的浆果，Fruit 指向单独隐藏的果实。Ruins、Shrubs 和 Landmarks 管理遗迹、灌木和地标。GroundCover 按区合并，不参与阻挡。

调整后从 Rpg3x → MapGen 选择第一章，点击「保存场景、烘焙寻路并导出整章」。检查采集点、出生点和怪物位置的连通性。每次出征各点可采一次，试炼不带回收益。

## 首次布置记录

保留的制作脚本只用于回溯初版。手工编辑以 Unity 场景为准。Blender 源文件和 FBX 在 `art/level-wilds`。在 rpg3x 根目录运行 Blender 后台脚本 build.py 会重写模型源文件和 Library/GuardWork/wilds.json。layout.py 依赖未布置的原始 Route.bytes，初次布局已保存在同目录的 placement.json。

WildAudit.cs 是离线制作工具，仅供还原初始布局。需要在干净副本的未布置章节中使用，将其临时放入 Assets/Editor/Level，准备好 Library/GuardWork 下的 wilds.json 和 placement.json，在打开第一章且停止播放后向同目录 wild.request 写入 create。完成后写入 clean 移除临时编辑器脚本。已有布局的场景请用 MapGen 保存。
