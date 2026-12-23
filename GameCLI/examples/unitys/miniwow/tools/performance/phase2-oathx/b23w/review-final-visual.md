# 最终录像独立复核 · TA 与 YV

**YV 的滚动、六类筛选和返回登录在本轮采样中未复现旧版 VB 的头像消失或天空空场。** 稳定画面及操作反馈通过抽样核对。此前问题发生的特定游戏帧未全部录到，不能据此保证每帧无闪烁。首次进页仍有短暂空卡、空台座及旅店食材图标重复。二次登录仅日志通过。

## 返修重点

|场景|TA 对照|YV 候选|判断|
|---|---|---|---|
|英雄列表初开|311、312 号空卡，313 号已齐|310、311 号空卡，312 号已齐|先显示文字与数值，再补头像。首个空样本至首个完整样本约 93 / 92 ms，两组均有|
|英雄转布阵|337 号已显示上阵角色|337 号已显示下方卡片，上方为空台座，338 号角色齐|YV 约 33.664→33.745 s，后续角色姿态有变化，旧 VA 也曾录到空台座|
|滚动与筛选|下滚、上滚、六次筛选均能切换|下滚至后排再回前排，六次切换高亮及列表同步变化，未见旧 VB 中仅剩勾、星或职业图标的样本|下滚、上滚首采距动作各 4 个游戏帧，六次筛选首采依次晚 3、3、2、2、2、2 帧。未覆盖旧异常的命令当帧|
|旅店|499 号首个旅店样本已有六种图标|497 号 47.017 s 底部六格均显示相同浅色鱼，498 号 47.077 s 已分为六种食材|YV 存在一次可见的重复图标，后续未见持续错图。两组无同一曝光时点，无法确定引入版本|
|返回登录|第 4440 帧下令，883 号第 4443 帧已有登录页|880 号主城，881 号第 4555 帧在命令当帧隐去主城界面，人物建筑仍完整，882 号第 4559 帧已见登录入口|未见仅有天空和地平线的样本。旧 VB 异常在命令后第 3 帧，YV 从当帧跳至第 4 帧，缺少第 4558 帧|

截图按行自左向右。英雄、布阵、旅店各一行，见 [TA](raw/visual-final/finalcontrol/hero.jpg) 与 [YV](raw/visual-final/finalvideo/hero.jpg)。另见滚动 [TA](raw/visual-final/finalcontrol/scroll.jpg) / [YV](raw/visual-final/finalvideo/scroll.jpg)，筛选 [TA](raw/visual-final/finalcontrol/filter.jpg) / [YV](raw/visual-final/finalvideo/filter.jpg)，返回登录 [TA](raw/visual-final/finalcontrol/logout.jpg) / [YV](raw/visual-final/finalvideo/logout.jpg)。旧异常与样本编号见 [首轮审片](visual-game.md)。

YV 第 21 步布阵可见时，缓存中有 23 个含 illus_hero 的地址，第 42 步关闭后为 0。登录模板实例标识 7756 在第 42、45、47、54 步的引用依次为 1、2、2、1。这与布阵按页持图和登录模板保留一份预热的实现相符。清点结果不能替代缺失帧的图像。

## 首次登录与其他动态

