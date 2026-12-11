# 旅店高等级地区条件展示契约（待M集成）

2026-12-08，早期R独占运行期间仅准备tools草案。没有改Assets、Excel、已冻结配置contract/collect或导出数据，没有操作Unity。M在R交还后执行合并、正式导表、代码集成和影响复验。

## 已核实际依据

原`Zombie/PlayerProxy.cs:GetConditionDesc`第712行，MapId分支用`UIUtils.Language(TbBattleArea.Data(condition.Value).Name)`，返回完整“到达{地区名}”。它与第688行`IsMeetCondition(MapId)`调用`LevelProxy.IsAreaUnlocked`是不同职责；后者只读`allUnlockedArea?.Contains(areaID) ?? false`。能显示地区名不证明地区已解锁，也不能由当前选中区域推断解锁。

目标`Assets/Scripts/Common/ConsumablePagePresentation.cs:InvalidateUpgrade`目前对非GuildLevel都读`taskConfig[requirement.Value]`；旅店50→51的MapId=6会把区域6当任务ID。现`BuildingEntity.GetUpgradeRequirement`已识别MapId，唯一未来地区输入缺失时返回未满足，这一锁定行为应保留。

已实际读取现正式`propExplore.xlsx`及Explore生成字段：ExploreJourney、ExploreRandomEvent、ExploreLevel、ExploreHornSetting没有可复用的地区NameTextID/地区名称表；现CommonText部分文字是“地区名+关卡通关”的整句，不能截取或误作地区名。无需借此新建完整Explore地区表/解锁集合。

## 最小源表和生成契约

在`propHomeBuilding.xlsx/HomeBuildingCondition`追加`DescriptionTextID:int`，默认0，现原5列及所有ID/OwnerKind/OwnerID/Type/Value保持。只给旅店15条MapId条件填写该字段；它是展示引用，不参与解锁求值。正式e2cs生成Config.HomeBuildingCondition.DescriptionTextID，禁止手改生成类或bytes。

`propCommonText.xlsx`追加15条完整句式，以原`tbbattlearea.Name`为唯一地区名字依据，NumID30531..30545，别名`TEXT_BUILDING_AREA_REQUIREMENT_6`..`_20`。当前已核这些NumID无占用；脚本每次重查，冲突会失败而不覆盖。普通语言表照常由正式导表提取，不手写生成语言表。

|旅店目标等级|条件ID|原地区ID|完整语言文本|
|---:|---:|---:|---|
|51|600170511|6|到达灰烬矿脊|
|61|600170611|7|到达风暴海岸|
|71|600170711|8|到达赤沙荒原|
|81|600170811|9|到达冰霜高地|
|91|600170911|10|到达巨魔台地|
|101|600171011|11|到达月影废墟|
|111|600171111|12|到达断矛峡谷|
|121|600171211|13|到达黑铁堡垒|
|131|600171311|14|到达迷雾群岛|
|141|600171411|15|到达龙骨荒丘|
|151|600171511|16|到达风暴尖塔|
|161|600171611|17|到达熔火裂谷|
|171|600171711|18|到达永夜冰原|
|181|600171811|19|到达星陨荒庭|
|191|600171911|20|到达世界之门|

M的最小UI代码接入是在现GuildLevel分支之前显式识别MapId，使用`CommonText.Get(requirement.DescriptionTextID)`，不再查询taskConfig、拼中文或显示裸区域ID；GuildLevel和ChapterTask继续原各自来源。相关配置验证必须要求旅店所有MapId.DescriptionTextID>0且可解析，不能用0/空文本悄悄吞掉配置缺口。后续其他系统/条件类型由其自身有意义的展示引用消费，不能再把任意非Guild条件当Task。

`BuildingEntity`仍只消费未来Explore唯一unlockedAreas接口；现未实现其地区来源时保持null→locked。这里不新增存档字段、不把高等级测试夹具写成已自然到达、不变升级资格、成本、任务或等级状态。“前往”仍走原配置的引导链，未交付的后续地区入口不能伪造跳转成功。

## M执行及验证

本目录`prepare_merge.py`默认只读源表和原资料，写本目录的contract/planned-actions（30项：15描述引用+15语言行），没有源表修改。它只读复用既有CLI写入/严格值保护助手，不改早期R冻结的`configuration/contract.json`或`collect_contract.py`。

R交还后由M执行`python -X utf8 tools/inn-system/condition-description/prepare_merge.py --apply`。schema只在原XLSX的HomeBuildingCondition三个表头行追加F1/F2/F3并更新dimension，保留其余cell原内容，避免之前openpyxl保存把空字符串归一为空单元；所有业务数据修改仍用正式UnityCLI逐项dry-run/write。独立目录保存本轮两源表备份、全值baseline、每笔原始CLI、schema前后SHA和严格保护结果。

随后M正式e2cs导表/安装，修改上述消费分支，再运行`prepare_merge.py --verify-output client/Library/SceneConfigExport/output`：核15条Owner/Type/原Value均未变、DescriptionTextID及完整语言名正确解析。静态/数据通过不等于UI已可见。

影响复验应覆盖50/60/190级页面显示下一地区条件，51级当前服务六档不受条件展示改变，已在200级时正常满级且不错误索引201；缺唯一地区解锁来源仍不升级、不扣费、不抛taskConfig区域键异常。至少一个高等级声明输入真实打开页面和射线；注明未来地区只是边界夹具，原自然进度未被授予。无需重跑未受影响的早期主/非主自然链和176项原配置修改。

当前只有tools-only计划和语法检查，尚未执行--apply/导表/编译/Play。精确原方法与配置SHA在本目录contract.json。
