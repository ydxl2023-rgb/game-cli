# 开发实录离线审查

2026-12-06，R，candidate03。只审阅M开发原始画面，不等于R独立操作或自然章节通过；尚未操作Unity。视频由既有encode_recording.py逐文件验证原帧SHA后，按真实frames.tsv时间戳生成仅垂直翻转的观看副本，原983/568帧未改。

| 片段 | 原始来源/观看副本 | 已读证据与观察 |
|---|---|---|
| 地图、集结、三路战斗、结果与回村 | M run `20261206-152243-party-development-dungeon-keychain`，`014-random-map-entry-assembly-and-battle-raw-manifest.json`，SHA `10c1e5f00d4ed1264495488c6db850a87aec80d19c75142c308ae739bfab07e8`。观看副本 `client/Library/GameCLI/DungeonTaxBatch/acceptance/media-candidate03-developer/battle/review.mp4` SHA `b625c8ab1f5c9d474b83cfa3cb09ed213309fbca77831a8745a43b24ce88bb5b`，55.6秒，720×1280观看尺寸 | scan quick/ui-motion两张timeline-atlas及txt全部已读；原地图打开、五人真实集结/传送、三路map11动态、一路紫色失败及两路金色胜利、结算和回村连续可见。约46.7秒进入结果，52.7–54.3秒加载并返回。画面与业务300=238+62分别核对，不能仅由紫/金字判账本。 |
| 税任务导航未出现页面 | 同run `035-development-real-tax-point-receive-and-event-claim-raw-manifest.json` SHA `2ac9aa39a5d9e093b13c041c7e62065b56838551b7da5b596c3d74050203b1e6`。观看副本 `client/Library/GameCLI/DungeonTaxBatch/acceptance/media-candidate03-developer/tax-navigation/review.mp4` SHA `eeb5ec37e2a52a2bf4facd138c20128c1e7811b5defdfb38dd8a621fce1b348c`，31.32秒，720×1280观看尺寸 | scan两张timeline-atlas及txt全部已读；31秒都在医院附近同一视区，人物有待机帧差，未见税页。inspect28–31.2秒十六格及txt再次确认人物待机/位置基本不变、没有税页。不能用此证明精确导航数值，需r09只读player4/route/waypoint/NPC target/TaskGuide诊断。 |

聚合图与时间索引保留在 `D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-dungeon-c03-developer-{battle,tax-navigation}/quick/`，均先scan再inspect，没有预提全帧。

入口疑点：战斗片inspect0.3–2.5秒，`event-atlas-0000300-0002500ms.jpg` #04/#05，对应0.729/0.872秒，预览中上部出现巨大黑/棕贴图矩形，模型90001不可正常辨认，标题/20钻500金说明及底部集结仍可见。工具约1.0秒已提交集结，没有观察到预览加载稳定后的停留，故当前判定为**已可见异常/稳定终态未验证**，已集中退M/A查原模型/材质/相机；下一必跑入口应自然停留到预览加载结束，预览不扣费，不为此重战。

动态可见范围不证明：随机权重分布、Gold/税原子性、重复/迟到与重启、Actor到税点的精确距离、Inspector目视、2400/安全区与中间尺寸。本片实际逻辑视口须以对应状态文件为准，不能把720×1280观看副本称为1080p原帧。最终候选及新增差异仍须按PLAN执行。

## candidate04 真新档前缀

R唯一新档155423的Movie原字节，经160243精确续跑。160243第一段原4269帧/235.95秒，原帧逐项SHA已核，观看副本 `media-candidate04-natural/first-chapter/review.mp4` SHA `3da1856d678c20f00174cbcb0ba4198c23ce8122ff9e74f8fa61e84dc3c4a86b`。先scan quick/ui-motion，四张timeline-atlas及txt全部已读；可见实际开场视频走帧、取水/修复/救人、原招募/医院/旅店/制作恢复、原固定战斗三路、结果、返回和正常Login重入第二章。未逐帧精查旧首章专项，不以概览替代新副本/税验收。

160243第二段原2148帧/116.53秒，观看副本 `media-candidate04-natural/second-before-dialogue-tool-fix/review.mp4` SHA `5c1ab328d988a86aa7caca4816e42f8158307c6fd0f9fcaf212d86ff8820ff9a`。scan四张timeline-atlas及txt全部已读：医院真实领取、60217对话及手领奖，约20秒后仍是原矮人对话形象/文本等待用户继续，直至116秒；没有出现哨子页。这与T-CHAPTER2-DIALOGUE工具漏处理原对话相符，不能据此称产品哨子页加载失败。该段保留为工具失败证据，不计通过。

