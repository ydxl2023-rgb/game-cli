# final03 三人采样失败与旧档出生独立复核（R2）

范围：主14批已关闭08-three-diners、09-legacy-startup；候选SHA `35b02fefff630af21c380aa25824a3b8f765717c6417bf66b761bfb7977cde9b`。R2只读，无Unity/computer use，无产品、工具或用户档修改。

08原失败分类为测试采样窗口失效，不是丢失消费者绑定。原failure保留且不改scope passed=false；当时未执行Clear/重开及完整3/2/1/0，后续补证另审。

原trace：129在frame346付费、deadline639323168978006077；133在396、125在453付费，各真实本人−1238/77116−1/收入+1238，原10秒deadline未变。frame453起确有三人同时Dining，Cells461实读三真实身份/身体/倒计时。但连续读取Cells、Geometry及截图后，frame465的129已正常Complete；native读取frame467/UTC639323168997545027时，该deadline已过去1.953895秒，当前Dining仅125/133，页面恰绑定[133,125]，完全匹配当时业务。

该原生当前样本的Y排序101.822273→13.5777607与sibling0→1正确，真实root pivot(.5,.110000014)，body绝对scale.6、原384×409.5 Image，bar156×37.5（原104×25均匀1.5），均属本人原身体资源。没有用旧together三人状态要求晚时刻仍三绑定。UI几何为真实1080×2400，Room/Innkeeper/Counter三Spine active且未culled。

08录屏实际720×1600，完整2400比例，补足旧RT720×1280顶部截断的证据限制。scan2图+索引，inspect29.5–35秒1图。因三人重叠窗口/自然移除边界，分别取30.579及32.017秒两完整帧：前者三身体/本人10s、6s、1s各条完整，位置在原heroArea范围、无白块；后者129自然消失只余两人。原1080×2400截图154虽名为three，实际也是晚于首到期后的两人，不能拿文件名代替画面。三人当时不互相压住，不能从该静帧冒称已看见身体交叠遮挡；完整三人同帧native排序及非空Clear待补证。

09同步原MINIWOW_TOWN_READY外部只读回调frame100捕获：主英雄实际Actor1已初始化在RestPoint(-19.59,35.1613922,-5.33)，Idle/arrivals0，visit仍Dining；不再像旧验收从已在Exit的迟到首帧倒推出生位置。

真实已付费旧schema仅有innRestEndTicks639323080358186368，无inn或start字段；迁移按原4秒服务推导start639323080318186368，保留原deadline，未延时。该deadline在重启时已过，下一正常更新完成合法服务，不要求额外重新等待4秒。原heroGold499933、129/133个人钱包500000、food0/fish50、收入17、crafts1从旧源→出生→完成均保持，唯一legacy receipt `legacy-125-639323080358186368`，餐数0→1/主行动力100，出店真实Exit偏移显示、独立反馈最后清空，没有重收费或退款取消。

旧源原有全部items键值保持；最后新增83008×2是未变ExploreHornRules按旧到期horn时钟正常补给（frame102/原nextRefreshTicks推进），与餐费/恢复无关，不能声称全库存字典完全相同。同步marker在首次ShowVillage/LateUpdate之前，其瞬间Shape可见不构成问题；已过期服务立即结算，不冒签新鲜持续Dining时的隐藏动画。正常在途付费隐藏与deadline恢复另有有效自然/卸载证据。

09先scan1图+索引，再inspect15.5–19秒1图，实见Login进入Home与正常任务观察反馈；相机未在旅店，精确出生点取同步实际实体原件，不假称画面清晰拍到RestPoint。原始marker SHA `3de9c9716d8a7d6264d5bfece4143bcab3981761b0b948aed5ae3aae6853a37d`，旧源SHA `6f6d1e84fde28f2f2feea91ae83ce775fc27974774effaec205d8bae681436ed`。

两段481原文件逐大小/哈希核、475帧；共5聚合图、2有具体缺口的完整帧。独立审计`media-r2/audit-closed08-09.py`、`closed08-09-data-audit-r2.json`；`CLOSED08-09-INDEX-R2.json` SHA `0dce883f5c3991405d335540ee4107783623c1070a45ec9a2dc18a757888c00d`。

功能签09迁移原deadline/本人已付费经济保全及真实出生；08只签已实际发生三人付费/三→二正确投影，不签原中断后的必需项。过程/UI与代码边界如上，整系统和用户原档恢复仍由R统一验收。
