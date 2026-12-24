# 首次出征

参考 prebattle-reference/early-task-plan.md 的 60111。当前版本把首战落在 Home 村外，没有单独的霍尔山地图与选关页。任务 59012 → 62004 → 59013 → 59015 → 59016 → 62005。任务按钮通过原 TaskSystem.OnAction、HomeWorld.GuideTask 导航到狮鹫。点击出征后使用现有设施按钮预制选择队员。白字为留守，深色文字为出战。已使用炸鱼的任务回执作为补给条件，不再扣库存。

狮鹫驿站采用 UnlockFacility。村长靠近后点圆形按钮或任务栏解锁，消耗 5 金币并自动领取 10 金币奖励。驯兽师到岗后吹响狮鹫哨，招募快枪托比，随后在驿站打开出征编队。旧存档如已交费但尚未领取，直接领任务奖励，不重复扣费。

## 配置与职责

- propTask 的 Expedition 使用 facilityId、supplyTaskId、partySize、groupId。当前选择五名已部署的健康英雄，主角另计。配置表中一波三名敌人。出战名单使用英雄实例 ID。
- HomeVirtualWorld 在可达的村外出生点生成临时敌人，与普通村庄敌友关系分开。固定帧更新后检查主角死亡和剩余敌人数。出征角色回到原位附近，恢复出发时的生命和法力。村内时间继续，未同行英雄留守。临时战斗不进入入侵存档，中途退出需重新出征。
- HomeDisplayWorld 复用设施按钮呈现编队和撤退。HomeWorld 只在胜利后通过 TaskInteractRequested 报告。DataBaseService.InteractTask 沿用原任务事务，校验顺序、补给、设施、出发位置、唯一队员及敌人数，发放 10 金币。当前本地模式信任客户端战果，不含服务端战斗重演。

## 验收

tools/facility-repair/ExpeditionProbe.cs 使用上阶段 combat-seed.sqlite3 副本。临时导入 Assets/Editor，Edit Mode 写 Library/ExpeditionProbe.request 为 setup，App 进入 Play 后写 verify。测试拒绝零击杀和重复成员，验证替换队员、抵达、撤退、注入主角生命为零、真实击杀、奖励幂等和重登。结果与截图在 runs/20261214-expedition。测试结束后通过 AssetDatabase 删除临时探针。未执行 Player 构建。
