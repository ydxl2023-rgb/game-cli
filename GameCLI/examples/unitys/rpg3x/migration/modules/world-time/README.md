# Home 世界时间

状态：self-tested。用户明确游戏一天以现实分钟配置；不使用操作系统日期、DateTime.Now或Unity时间作为Battle内部输入。

配置源：config/propConst.xlsx，Const表，ID=CONST_HOME_RUNTIME，Value JSON：

- realMinutesPerDay: 8（现实8分钟=游戏24小时；正常运行时1现实秒=3游戏分钟）
- daysPerMonth: 3（12个月，春夏秋冬各3个月；简化日历，无闰年）
- startSeason 为 Autumn。可选 Spring、Summer、Autumn、Winter，分别从 1、4、7、10 月开始。仅新档使用，已有检查点按原值恢复，包括零值。
- startHour 为 6，当前新档从第 1 年 7 月 1 日 06:00 开始。
- dayStartHour: 6
- duskStartHour: 18
- nightStartHour: 20

改表后通过正式e2cs导出并同步ConstConfig.bytes，重新进入Home生效。不要修改Battle帧长或技能时间来改变日历速度。

WorldClock位于Battle，接收f64物理秒步长，保留累计elapsedSeconds，从累计值推导分钟，避免每帧取整丢失时间。WorldTime是不可变年月日时分、季节、昼夜快照。minuteChanged按顺序通知每个跨越的分钟，未来可在小时/日期/季节/phase变化时驱动事件。HomeVirtualWorld拥有时钟，通过RenderCommand.WorldTime发往DisplayWorld。UIWorldTime只显示快照，不计时、不决定玩法。

Home的0.25秒额外截断已移除，固定步进使用传入的完整应用帧时长。暂停逻辑世界不会更新时钟。当前使用框架正常游戏Update时钟：Unity全局暂停/TimeScale与后台暂停仍遵循应用行为；不把离线时长或系统时间补入模拟。参数表示正常运行速度的现实分钟，非外部UTC时钟。

没有新增SQL协议或存储表。每次新建Home从初始日期开始。WorldClock构造可传elapsedSeconds检查点，需原样保存Raw以保留定点余数；后续由LocalServer持久化，不在UI或GamePlugin自行写文件。本次不改灯光、天气、不生成怪物。

UIWorldTime为独立可复用HUD，UnityCLI ugui dry-run/正式生成、widget-metadata校验/绑定，使用原字体和安全区，不覆盖现有UIHome。生成器要求非空资源清单，清单引用已有摇杆图且界面本身只用Text，没有新增美术。

验证：18项纯逻辑测试覆盖8/16分钟换算、日月年与四季边界、昼夜切换、跨分钟顺序、30Hz、检查点余数和非法配置。Unity真实登录确认表配置8分钟、HUD本地化、正常物理速度、帧快照一致、Pause/Run和退出释放PASS ALL。原弹道核心回归通过。证据runs/20261209-world-clock，配置导表证据runs/20261209-world-time。未执行Player构建。

## 昼夜光照

HomeDaylight是HomeDisplayWorld持有的纯表现对象，消费相同WorldTime快照，使用Unity浮点插值，不改变逻辑时钟、技能或怪物行为。白天还原原Sun强度/色彩及环境光；日出后1游戏小时内渐亮，黄昏从duskStartHour平滑转暖并减弱，nightStartHour进入冷色月光。夜间保留28%原方向光强度及最低环境光，保证轮廓可见。相位边界沿用CONST_HOME_RUNTIME。

只修改加载中的Home场景方向光、RenderSettings ambient/reflection和私有天空材质曝光。原共享天空材质不写入，关闭时恢复捕获值并销毁克隆，场景及材质资产未改写。适用当前Home独占活动场景的生命周期。

Unity实际登录后通过逻辑时钟依次驱动正午、黄昏、夜晚、次晨，验证光照强度/冷暖色、次晨恢复、暂停不漂移和退出释放；截图与测试探针在runs/20261209-daylight。未执行Player构建。

## 太阳移动与阴影

HomeDaylight根据同一逻辑分钟快照旋转原Sun。白昼方位移动180度，高度从12度升至72度再下降；最高点为白昼区间中点（当前06:00至20:00配置对应13:00）。夜间复用同一盏灯模拟月光，最高47度，阴影强度降低至原值45%。昼夜边界方向连续，表现层平滑插值，关闭恢复原朝向及阴影强度。不增加灯光，不修改阴影分辨率、距离或级联。

真实Unity清晨、午间、黄昏、夜间、次晨及暂停/退出验证PASS ALL，截图可见投影方向变化。静止/移动各两轮120帧采样，光照更新CPU中位数分别约0.010–0.011ms与0.012–0.013ms；这是当前实现内部对比，非旧版本完整基准。Editor GPU计时波动大，不能据此量化GPU增幅，未执行Player性能测试。证据及归档探针：runs/20261209-sun-motion。


后续状态（2026-12-09）：世界事件模块已接入SQL时间检查点恢复，正常Home重进不再重置日历；具体保存频率、异常退出与未保存战斗状态的边界见相邻world-events说明。前文“没有SQL存档”仅描述时间系统初始切片。

## 2026-12-10 最新约定：固定太阳

用户改用角色圆形脚底阴影，并固定太阳方向。上方“太阳移动与阴影”记录为历史实现；当前HomeDaylight不再随时间旋转光源，仅保留光照强度、颜色、环境与天空的昼夜变化。详见modules/foot-shadow。
