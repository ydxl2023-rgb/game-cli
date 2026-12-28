# 12 分析整套动作

运行 `node $cli action analyze --project ID`。目标取自 project.json 的 animations.required。每次重新读取第 11 步与实际场景，生成 animation/reference.json、reference/动作.png 和首次空白 poses.json。重跑保留创作源。

逐项看图，在项目 ANIMATION.md 记录分组、关键秒点、方向、幅度、接触、换件及衔接。reference.json 的 heights 为参考与目标设置高度，axes 是视觉骨段，choices 和 tentative 仅供选择。slots 列出挂点和可用附件。actions 下每项有 duration、selected、active、changes、timelines、angles 和 samples。samples 每行是 [秒,{骨名:[世界X,世界Y,相对父轴角度]}]，含原始键和 60 Hz 补点。需要完整矩阵或顶点时，用本技能 lib/preview.cjs 的 source 和 lib/action-data.cjs 的 scan 读取运行时。默认隐藏但整段挂载的换件会给出路程最长的候选顶点及其索引，最多四个槽。用轮廓核实它是否真是镐尖、竿尖或线坠，再在 13 里指定 trackPoints。看实际生效槽，检查隐藏空槽、同名附件多槽、换脸、阴影、尘土、水波、工具与鱼线。量出起势、蓄力、接触、回收、落地及首尾。
