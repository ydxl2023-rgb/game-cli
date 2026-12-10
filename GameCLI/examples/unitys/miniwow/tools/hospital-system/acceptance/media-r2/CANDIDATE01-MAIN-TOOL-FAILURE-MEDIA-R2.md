# candidate01 首主链工具失败轮媒体 R2

实跑目录 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-194308-party-hospital-main`。候选SHA `cd9bd3062cec9c1cbdbdaf03c088451ad39b270076d04c18c7e53330d1fafafa`；输入真实旧首招检查点 `fresh-first-recruit-typed-checkpoint.json`，SHA `66f99502f2ff062a66b2252b317dbc51e010f24801cacd63c154f1e8b83d1cfe`，没有声明修改字段。这是旧合法检查点继续，不是本轮当前候选从新开场全过程。

原主段 `df0dbf2788ca4036854f59d8b26c0a04`（366帧/369文件逐哈希零不匹配）与支付短段 `28fe0f562d7046309200c8bd6095baab`（129帧/132文件零不匹配）闭合保留。派生在 `client/Library/GameCLI/HospitalSystem/media-r2/candidate01-main-tool-failure`，沿既有TSV VFR+禁B帧+显式vflip，没有裁剪、补帧或删掉工具失败。画幅720×1280，时长20.44秒/6.64秒，精确时间仍以TSV为准。

R2先scan两片各一张时间轴，读对应索引；针对缺料泡出现/来源关闭细查主段6.5–7.8秒一张16样本图，未取完整单帧。可见医院修复后真实进入、无料材料卡、约6.9秒开原道具图/名/拥有0/描述/获取途径泡，约7.6秒来源点击后关闭医院回城并真实走向商人；后有原市场选择、购买确认、返回医院实际制药。主段末尾正在材料飞行和共享进度，支付短段看到患者/制作态变化，但不签截断后的治疗过程。

独立读实际指针前后账本：010缺料点击不改币/草/药；actual-current-herb-source-native-pointer前后玩家18740、草0、药0、本人500000均不变。013正式offer6001确认后玩家18740→18710、草0→1、药0；其后手领任务原奖励，020制作前草51，真实点击后草50/药1、币与本人钱包未因制作变化。不能把任务奖励50称runner赠送或再算一次制作。

`failure-observation-tool-error.json` 保留外部HospitalReviewObserver.World反射FloatVisual.caption仍按field读取的NullReference调用栈，R已声明7条均observer栈，并重编外部observer重跑。此轮标 **tool_invalid（完整主链未通过）**；已发生的原泡/来源/真实市场购买UI子过程可以独立留证，不把API治疗身份当完整视频签收，不把本轮与下一重跑拼成一次主链。

原药材泡/商人导引在本轮首档1920实画面已出现；仍需下一完整轮及高档锁定、未开市场、快速换泡、2400/安全区、关开旧引用清理。医院领取、自然主治疗完成/出院/首次探索在本轮未签。

派生视频SHA256：主段 `ac36b52adc7f48ac1265a39e9f4934f121b3bbbed6035907f3aec47471a77ce0`；支付段 `d6d080fbfc399902f38f39b34526232c9544f5f4f8f9caa8aa85c63f149b79fa`。索引与原件链见各`-encode.json`和helper缓存 `.ai-debug/video-analysis/candidate01-{main-before-tool-failure,payment-tool-failure}/quick`。
