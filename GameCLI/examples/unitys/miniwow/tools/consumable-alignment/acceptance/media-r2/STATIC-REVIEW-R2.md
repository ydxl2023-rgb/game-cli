# ConsumableAlignment candidate01 R2 静态独立复核

本窄布局源码/原规则/资源差分passed。候选manifest cb6f7274eb329e6ff7f31c62745d3c981e27d0e0af13095dab92d206be8f4dc4，独立6795文件+8policy逐size/SHA零不符；没有把昨日医院C09 hash称作当前值。来源、全部实际before/current差分分别落ORIGINAL-LIST-INDEPENDENT-R2.json、BEFORE-DELTA-R2.json。

本次fresh runpy只加载decoder定义与load_package，不执行会导出文件的main；实读原Consumable package SHA4ce52d6174ebe09a754fd14cd8fdd4763c3df2b0a0934d61d75a73be61621106。两block5 values：商品n36 [1,0,1,0,0,5,0,0,0,0,0]；原料n49 [1,0,1,1,0,10,0,0,0,0,0]，无margin、overflow0。即原SingleRow/Center/Top gap5、SingleRow/Center/Middle gap10、固定尺寸；沿此前实际UIConsumableShopView渲染/选择方法，无业务改靠左。没有把公开FGUI辅助方法称原包逐指令方法。

新Editor MiniwowConsumableListLayout完整Install/Configure已实读，两原作者actual before/current仅Scroll配置改为调用同Configure。实查本地UGUI HorizontalOrVerticalLayoutGroup.CalcAlongAxis/SetChildrenAlongAxis：外Viewport HLG以min/pref和ForceExpand控制唯一Content为max(可见尺寸,固定卡总min尺寸)，Content固定卡，无CSF竞争；内容少时按Center差值偏移，多时content扩宽并保持UpperLeft起点，原ScrollRect可横拖。商品UpperCenter/7.5，材料MiddleCenter/15，padding0。材料过高时Content高度扩至卡高，故不产生负中点裁切。无运行时脚本、Update、VM字段、库存变更或新框架；inactive模板仍直接放Viewport，不加被clone继承的ignoreLayout。

六份实际before文件逐hash核匹配。两Prefab独立record差分Inn606/Hospital480共有record原文一致，分别6共有record改变、2CSF删、2外HLG增；所有RectTransform/Metadata/Room/资源图/原卡模板/父子顺序无改，两meta原字节一致。6共有项限Content/Viewport组件表与内HLG的左右padding/对齐/商品spacing；商品top/bottom padding仍0。原生PrefabUtility Save、try/finally Unload沿实API，Editor局部helper职责明确，人工新增代码规范/原机制差异passed。主报告Inn既有8style与before一致不能称0；R2未代跑编译或功能全矩阵。

已发现且保留的既有Inn边界：首组037原生1920safe图卡Price/金币被后画详情背景遮盖，虽Price bounds在Viewport内，也不能按cull=false称可见；原n36 Arrow cull=true在旧264高外。两者垂直位置/兄弟层原字节未改，与本次水平居中无新依赖；本轮不签它们已修复，也不重签旧完整Inn/医院系统。旧医院验收文件不改。
