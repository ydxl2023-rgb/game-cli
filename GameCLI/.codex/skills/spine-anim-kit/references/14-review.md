# 14 整套对照与逐动作验收

运行 `node $cli compare 14 --project ID`。看 animation/compare.html，左参考右新角色，可用 #动作名、慢放、叠图、骨骼和轨迹。compare/ 看整身，check/ 看风险邻帧。review.json 的 rows 中 metrics 同时记录相对首帧位移差、绝对位置误差和两侧 X/Y 极值、时刻、跨度，以设置高度为单位。resources 检查公共槽，layers 检查实际遮挡，issues 定位突变、循环、换件和网格。缺少可用参考层序的部件按自身设置层序检查。局部图按风险和实际遮挡量排序，同一组部件的同向层序问题只展示最显著的一处，优先看网格、搭接和持物遮挡，红框代表自身反转，逐项查看 issues 和邻帧，确认前后关系及连接是否合理。heldOcclusions 列出持物被其他部件实际挡住且层序反向的峰值时刻；逐项检查，尤其注意前发切断工具。不要仅凭数值验收。

逐动作检查连续播放和局部。重点看起势方向、爆发幅度、握点、脚底、落水、法杖遮脸、循环与跨段衔接。放大检查肩根、肘、袖口、手腕和工具。发现错误覆盖、穿插或断口，先修复并复看，禁止把已知可见错误写进 approved。合理换层在原有 notes 中说明依据。修改动作源后重跑 build 和 compare 14，未命中的动作自动并行检查，查看 cache.workers、cache.checked 和 cache.reused，未变且已通过的动作复用结论，未通过的继续核对。只提交已目检的当前版本，不能重放旧 decisions 代替复核。查看后用 `node $cli compare 14 --project ID --input decisions.json` 一次提交多个结论，如 `{"idle":{"status":"approved","notes":"实际观察"},"attack":{"status":"rejected","notes":"遮脸"}}`。未看过的留空。用 action status --project ID 查询。

walk、run、runaway 默认从参考脚槽及骨映射识别两只脚，可在 poses.json 顶层或单动作指定 feet，如 [["左脚参考槽","左脚目标槽"],["右脚参考槽","右脚目标槽"]]。在播放器看两条足底轨迹。review.json 的 gait 按槽对记录 reference 与 target。stride 为相对躯干水平跨度，lift 为最低实色点的纵向跨度，均按设置身高归一。peakAt、landing、support 是抬脚峰值、估计落地和近地采样秒点，alternate 表示两脚是否交换水平次序。近地按最低高度附近抬升范围的 15%（至少身高 0.3%）估计。步幅和节奏提示需结合透视与实际承重复核。无独立脚槽或无法配对时看 reason，核实槽名或逐帧人工检查。在游戏尺寸复核完整循环，明显碎步、错拍、滑步、悬空或支撑腿错位应返修。
