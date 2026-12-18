# 灵魂医者

Home 设施 10 使用角色 90001。角色直接加载带三根骨骼的完整预制体，Equips 保持空集合。角色正面为 Unity 本地 +Z，墓地站位由 propFacility.xlsx 控制。

- 美术源文件在 art/spirit-healer/SpiritHealer.blend。Float 驱动悬浮，Left 和 Right 分别驱动两翼，Idle 为 30 FPS 的 3 秒循环。
- tools/spirit-healer/build.py 可在 Blender 5.2 后台重建源文件和 FBX。执行前保留手改版本，脚本会覆盖两者。
- 修改现有网格后可直接覆盖原 FBX，保留 .meta。颜色来自顶点色 Color，Unity 用 Frost 材质显示。
- 首次重建预制体时，将 SpiritHealerImport.cs 临时复制到 client/Assets/Editor，执行 Rpg3x > Home > Import Spirit Healer，完成后移除临时脚本。保留生成的控制器、材质与预制体。
