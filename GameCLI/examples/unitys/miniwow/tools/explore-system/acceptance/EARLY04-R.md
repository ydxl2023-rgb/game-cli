# early04 原始伤害复核与二区观察工具

R `/root/reviewer`，2026-12-10。early04为M开发运行，产品manifest 7839项，SHA `e7dba61b1f8fccd5c78cfc896a9f448e92b71f8257fd70a8164f5dee5e116246`。R仅读原件、审计保护与编译外部工具，没有调用Unity或写用户档。以下不计R独立运行/画面/完整核心链通过。

## 143 稳定 HP 的真实报告

原件 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-124158-party-explore-early`。world trace第35行/frame224记录第一次真实922→819，receipt `1d9dcbda24b04b0bb9a2bf33057f66a8:1`，发生于loop正式轮询之前的实际制作期间。之后poll保留8份不同receipt的819→819报告。

8份逐动作一致：normalized opening143/max161；第一轮143原技能2004301自疗+18到161，然后原怪40001 basic30001伤害−18回143。净normalized HP差0，原单位当前HP819保持；819/922=88.8286334%，始终高于医院≤80%自动门槛。不能把正常自疗称漏扣血或医院故障，更不能为触发医院改伤害/技能/HP。

8份均沿用既有独立 `check_v3_effects` 核对通过；当前FightModelConfig SHA与该manifest相符，未拼新配置。原始poll SHA `2f47b2d41b5b0c9e6db5d5ff4624e68ea156dc3fc9f97159cf5b87592e8e7799`，trace SHA `ea9cad21eb29b8b11b33299bce62873dcaa1eaf266cbe5d8bc3e1651e4545fd7`。逐报告证据在 `client/Library/GameCLI/ExploreSystem/acceptance/preparation/early04-original143-self-heal-audit-r01.json`。

M以StopRequested正常finally结束，R随后重新逐值核当前native7/typed3和双备份exact，canonical仍 `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`。只读证据 `protection-and-lawful-input-audit-r05-after-M-early04.json`。

## 新的真实选区前缀

解除工具freeze后，`run_explore.py --select-area 2` 只走实际入口：Map→`RegionLabelClick`→真实BigMap→`BoundControl("area",2,true)`最上层射线单次点击→观察原云层存在/完成→实际新Map背景Sprite资产路径、绑定详情prefab路径、IsDetailReady与view ACK→再核实体currentArea/viewed2。没有设置地区、血量、时钟、seed或发送伪到达；未观察到云或资源未就绪则保留失败，不用重放业务凑成功。

`MapResources()`提供小体积原生资源/云elapsed、实际动画track和covered callback只读证据；完整Snapshot/50ms trace也加入相同投影。每份未就绪区域射线探针保留原件。若目标原按钮不在顶层，等待有界失败，不以调用VM delegate或设置camera替代用户点击。

输入的相邻 `origin.json` 只有在inputSha256匹配时才自动继承syntheticGameplayFields和来源；也支持显式 `--declared-fields`。续档继续保留这些声明，不能把已追加101012的输入写成无声明自然档。现已准备的0e78…输入当前区仍1，只声明101012，二区本来无需日期；最终独立分支优先由同最终候选合法checkpoint重新派生，并记录精确差分。

## 七英雄与二十原怪

Hunting组现遍历当前实际owned七英雄与20原怪，共140对。每对固定唯一声明receipt，重复同输入仅核可复算；副本的起始HP明确设为该英雄真实装备最大HP，live HP完全不写。不遍历或挑选随机seed，不补阵容、不称自然抽到。报告保留源实际HP、声明起点、原模型、规则单位、结果/空奖励和生存真伤/死亡分类。

140矩阵尚未实跑；不能预先断言二区必有alive injury。该组可以在已加载Home下单独调用Verify，不必等严格医院链终点；真实二维分支仍须实际原怪结果及世界服务证据。

## 当前工具冻结点

新外部DLL `client/Library/GameCLI/ExploreSystem/development/observer-area-prefix-owned-monsters-r05/ExploreIndependentReview.dll` 已Roslyn exit0；Python语法/help通过。没有由R运行或装载。

| 文件 | SHA256 |
| --- | --- |
| DLL | `b2e28b4dce21a95ed88fa48afb6f41c39cd4ecafb0169ae5f0d293fd64495dd4` |
| compile.json | `08cb00f455d0db9f24f0917451baaed91db5475497a29b8fda3b86f1263637ef` |
| ExploreReviewObserver.cs | `9fc459239e965ff2fc3f496b85c27e9fc3fa8e067300cc5fe7299f2b0a1f1798` |
| ExploreRulesReview.cs | `b2dd0c33964c80b084b7a901cb4cc87313fe9b8f50c0a5e4946cde735b672a8f` |
| compile_observer.py | `db4b758c87b980347efa289c7f3360cc2c25e1fef15416c8c3e00bb4def098c6` |
| run_explore.py | `5c970bb2009c9b9094f368f423c10c6904856fe2491b4fa99444bbea49b15a52` |

工具源再次停止修改；下一实际执行期间保持冻结。最终61项运行签收仍为0，不以M的7人实际循环或工具矩阵数量代替R的独立同候选签收。