分析目录为 `D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-dungeon-c04-natural-{first,second-tool}/quick`；本次总8张聚合图与索引，未提取完整帧，未对已经确定的工具漏点击问题额外inspect。

## candidate04 自然副本、税与两次交易

三个自然随机副本观看副本 `media-candidate04-natural/random-{first-tax21,second-tax22,third-tax22}/review.mp4`，依次SHA `ff96567248737e317e1d52f708f4efd138b3b44b54abada8cba80ed560e9c6bf`、`53e734b902fa1e0554dfa06a464f2463889d6a59bde363bbb114faa02f30d60f`、`1879fcf474d3d9b5f1f3262a6880a4e4c56605c748c013980b3750d2228eb646`。63.2/58/53.3秒，原1099/933/898帧均先逐项SHA验证；三个scan的3/2/2张时间轴与索引全读，再对首入口0.7–4.7秒inspect。原地图、稳定入口、三路地图11及动作、结算、回村连续可见。大黑块已消失、野猪可辨；白色居中标题/野猪/横幅重叠为仍开放的D-PREVIEW-LAYOUT，04不签最终UI。Gold/税结论来自独立冻结与逐人账本，不由画面颜色推定。

`tax-and-two-real-trades/review.mp4`，50.4秒，原687帧，SHA `e60c94b48f824a6c85717f1df7d1331551b8ab1ee1a52718a48a9723d6fc66f8`。scan两张时间轴及txt全读，可见人物到税点、原税页和四行报告70、真实领取后余额0、正常Return/重进、原铁匠制造/出售法杖和火枪、任务手领奖励并返回。画面与162929真实指针、typed净额280/税70及交易139/133逐值核对；未逐帧精查动画插值。

`hero138-real-funded-weapon/review.mp4`，25.28秒，原359帧，SHA `bfb485d8ebc29e9834899170ffcf759aea263eab1da2e320647e69060d7b20c1`。scan一张时间轴及txt全读，可见真实导航铁匠、制造、英雄列表、138实际穿武器、任务手领与自然奖励清理。138钱包0→两场本人净额51+71→支付113后9由原typed账本证实；概览仅证实际操作/页面走帧，不由小图文字宣称资金来源。

上述后两片分析目录为 `D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-c04-{tax-and-two-real-trades,hero138-real-funded-weapon}/quick/`。三张聚合图与索引已全读，无疑点需追加inspect，没有预提完整帧。原帧源保留在162929的059及165142的065 raw-manifest；观看副本仅按真实时间戳垂直翻转供审阅，不改原录制或补插业务画面。

## candidate04 有声明的运行边界

三个观看副本位于 `media-candidate04-boundaries/{cancel,model-fault,one-lane-loss}/review.mp4`，逐帧SHA核原282/388/1106帧，真实时长20.67/28.84/70.99秒，观看副本SHA分别 `31cbd33072898ca033e3efb0ea42adcef4bef7050ac3d81199dab525bfd376aa`、`2fc0acfb2e09d2cf9bf430c0400fec192db7b89e74a70b7faed1197c44e75723`、`bccccb50bd25aaa73aaaebad016cb18bced1cd643b03a82f4933f95670473396`。scan的1/1/3张时间轴与txt共五张均已全读，目录 `D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-c04-runtime-{cancel,model-fault,one-lane-loss}/quick/`。

取消片可见两次原地图/稳定预览→六人集结→实际返回主城，末段Home正常；费用不退与迟到旧owner无影响由原经济快照/实际runtime身份单独证明。故障片第一场已集结、实际出发后黑屏返回Home；随后正常原入口新场集结和取消恢复，不再黑屏；精确故障点与正常资源清理由041预期Console和040退役runtime证据证明。仅一路胜片可见3/1/1原部署、map11两路先失败而上路继续、最终整体失败结果与回村、人物实际移动到税点、报告27/领取后余额0；103净额/27税来自独立逐人账本，不由结果文案推算法。三片没有新增可见异常，已知入口标题/层级问题继续开放；未逐帧精查打击动画或用故障片签正常业务UI。

## candidate04 页面边界与尺寸

182031四个观看副本`media-candidate04-pages/{tax-report-null-late,map-null-late,1920-safe,2400-safe}/review.mp4`，原353/156/135/143帧、23.03/13.03/8.96/9.54秒，原帧SHA核验通过。观看副本SHA依次`22c772498fb4ab6c66f9fafceddc6cd9aea6f4988ef1ce032237230ea7407d43`、`d50a57ef19a5bdc64a988c031a66778a2f1cc57702c7cbbb5fc2f15b63c16fe5`、`c11c400daa676a94b1c28bdda6ae1e7147fec3e9d6556646068d606e8d998a33`、`5f331ffa2e56830ea40f52dbd6f3bd1226e8e98b94dbce1394cdd2e69c7175bb`。

