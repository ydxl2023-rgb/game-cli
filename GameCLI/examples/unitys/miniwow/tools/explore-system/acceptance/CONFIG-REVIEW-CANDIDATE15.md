# Candidate15 配置静态子签精确复用

结论：candidate14 已独立完成的配置子签，可精确复用到 candidate15。本次独立核全部冻结文件及既签依赖身份，实际审阅唯一运行时增量的配置影响，没有重新全表逐行验收，也不把实现者的审计当独立签字。

审阅者 `/root/code_review15`，2026-12-10。未操作 Unity/CLI、导表、注册表、用户档、数据库或产品；仅保存本报告、代码报告与新的 Library 证据。

## 身份与逐字节复用

- candidate15 manifest：8099 项，SHA256 `1a9d3030f117417d768f1db3277a97f1418698f367330a30b03cac7a6c3e4711`。本人独立重算全部 live SHA 与长度，零差异；34 政策按 logicalSource 对比14并核当前源/冻结，全部相同。
- 保留14正式配置报告 SHA `e4d4588bf86f77d4531288437f9ace84af69cd0767c3deedec8516ab83ecc8b5`；14独立原始 `config-review-candidate14-r01/exact-reuse-audit.json` SHA `1b73dce15a10b9f8658114a56fd806cad49f25af24965f4bb9cd2d8233fd0e57`。13正式配置报告 SHA仍 `fb64201375059fa9d8ba061a981194d1a3f4016983a2cc14fc2e8366e10230eb`。
- 14审计的485已消费依赖现 SHA 逐项保持；9项外部依赖及其历史原字节副本逐项一致。包含原 CommonText/Language 的两本旧Excel与两份旧正式bytes，未以最新输出取代旧保护。
- 212资源逐项核内容SHA、metaSHA和GUID，全部保持14身份；原194必需项加额外18项的口径不变。正式Excel/导出/生成Config共233项、Native/材质/Metadata等6702项、VM源114项均逐路径相对14零差；各组有重叠，不能相加当独立总数。

## 本次精确6项增量

|路径/类别|配置影响|
|---|---|
|HomeGraveyardWorldView.cs|唯一运行时修改：local点写AP改为父Rect世界平面点写transform.position；不改规则、配置查询、HP、时钟、经济、收据或存档。逆差分精确重建14原SHA，短25bytes、CRLF保持。|
|UIHeroBehaviorBubble.cs、UIMountCom.cs、UIUtils.cs|既有只读反编译原来源显式纳冻结，三份均与既有code-index的SHA相同。实际读原泡/原挂点与GetUIPos，只新增来源身份，不新增运行时配置消费者。|
|graveyard/MECHANISMS.md|说明 D15 坐标错位、原方法和FGUI→UGUI必要适配，明确新候选动态待验。|
|freeze_candidate.py|把上述三份原来源加入冻结输入；本人未执行、修改冻结工具。|

没有Excel、正式bytes、生成Config、原始表、原生场景/prefab、Sprite、材质、Shader、Metadata或VM改动。新增来源不是新建原机制，也不表示原作服务端规则已经恢复。原投影与实际Unity重载审阅见同候选代码报告。

## 保持有效的已签配置范围

以下来自13实际全核并在14按字节精确复用，本轮仅重绑相同依赖，不声称新做完整原表审阅：

|原已签范围|15复用边界|
|---|---|
|4 stage、20 area、19条原关卡门槛|双门槛、Boss集合、说明引用与地区资源保持。|
|193独立等级、80固定事件|当前成本/下一行奖励、五品质权重、真实80→91链与四类原duration保持；采集各1、区域6～20重复第6档材料的批准差异保持。|
|223发现、20怪物/20攻击播放|20/34/48/61/60品质条目保持；只有def1/2支持，其余221 Unsupported，未新增掉落、币、经验或ExploreProgress领奖。|
|圣所十级与号角|10～19容量、原cost/condition、10秒免费恢复100%当前实际最大HP、玩家70001×81加速；号角100钻/每日10/上限20/3600秒恢复1均保持。|
|旧文案/当前文案|旧906 CommonText与1857 Language的逐稳定ID全列保真证明仍有效；当前907/1858，仅新增“复活耗时（秒）”，外语列空；旧935是末行号，不当935条业务记录。caption92130303不变。|
|原yield与资源|原21行ID0～20同SHA；111/166/218不被解释为单次掉落，未增加消费者；212资源原集合及meta/GUID保持。|

六本源Excel/19表、2505业务记录、19295字段的全表工作发生于13，本轮没有重复解析并逐列跑一遍。上述静态数据身份不能签自然101012、自然20区解锁、自然高等级服务或全部原作业务。

## 新证据与不签范围

新 Library 目录 `client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate15-r01/`：`audit.json` 保存8099逐文件、485依赖、9外部原副本、212资源meta/GUID、233/6702/114原组路径与零差结果；`summary.json`、独立逆差分和原来源交叉索引另存。不修改14/13原报告或历史证据。

实际CLR/程序集、原过程和UI像素、真实支付/恢复/移动/防重/持久化、容量运行边界、最终合法完整链与当前用户原档精确恢复不由此配置子签署。最新保护20261210-072733Z-current-user-protected的运行恢复由独占R单独判断，本人不在R切换输入期间读取注册表比较。静态复用不完成MW-066/MW-041，也不改变MW-032历史。
