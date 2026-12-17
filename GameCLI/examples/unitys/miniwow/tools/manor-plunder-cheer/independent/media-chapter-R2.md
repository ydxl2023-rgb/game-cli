# 第 28 章 R2 独立审片 · 2026-12-17

**隔离辅助链祝福 2→29 可证。月影湖 103007 仍为两败一胜，62815 未通关。** 失败页底部强化建议首显瞬间有框无图，随后填充。不能签收换章、自然经济或完整视觉一致。

## 原片和核验范围

以 client/Library/GameCLI/Continuous/Plunder-R2Main/20261217-063753-d2e4f935 为根。recordings-000001/clip-000001/window-video/capture.mp4 的 SHA256 为 2e205df45e2980e1a17a9d8d4d9d125fbe5ee23b748e32743a084d257a4c0291。ffprobe 解码 4127 帧，逐项 PTS 与 video-timestamps.tsv 相同，二者文件摘要分别匹配 video-index.json 的 sha256 和 ptsSha256。0～171.927455 秒，最大间隔 0.069513，errors 空。逻辑 1080×1920，采集 422×752。analyze-video quick ui-motion 四张全片图和三段细查。下文画面时间为片内近似采样秒，动作时间取 actions.jsonl 的 result.utc 减 origin 1797489493.082356，回执与画面各自计时。

[候选 R2](../candidates/R2.json) SHA256 为 a336f383ad8e3f8d639c0084673422d1b520bcdb2f456a07c819fbeed6fbe371。source.json 指向 R1Main/20261217-061136-054e26c4/checkpoints/00006.json，实核 SHA256 为 2797ecb8a8903e1e00e8ce731331117b81d73adee759109d348f5806b7af00c5。核对 transactions.jsonl 所列 34 份检查点摘要均相符。未独立重建运行包。

## 祝福

- 0 登录，7.200 主城，11.068 OpenClick，11.600 庄园，12.449 AuraClick，12.441 仍见庄园，12.612 已见完整祝福页，13.806 左下节点出现亮圈，属性与材料数更新。15.603～62.496 多次稳定采样可见节点、属性、升级和返回。65.312 backBtn、65.706 LeaveClick，65.300 庄园、65.800 主城。未见底栏下漏出地图。
- 13.690～62.431 共 27 次 BlessClick，均有 down/up/click，00001～00028 的 manor.auraLevel 逐份为 2～29，之后六份仍为 29。70001 从 823539 到 818139，83038 减 6，83041、83044、83047、83056 各减 10，83116 减 8。另见 77101 从 9 到 5，未归因于祝福。aura-29.png 可见五个 5/5、右下 4/5，余料 2/2，金币 818139/200。未签每次特效、战斗属性公式或第 30 级引导。
- [庄园原件](../../manor-resource-system/ui/source.json) 的 AuraMainPage.n0 为 hub_bg_7，720×215，backBtn 位于左下。AuraAttrItem 名称 109×36、auto 3，数值始于 x109。末态长属性与百分比相邻但可分辨，当前画幅未见持久遮挡。其他高度与安全区未复测。

## 上阵、出发和失败返回

- 69.205 打开英雄，69.909 DeployClick，70.706 仍为列表，70.796～71.158 上阵位已有角色，下方已选卡有头像与勾。72.227 FastClick，73.178 CloseClick，73.200 主城。R1 上阵首显空位未在本次采样复现，不能排除更短闪帧。
- 75.187 开图、76.329 StageClick、76.758 SelectClick，76.400 地图、78.100 第七关高亮。78.724 GatherClick，78.900 主城场地，79.200 集结底板暂空，80.600 三队填入。81.179 DepartClick，81.200 门开启，85.901 人物接近门，86.500～87.000 圆形收黑，88.700 三路渐显，89.553 ContinueClick，89.885 对阵。
- 109.000、111.100、117.500 分别上、下、中路首领提示，各自血条下降。132.878 上路败，152.382 中路也败，160.183 下路胜。041-initial-fixed-settlement.json 为 103007、speed 2、三路 map_18、finished。161.532 总失败页有返回和再试，162.858 黑底载入，163.100 插图，164.084 主城，167.500 登录。actions.jsonl 最末派发为 ContinueClick，未签返回命中或再试。043～045 与 failure.json 对应 62815 战败停止。
- 细查 161.200～162.900 的 #04（约 161.532）底部建议已有六边框和文字，内部黑空，#05（约 161.642）图标出现，至 #15 仍在。[结算原件](../../battle-system/config/settlement-ui-source.json) 的 OverviewFailedTipsCom 包含底框与独立 86×92 图标。首显不同步可见，未见稳定空框。无同段原作录像可核首显容许时差，建议预载后复验首屏。未覆盖建议横滑、点击及胜利结算。