- [TA 操作反馈](raw/visual-final/finalcontrol/feedback.jpg)与 [YV 操作反馈](raw/visual-final/finalvideo/feedback.jpg)首张均为完整登录背景、角标与入口。第 37→38 号采样间隔分别为 1.599、1.603 s，随后可见准备提示。第 53 号首次录到主城，接着叠加导航与签到。YV 第 56 号签到部分奖励图尚未出现，57 号补齐。TA 第 56 号已齐，旧 VA 也曾出现延迟。YV 首次进入出现首充淡入、角色与武器高光以及按钮显示，关闭后恢复主城。TA 的 CloseClick 在第二次进入时才出现。
- 左移后可见主城取景变化，停止后转入英雄。两版布阵下滚、上滚均有连续位移。Tank、Captain、Ranger、Mage、Healer、All 六次反馈均为 True。关闭布阵后可见主城，随后可进入旅店和医院。医院右侧锅内紫色气泡周期性上浮和消散，见 [TA](raw/visual-final/finalcontrol/hospital.jpg) 与 [YV](raw/visual-final/finalvideo/hospital.jpg)。
- 约 71 s 打开村庄收入，可见税率与领取按钮，关闭后回城。约 74 s 进入章节任务，显示第 113 章三项任务、奖励及第 114 章标题，再关闭回城。未执行领取，不能由画面推断收据或落盘。第 44 步两版 Login 检查通过。
- 录制止于第 46 步。第 48 步再次登录约在 152 s，第 53 步约 166 s 两版 Home 均为 True。YV 第 42、54 步均为 155 键 155 引用，pending 为 0。重登动画、二次签到和主城恢复画面未录入，不做视觉签署。

## 范围与证据

原片为 C:/MWB23w/finalcontrol/game.mp4 与 C:/MWB23w/finalvideo/game.mp4。各自 verified.json 就绪后才读取，分别对应 TA、YV 和第 113 章 cinema 路线。原片与日志 SHA-256 见 [TA](raw/visual-final/finalcontrol/hashes.csv) / [YV](raw/visual-final/finalvideo/hashes.csv)。按 analyze-video 的 deep、ui-motion 流程分别 scan 全片，检查三张时间轴后对英雄、旅店、返回登录做 inspect，再按原序号聚合前后画面。截图旁同名 txt 对应零基序号、真实秒、游戏帧和步骤。动作偏移另见 [TA](raw/visual-final/finalcontrol/actions.csv) 和 [YV](raw/visual-final/finalvideo/actions.csv)。

两段各 1014 个解码样本，1080×1920、固定 12 FPS。按 pts.tsv 覆盖 TA 4.007–89.941 s、YV 4.009–89.992 s，约前 4 秒及之后至退出均未覆盖。全片缩小采样亮度未见整屏纯黑白，不能排除采样间的瞬态。关键动作的 Unity 焦点 TA 为 True、YV 为 False，首次首充弹窗与第 13 步缓存也不同，分别为 19 键 26 引用和 10 键 10 引用。这里只核对画面阶段，不能配对计算性能收益。若需确认旧缺图与空场精确消失，需针对动作当帧和随后若干游戏帧保留连续证据。

## 补片复核 FY 对 FA

[rapidY](raw/visual-final/rapidY/actions.csv) 与 [rapidA](raw/visual-final/rapidA/actions.csv) 分别来自 C:/MWB23w/rapidY 和 rapidA 的 game.mp4。按上述流程对两片各查三张时间轴及筛选、旅店、返回三个 inspect 窗口。固定 60 FPS、1080×1920，Y 的 4778 帧覆盖 4.004–89.124 s，A 的 4979 帧覆盖 4.014–89.270 s。两片 pts.tsv 内游戏帧号连续，编码时间不等于实际耗时。均匀截图不能锁定命令当帧，故依据 actions.csv 与 pts.tsv 另做连续帧拼图。下列序号均从零起，图旁同名 txt 可回查原值。

