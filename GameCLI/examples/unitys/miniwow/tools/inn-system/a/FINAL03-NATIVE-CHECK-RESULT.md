# final03 原生保存后A只读核对

结果：119/119项通过。M实际保存成功后，A仅离线读取正式已保存prefab、源码、元数据及原始作者结果；没有Unity、CLI bridge、正式输入或用户档操作。此为静态/保存内容核对，不代签动态UI、业务链、Console或完整系统。

原始结果`client/Library/GameCLI/InnSystem/final03-a-readonly01/checks.json`；汇总及原始文件SHA为同目录`post-native-summary.json`。未使用--bridge，两个资产检查前后SHA一致。

## 1507保存对象与引用保全

使用事先捕获且匹配final02的BASELINE-FINAL02.json。UIBattleEntry保存对象前后都是1507；仅从唯一BattleMapRosterView剔除原六字段modelIds/portraits/rawPortraits/portraitQualities/backings/portraitBackings，其余所有保存对象、字段和引用语义摘要完全相同，差异fileID列表为空。没有扩大允许集或重新捕获before。

另逐项验证新增backings六条实际fileID确为对应原occupied/Frame Image；四身份modelIds=[125,129,133,138]、quality=[1,1,1,2]，各footer/raw/quality backing资源GUID与实际输入一致，现六槽与六BattleMapExplorerView标记保留。原UIBattleEntry GUID5b233a1270a2bc64e9573a19c93355d8及旧图片bytes/meta/GUID保持。RawHead138为原padding输出SHA20e8fe...；不能把字典四项称为人数上限。

这份保存文件证据补足EditorJsonUtility对本地引用仅instanceID0的限制；原JSON guard本身不是引用保全证明。此前guard异常的原始失败和实际MonoBehaviour层级根因见MAP-IDENTITY-PRESERVATION-REVIEW.md；M仅修正层级后原六字段保护通过，没有Import生命周期推测修复。

## 旅店页面核对

- 源heroArea精确归一anchors、root(.5,.11) pivot、完整局部采样方法体符合已审草稿；Room原mask/尺寸anchors与三个Spine子树未变，代表逻辑1920/2340/2400完整Body/bar矩形在mask内。逻辑推导不是实际视口截图。
- Body真实Image引用、初始disabled/无占位、原0.6缩放和256×273经uniform1.5转换、bar原104×25/x21y210转换均正确。
- MEDIA-R2-05实际n30/n33 Image颜色符合源RGBA/255，price原浅色文字保持，原UIInn GUID保持。
- 真实page五范围Metadata干/写64/64，无issues；M实际page-apply和map-apply结果ok且dryRun=false，新area/pivot及原map GUID已由作者输出记录。

独立R仍需在新候选验证实际消费者身份、前后遮挡与完整采样、加载/解绑白块、1920/2400/安全区价格可读性和完整旅店业务。A这119项不提前将MW-064 done，不代表探索或其他系统完成。
