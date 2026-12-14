# 任务存档与旧档

任务键继续由 StorageKey.For 生成，实际为 task.taskcollectionentity.chapterid。经济继续由 home.homeentity.village 持有。未修改用户键名或清空用户进度。

- TaskCollectionSave 沿用 chapterId 和 tasks。旧收据的 progress、status、forgeBaseline、forgeCarry 直接恢复。旧档无打造基线时只给激活中的 ForgeAnyEquipment 用真实历史产量建立基线，并保留已有进度，历史件数不抵新目标。重复旧计数不倒扣。当前穿戴和上阵人数在进行中允许回落。
- 新字段 guideGroups 只保存实际完成的 NeedSave 组号，pendingDialogues 保存尚需呈现的完成事件任务号。旧档没有这两个字段时均为空，不从旧已领奖任务推造已读记录。只在新完成事件时排队。在村庄注册后，未确认事件重新等待配置延时并从组首播放；取消或失去页面不算完成。没有逐字游标续播。
- 非空奖励先在村庄的 Snapshot 候选上逐项处理，资源、英雄归属、碎片、待展示收据和任务 ID 在同一次 Commit 中写入。未接入的自动使用项拒绝整包，不会当普通物品入包。空奖励走任务自身状态。重复点击和重入分别由 Claimed 与 Claiming 拦截。
- 两个 PlayerPrefs 键没有跨键原子保证。先持久化任务完成，再提交村庄经济，最后保存任务领取和章界。若中断发生在村庄写入之后，OnRewardsRegistered 只对真实存在村庄收据且仍为 Completed 的任务走幂等确认，再推进章界，不重复展示普通资源。没有凭缺失数据补发历史奖励。未验证 OS 进程强杀、磁盘写失败、损坏 JSON 自动恢复。损坏记录保留原数据并报告异常，禁止重建空档掩盖问题。
- 测试使用既有 protect_current_user、verify_original 和原生 RestoreUser 载入完整自然输入。每次独立创建双镜像，完整原生命名空间和类型化内容的恢复结果在各运行目录 restoration.json，原始保护文件位置见同目录 protection.json。用户档不复制进交付目录。

最终承接规则仅在当前章包含 CapabilityRequiredTaskID、全章已领、直接后继已配置且传入 ID 在 CapabilityTaskIDs 时，复用已派任务实体。其他重复派发以及同章重复仍拒绝。代表任务仅在现有已支持链末端补派。正式转入后由章数组决定跟踪顺序。已验证未开放后继的原档路径，尚无自然第七章迁移证据。
