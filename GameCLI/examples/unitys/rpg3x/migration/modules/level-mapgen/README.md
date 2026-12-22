# MapGen 章节制作

Unity 2022.3 打开 Rpg3x → MapGen。在编辑模式中工作。首次打开载入已导出的第一章。改顶部章节号后点击「打开 / 新建」，左边标题显示当前编辑的章节。

1. 设置章节名称、种子、关数与卡点间隔。地图宽度至少 48，最大 256。长度最大 384。最短可用长度是 17 + 19 × 实际营地数，首领关会额外增加两个营地。
2. 点击「生成整章」。普通关默认 3 处营地，间隔关多 1 处并配置精英首领，最后一关多 2 处并使用最终首领。当前章采用林地，秋原使用另一套地表颜色。怪物池填写 CharacterConfig 中的数字编号。
3. 选中关卡，点「Scene 全图」或「营地」检查模型。蓝点是出生点，红点是营地。Scene 使用 PreviewSceneStage 隔离预览。警戒圈和巡逻线只在编辑器绘制。点「退出预览」回到原场景。
4. 「仅重抽当前关卡」只改变该关的 revision。勾选列表右侧的锁可在重做整章时保留选中关卡。先锁定满意的重抽结果，再改全章种子，最后导出。未导出内容在重新打开章节、关闭工具或编译脚本时丢失。
5. 「验证寻路」对所有营地入口、怪物站位、巡逻目标及支路宝箱接近点运行 PathfinderService 标准 A*。检查静态圆形占地重叠、章节内栅格重复和怪物预制。通过后「导出章节」写入 Assets/Data/Levels/Chapter001 等目录。缩减关数时旧文件不主动删除，读取以 Chapter.json 的 count 为准。
6. 「生成并导出连续章节」从当前章节开始，最多一次十章。沿用当前设置，递增章节号和起始等级，保留目标章节已有的锁。确认后替换未锁定关卡。

## 接入约定

- com.oathx.mapgen 的 Runtime 无 UnityEngine 依赖。MapGen 以半单位格的整数进行布局和阻挡计算，使用项目定点数 GridMap 与 PathfinderService。LevelGenerator 在产品层组装关卡和营地。Unity 编辑工具位于 Assets/Editor/Level。
- Chapter.json 存储制作参数与锁定关号。Level00101.bytes 是 UTF-8 JSON，可用 JsonUtility.FromJson<LevelMap>(asset.text) 读取。编号按三位章号和两位关号拼接，与原 propLevel.xlsx 的旧场景 ID 分开，未替换旧表。
- 地图原点为零，单格 0.5 Unity 单位。LevelGround.Position 取格中心，LevelGround.Build 创建平面网格与纹理，调用方释放。terrain.CreateGrid() 创建同一网格的导航数据。cells 采用 Base64 编码，0 代表界外，低位 1/2/3 表示草地、道路、营地，最高位表示阻挡。
- 关卡 rank 为 0 普通、1 精英卡点、2 章节首领。营地 rank 表示本地强度。角色配置引用、等级、倍率、巡逻点与警戒半径均为数据，实际战斗、掉落及结算留给 LevelWorld。预览里的接触阴影只用于静态模型展示。
- 本阶段未改变 Home 出征入口、存档及原副本表。验收截图和运行记录位于 runs/20261218-level-mapgen。