四次scan各一张时间轴及txt共四张已全读，目录`D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-c04-pages-{tax-report-null-late,map-null-late,1920-safe,2400-safe}/quick/`。可见原页面故障不出页，正常恢复后税页/报告切换、正常Return→Login→新Home、迟到旧回调后当前报告继续显示；地图同样不出页→Return→正常新图→关闭返回。安全区片可见实际报告/地图/入口/关闭操作，四税行没有超出报告内容区，主要按钮均可点击。未由画面推定旧consumer身份，身份与经济以r18原读数为准。

静态快速几何：182031十二张原PNG按实际1920full/safe、2400full/safe、2160、2340分别保留。另做只缩放不改原字节的`viewport-candidate04-review/{report,preview}-geometry-contact.png`两张接触表和source-index.json，已全部查看：税报告四行/总额62/关闭按钮在各内容边界内；所有预览文字、号角按钮和关闭可见，仍重复原已知白标题/模型/横幅叠压，不能据尺寸按钮通过消除D-PREVIEW-LAYOUT。没有新增疑点需inspect或完整帧升级；未精查已经正常的每一full录屏，原片仍留存。

## 最终candidate05入口修复

184050六尺寸稳定2.25秒原PNG与布局JSON全部保留，完整查看1920full/2400safe原图，再查看六图接触表`viewport-candidate05-review/preview-contact.png`。实际黑棕单行标题完整显示“黑嚎兽栏-普通”，野猪移到横幅上方且层级正确，事件20钻500金手领说明对比可读，费用/持有余额按钮和关闭在各内容区内，未承诺未知材料/图纸。原生实际字段UpperLeft、Overflow、PreferredSize、#231a10、(540,-967.575)、scale1.95、model sibling2/banner3，与原方法/输入相符。

观看副本`media-candidate05-preview/{1920-full,2400-safe}/review.mp4`，原112/105帧、9.72/5.89秒，原帧SHA已逐项核；观看副本SHA `5d225f0139dca4d040a4ce5f6cd7eb75786e5efc45bdd489abe940cfdd9b2fd0`、`ece89f22ae3e40d7029d04704a327300241ca9eba35c65c7577943500bad98bf`。分别scan，各一张timeline-atlas及txt已全读：原地图→入口过渡→野猪待机/标题稳定→真实关闭→Home连续走帧，稳定期没有04重叠，过渡没有黑棕矩形。聚合图目录`D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-c05-preview-{1920-full,2400-safe}/quick/`。没有新的疑点需inspect/完整帧，D-PREVIEW-LAYOUT复验通过；不以入口片代替05自然前六章。

## 最终05唯一新档代表动态

184623原始分段与同步typed涵盖开场至60756同run；不机械重做原首三章专项或遍看未改动画。定向审阅`media-candidate05-natural/{first-random-tax21,tax-and-two-trades,real-sixth-hero-source}/review.mp4`三片，原986/700/941帧、58.57/44.72/56.07秒，原帧SHA逐项核。观看SHA依次`70f5f311aee0f741ab8a59ecadee42e57a0909d686838d27ca498239ae77d0c9`、`0f326593e480c467f97c27c160ed646013e50b5758c62115317a0fa317a25059`、`c767f4d4eec2926497b238b6b84ad4e0a1b1b969feee15d71cea246107f9a670`。每片scan两张时间轴，六atlas及txt均全读，无新增疑点需inspect：五人原入口/集结→三路map11两胜一负→结算/回村；税70原报告与实领、Return/重进、事件另手领、两次原铁匠交易；三次真实普通招募，两个重复碎片和第六次实际143获得页，然后实际部署六人。画面没有替换场景或拼接章节，细目由原typed账本确认。

138自费武器片`hero138-own-weapon/review.mp4`原351帧/23.82秒，SHA`38bc13ef8432ddcd6e7928de5a068789880527a077d142f801b87e0cbda71336`；scan一张atlas及txt已全读，可见原主城真实走向铁匠、原制造、英雄列表购买、获得装备及任务手领/自然奖励清理。钱包0→63+68→131→113支出后18由激活后完整重启typed、两实际事件逐人账与原交易收据证实，不从缩略文字猜资金。七张总atlas分两批阅读，各批≤8；目录`D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-c05-natural-{first-random-tax21,tax-and-two-trades,real-sixth-hero-source,hero138-own-weapon}/quick/`。未精查第二、第三随机战斗的每个打击帧；核心规则与资源hash相同且已按精确范围复用04专项，05两实际终局仍各自独立审计保存。没有完整帧升级或强制清理来掩盖异常。