- 两端英雄首显均 5 帧缺卡图，Y 1375–1379、A 1522–1526。布阵均有 3 帧空台，Y 1504–1506、A 1649–1651。见两侧 hero2.jpg、hero.jpg。
- 六次滚动逐次查当帧至 +3，两轮六选项逐次查当帧及 +1。两侧可见卡图、星级和选中反馈，未复现先前筛选漏图。见 [Y 滚动](raw/visual-final/rapidY/scroll.jpg)、[A 滚动](raw/visual-final/rapidA/scroll.jpg)、[Y 筛选](raw/visual-final/rapidY/filter.jpg)、[A 筛选](raw/visual-final/rapidA/filter.jpg)。
- **旅店有短暂差异**。[A](raw/visual-final/rapidA/inn.jpg) 3182–3183 数字上方留空，[Y](raw/visual-final/rapidY/inn.jpg) 3011–3012 六格同鱼。两侧从命令 +7 开始图标正确。Y 同鱼可见约 22 ms，未满足首显完全一致。
- [Y](raw/visual-final/rapidY/logout.jpg) 3247 与 [A](raw/visual-final/rapidA/logout.jpg) 3420 当帧都是无 HUD 城镇，+1 至 +8 均为登录页，包含 +3。旧空场未复现。另有卡顿风险，frames.bin 中命令后的首个帧间隔 FY 620.61 ms、FA 41.18 ms，前次 YV 47.07 ms、TA 31.61 ms。单次尖峰需要保留，不足以推断原因。
- 重登后 Y 3824、A 4027 出现城镇，HUD 逐渐恢复，步骤 56 均到 Home。见两侧 login.jpg、relog.jpg。首充弹窗 Y 在首登、A 在重登，第 13 步缓存分别 10 键 10 引用和 19 键 26 引用。只能对照画面，不用于性能配对。录制前约 4 秒、退出、非重点帧及物理点击均未逐帧验收。

## 终版 G6 补丁与 FG 录像复核

对照 [Y 源码](raw/Y-base/MetadataSyncFactory.cs) 和 [G6 输入](raw/G6-inputs.json)，709 项输入仅 MetadataSyncFactory.cs 与三个编译输出散列改变。项目源与 G6 源散列均为 5f4ca54b…，G6、FG 的 Oathx.Widget.dll 同为 157854f2…。变动限于新建绑定、由同步器管理显隐的 Image 首次收到非空路径时清除 prefab 预览，随后沿用已有隐藏和异步赋图。已绑定换图、直接 Sprite 与 RawImage 不走该分支。首个请求失败时会保持隐藏，未覆盖每个业务图片的失败外观。development 维护端原有显隐策略不同，保留预览。[两侧各 34 项绑定测试](raw/gwidget.log) 均通过，首绑断言分别覆盖各侧约定。

[rapidG](raw/visual-final/rapidG/actions.csv) 原片 C:/MWB23w/rapidG/game.mp4，[SHA-256](raw/visual-final/rapidG/hashes.csv)。1080×1920、60 FPS，4932 个连续游戏帧覆盖 4.006–89.410 s。scan 三张时间轴，inspect 签到、筛选、旅店、返回，再按 pts.tsv 逐帧检查重点窗口。图旁 txt 为对应索引。

- [旅店](raw/visual-final/rapidG/inn.jpg) 3134–3135 数量上方空白，3136 第一格显示正确鱼，3137 起全齐。六格同鱼已消失。全齐在命令 +8，比 A 的 +7 晚一帧，仍有逐项到图的短暂差异。
- [签到](raw/visual-final/rapidG/sign.jpg) 263–264 未到图，265 奖励齐，和 [A](raw/visual-final/rapidA/sign.jpg) 的 250–252 相同阶段。[关闭](raw/visual-final/rapidG/signoff.jpg) 859 回主城。
- [英雄](raw/visual-final/rapidG/hero2.jpg) 1473–1477 五帧缺图，[布阵](raw/visual-final/rapidG/hero.jpg) 1601–1603 三帧空台，与 A 相同。[滚动](raw/visual-final/rapidG/scroll.jpg) 六次当帧至 +3、[筛选](raw/visual-final/rapidG/filter.jpg) 十二次当帧到 +1 未见缺图。
- [返回](raw/visual-final/rapidG/logout.jpg) 3369 城镇无 HUD，3370–3377 已是登录。frames.bin 步骤 46 首帧也是本步最大值 31.32 ms。FY 单次尖峰本轮未复现，不能据此认定消除。[重登](raw/visual-final/rapidG/relog.jpg) 3981 出现城镇，[步骤 56](raw/visual-final/rapidG/login.jpg) 已回 Home。首充仍在首登，第 13 步缓存 10 键 10 引用，与 FA 条件不同。该片不能替代 G6 长测或性能复配。
