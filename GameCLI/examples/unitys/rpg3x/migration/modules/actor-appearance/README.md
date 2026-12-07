# 角色外观迁移

状态：self-tested（2026-12-07）。

来源：旧 programmer/code/Scripts/Game/Entity/XUnitEntity.lua:GetAvatar，Game/Fight/XFightLogic.lua:LoadAsyncActors，Game/Common/XShapeFactory.lua:CreateShape，Game/Fight/XUnitShape.lua:Attachments/SetAnimatorOverrideController/AddShadow。

当前职责：HeroEntity.GetAvatar → UnitAvatar → HomeDisplayWorld → ActorShapeFactory → XAvatarSystem → ActorShape → DisplayWorld。GamePlugin 安装 Avatar loader 并释放缓存；显示世界持有实例；缓存模板与实例共享的生成 Mesh 在最后持有者销毁时释放。

Unity运行证据：../../../runs/20261207-actor-appearance/unity-result.txt、avatar-result.txt、appearance.png。运行脚本均归档在同目录，不保留自动执行的 Editor 探针。导入闭包在 runs/20261207-avatar-resource-audit/extended-closure.json，导入脚本在 actor-appearance 运行记录，旧工程只读。

适配：骨架 root 的原 Renderer 中间层被移除（保留世界变换），使额外武器骨动画路径正确；持武器使用原 fight 动画分支；清旧事件避免执行 Lua 战斗效果；原材质转换 URP。默认10001和Cloth3换装已验；未覆盖全部装备、战斗血条和伤害效果。
