# 138旅店代表消费者：离线配置交接

2026-12-08。仅离线准备；R仍独占Unity。B没有运行CLI、Unity或Computer Use，没有修改正式Excel、Assets、已冻结输入或存档。工作区内二进制源表副本仅用于本次修改前保护。

## 最小变更及基线纠正

只在`config/propExploreDispatch.xlsx/ExploreDispatchHero`追加一行：

|ID|ActorID|ReturnX|ReturnY|ReturnZ|
|---:|---:|---:|---:|---:|
|138|12|−19.59|35.3|−5.33|

身份、ActorID和返回坐标直接取现`propRecruit.xlsx/RecruitHero[138]`的ActorID、EndX/Y/Z。现原生Actor12、Body和头像已有；A仅补地图已有身份字典的138映射。无需新建角色、钱包、恢复计时或探索规则。

已核实际源表：现有125/129/133三条身份，**ExploreDispatchSetting.MaxHeroes原值为6**；A已核native occupied/empty/markers也是原6槽。这两项都保持，身份字典由3项增为4项。此前把“3条已配身份”误作MaxHeroes/槽数的口径已由M纠正，此计划不采用错误的3上限。

不加139、不改MaxHeroes/InitialPower/原事件、鱼和金币、初始钱包、seed、地区、章节、等级或生产规则。这一新增是旅店容量3所需真实第四消费者和真实低金币案例的代表配置，不是完整探索交付，不宣称原服只有4名英雄。

原tbhero[138]为奥术科恩、InitStar1、Epic(value2)、HeadIcon=`ui://CharacterIcon/hero_head_20038`、BodyIcon=`ui://CharacterIcon/hero_20038`。现Recruit[138].InitialGold=0不变；已有正式头像`Common/Icons/hero_head_20038_native.png`、Body `BattleEntry/Images/hero_20038_body.png`可复用，A负责原map头像适配，不能用其他英雄头像代替。

## 唯一状态与合法输入

现`ExploreEntity.NeedsDispatchUpdate/AdvanceDispatches`按ExploreDispatchHero配置枚举，继续真实出发、地图执行、耗能、返回；Inn继续读取同一dispatch.stamina/staminaCapacity，个人支付沿heroGoldById[138]。新增行不直接写任何行动力或金币。首次实际创建138 dispatch沿现统一InitialPower=5机制；如输入已经存在138 dispatch则保持原值，不能删除重建或填满旧记录。

个人金币18的历史合法来源可核`tools/dungeon-tax-batch/acceptance/NATURAL-C05-LEDGER.json`：138初始0，经真实战利净额63+68=131，再本人柜台买武器付113，余18。该文件SHA及来源数字已记录contract；R仍须核本候选实际所用输入及收据，不因历史报告存在就向测试档补18。旅店11级首档价格为原17×130%取整22，18不足；等待必须因真实本人钱不足而发生。11级的未来资格如使用声明边界输入，应与金币真实来源分别标明，不能称已自然到区2。

## M执行计划与保护

`prepare.py`已运行，只输出本工作区contract、cli-plan、全表逐值baseline、原bytes导出baseline和原Excel二进制备份。正式源表SHA仍为`543a4eea29616379e48b99afdc7a79463c6a95197d6ba12b077ca53d0b554cf9`，与final01一致；没有源表写入。

`cli-plan.json`包含M待执行的完整参数数组：同一个`excel insert --sheet ExploreDispatchHero --header-row 2 --values-json <单行>`，先dry-run，再write；不改表头，不使用openpyxl保存源表，不手写C#或bytes。M必须等R交还后统一执行，保留两份原始结果和退出码；当前尚未执行。

原Excel备份`propExploreDispatch-before.xlsx`与`source-values-before.json`互证。`verify.py --source`在M写入后检查备份二进制SHA未变、全部旧表头/旧行/其他sheet逐值相同、目标仅追加第7行、MaxHeroes仍6。XLSX容器因插入行必然变更，其ZIP成员前后变化单列，不能用容器不相等误报旧值变化，也不能放宽真实旧值差异。

M通过正式e2cs后执行`verify.py --output client/Library/SceneConfigExport/output`，检查原125/129/133导出逐字段相同、只有138单行增加、其他48份正式bytes保持、ExploreDispatchHeroConfig生成类因schema未变应字节相同。也可对正式安装的`client/Assets/Data/Jsons/Excels`验证。若下一合批确有其他已授权配置变更，应以独立契约解释差异，不能默许忽略所有非目标输出。

已核正常town exporter调用的`tools/first-battle/fidelity/dispatch-source/verify.py`当前精确断言三身份及Actor数3，必须随本次批准增量更新，不能关闭校验。`dispatch-source-verifier.patch`是仅给M的未应用草稿：批准集合增138、Actor唯一数4、新138 Actor/Return对应Recruit源；仍保留MaxHeroes=原AreaMaxHeroNum=6、InitialPower5、原出口/传送点和三类事件/时长等全部既有检查，并明确配置代表人数不是原服全名单。B没有修改该正式验证器；M在R交还后合入、正式导表并纳入下一候选。

下一候选由M统一纳入本合同/CLI计划/prepare及verify，并记录源表保护和导出结果；原二进制备份和原始CLI属于本地证据，不冒充运行输入。R验证真实第四消费者容量等待/释放、138真实探索耗尽→回城→本人不足等待、身份对应和其他英雄不串；不修改生产状态为通过。规则、配置与地图身份扩展需同候选，不拼旧候选画面签收。
