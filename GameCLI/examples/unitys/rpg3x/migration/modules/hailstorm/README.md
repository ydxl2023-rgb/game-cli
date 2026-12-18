# 三维冰雨与救火任务

## 产品规则

以 ParticleFX Studio Hailstorm 的冰雹、雨痕和冷雾为视觉参考，用 Unity 世界空间粒子与八面体 Mesh 重建，不下载其二维整图作为三维效果。法师技能16001「冰雨」，必须法杖形态；三个灾害火源依次为医院2、旅店1、商店3。永久营火和铁匠炉火不参与任务。

## 配置与运行

- Skill.CastCondition：所有技能均有条件字段，本次已有技能明确为Any，冰雨为Staff；逻辑解析为SkillCastCondition。主角/怪物的选技与执行都检查，force也不能绕过主角武器条件。
- Skill.EnvironmentEffect：kind=Extinguish，radius=4，duration=3，range=12，effectPath为三维冰雨prefab。普通技能为空。
- 独立逻辑时间线在3秒触发Hit；不沿用原法杖火球打击和特效帧。仅范围覆盖当前任务火源才产生灭火结果；移动、换武器或死亡中断则不完成。重复施法失败不能改动正在执行的区域。
- HomeVirtualWorld产生开始/结束表现通知和灭火业务结果，HomeWorld桥接展示及已有TaskInteract RPC。粒子无碰撞业务，不读Animator事件决定成功。
- 环境技能属于永久学习数据，武器预览切换不会丢失；快捷键0向鼠标指向的地面点位施放当前环境技能，超出距离拒绝施放；不自动锁定建筑或角色。任务按钮提供明确的切换法杖、向建筑施法两步。
- 村长初始技能由 propConst 的 CONST_INITIAL_HERO_SKILLS 配置。登录时补齐缺少的技能，不覆盖已有等级。旧学习任务 59001 保留在表中，第 0 章从 59024 收取求助信开始。先救援加伦，再扑灭医院火灾。旅店和商店分别在后续任务激活时起火。
- 本地SQL验证技能持有情况、当前任务、目标、位置与施法时长；任务提交原子保存、重试幂等。未改变本地会话信任边界，未来远程服务器需消费权威战斗结果而非信任客户端施法报告。
- 新任务登录时补入；旧档已解锁设施对应灭火任务跳过，不重置已有英雄、资源、任务、设施。

## 表现与资源

Assets/Data/Effects/Hailstorm：5个空间发射器，Mesh冰雹、雨痕、地面碎冰、冷雾与空中薄雾；不新增实时灯光、阴影或物理碰撞。DisasterFire单独循环实例，渐减发射率；暂停跟随世界，关闭释放。图标复用工程已有snowflake_01纹理，导入Sprite。

切换武器时HomeCamera保留原跟随基准，避免教学过程中镜头跳回初始村庄位置。

生成脚本：tools/facility-repair/HailstormSetup.cs；运行探针：HailstormProbe.cs。均归档在Assets之外，按需经Editor运行，不作为发布业务脚本。

## 验证

证据：runs/20261211-hailstorm；配置只读核对：runs/20261211-hail-config/final-validation.json。
隔离SQL测试已覆盖学习持久化、非Staff拒绝且不扣冷却、三秒逻辑事件、中断/范围外不灭火、三处实际导航及切法杖施法、任务SQL保存、重登仍进入62001。截图确认空间冰雹与火源，修复换装相机后保持施法区域可见。最终追加检查见result.txt。未做Player构建或GPU性能实测，用户正式存档未清空。

## 手动点位引导（最新约定）

冰雨16001配置AutoCast=false、CastMode=Channel、TargetMode=Point。普通旧技能保持true/Instant/Actor。AI选技和执行均过滤手动点位技能，避免Target=0被当作自身技能反复释放。

原作火雨14006使用Magic1循环动画（MagicWand/Boy01@Magic1，loopTime=1）；冰雨沿用该动作，逻辑自行推进3秒引导。引导时停止导航与自动选技；移动输入先中断引导再移动，粒子停止发射，未完成不灭火。重复请求不重启当前引导。

HomeWorld.RequestSkillAtPoint(skillId, point)接收固定世界坐标；当前接入环境效果技能。数字键按鼠标地面投影传点，救火按钮明确传入建筑火源中心；通用施法入口不查询任务来替换落点。逻辑保存施法点，范围结果由逻辑帧决定，不需要固定敌人或建筑目标。


## 2026-12-14 自动施放导出修正

AutoCast源配置改为int（1允许自动、0手动），运行时仍为bool。原因是当前e2cs对标量bool字段漏赋值，不能据Excel中的true认定正式bytes正确。54个旧技能=1、冰雨=0已逐行核验；当前正式存档副本中的三个怪物在重登后均恢复技能施放，打击帧和建筑扣血验证通过。此条覆盖前文AutoCast表字段为bool的描述。
