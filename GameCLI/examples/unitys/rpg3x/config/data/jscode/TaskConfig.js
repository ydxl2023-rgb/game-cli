
module('resmng');
svnnum('$Id$');



propTaskConfig = {
    [60001]:{ID:60001,NumID:60001,Order:1,Description:"1366865192",Condition:"FinishTalk",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.EmptyCondition\"}",GuideID:0,Rewards:[],AutoReceive:0},
	[60002]:{ID:60002,NumID:60002,Order:2,Description:"1539230652",Condition:"FinishTalk",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.EmptyCondition\"}",GuideID:0,Rewards:[],AutoReceive:0},
	[60003]:{ID:60003,NumID:60003,Order:3,Description:"1368361596",Condition:"FinishTalk",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.EmptyCondition\"}",GuideID:0,Rewards:[],AutoReceive:1},
	[60004]:{ID:60004,NumID:60004,Order:4,Description:"805490824",Condition:"ReceiveFreeHero",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":125}",GuideID:0,Rewards:[],AutoReceive:1},
	[60101]:{ID:60101,NumID:60101,Order:5,Description:"556928055",Condition:"BuildingUpLevelTo",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":60018}",GuideID:1001004,Rewards:[{Id:70001,Num:20}],AutoReceive:0},
	[60102]:{ID:60102,NumID:60102,Order:6,Description:"1091331411",Condition:"CumulativeItemPurchaseCount",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":77001}",GuideID:1016001,Rewards:[{Id:70001,Num:10},{Id:77001,Num:50}],AutoReceive:0},
	[60103]:{ID:60103,NumID:60103,Order:7,Description:"894911315",Condition:"CumulativeBuildItemTimes",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":77101}",GuideID:1013001,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60104]:{ID:60104,NumID:60104,Order:8,Description:"607372364",Condition:"UseCostItem",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":60018}",GuideID:1000014,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60105]:{ID:60105,NumID:60105,Order:9,Description:"341246218",Condition:"AdventureEventTimes",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":4}",GuideID:1018001,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60106]:{ID:60106,NumID:60106,Order:10,Description:"704308476",Condition:"FinishTalk",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.EmptyCondition\"}",GuideID:1000040,Rewards:[{Id:83010,Num:1}],AutoReceive:0},
	[60112]:{ID:60112,NumID:60112,Order:11,Description:"1600615988",Condition:"FinishTalk",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.EmptyCondition\"}",GuideID:1000003,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60113]:{ID:60113,NumID:60113,Order:12,Description:"352205968",Condition:"ReceiveFreeHero",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":129}",GuideID:1000003,Rewards:[{Id:70001,Num:100}],AutoReceive:0},
	[60114]:{ID:60114,NumID:60114,Order:13,Description:"976223176",Condition:"ReceiveFreeHero",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":133}",GuideID:1000003,Rewards:[{Id:70001,Num:100}],AutoReceive:0},
	[60107]:{ID:60107,NumID:60107,Order:14,Description:"1574041541",Condition:"BuildingUpLevelTo",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":60017}",GuideID:1001001,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60108]:{ID:60108,NumID:60108,Order:15,Description:"1275395789",Condition:"CumulativeItemPurchaseCount",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":77011}",GuideID:1016007,Rewards:[{Id:70001,Num:10},{Id:77011,Num:50}],AutoReceive:0},
	[60109]:{ID:60109,NumID:60109,Order:16,Description:"1368390401",Condition:"CumulativeBuildItemTimes",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":77111}",GuideID:1002001,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60110]:{ID:60110,NumID:60110,Order:17,Description:"1564160488",Condition:"UseCostItem",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":60017}",GuideID:1000013,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[60111]:{ID:60111,NumID:60111,Order:18,Description:"505057981",Condition:"PassedBattleId",Target:1,Parameters:"{\"$type\":\"Zombie.Table.task.OneParamCondition\",\"Param1\":101001}",GuideID:1004001,Rewards:[{Id:70001,Num:400}],AutoReceive:0},
	[62001]:{ID:62001,NumID:62001,Order:1,Description:"2026846462",Condition:"RepairFacility",Target:1,Parameters:"{\"facilityId\":1,\"costs\":[],\"unlockFacilities\":[1]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:1},
	[62002]:{ID:62002,NumID:62002,Order:2,Description:"665873440",Condition:"RepairFacility",Target:1,Parameters:"{\"facilityId\":2,\"costs\":[{\"id\":70001,\"number\":5}],\"unlockFacilities\":[2]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:1},
	[62003]:{ID:62003,NumID:62003,Order:3,Description:"44454194",Condition:"RepairFacility",Target:1,Parameters:"{\"facilityId\":3,\"costs\":[{\"id\":70001,\"number\":5}],\"unlockFacilities\":[3]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:1},
	[62004]:{ID:62004,NumID:62004,Order:4,Description:"626268568",Condition:"InteractFacility",Target:1,Parameters:"{\"facilityId\":4,\"costs\":[{\"id\":70001,\"number\":5}],\"unlockFacilities\":[4]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:0},
	[62005]:{ID:62005,NumID:62005,Order:5,Description:"1419580622",Condition:"RepairFacility",Target:1,Parameters:"{\"facilityId\":5,\"costs\":[{\"id\":70001,\"number\":5}],\"unlockFacilities\":[5]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:1},
	[62006]:{ID:62006,NumID:62006,Order:6,Description:"2124648096",Condition:"RepairFacility",Target:1,Parameters:"{\"facilityId\":7,\"costs\":[{\"id\":70001,\"number\":10}],\"unlockFacilities\":[7]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:1},
	[62007]:{ID:62007,NumID:62007,Order:7,Description:"199323482",Condition:"RepairFacility",Target:1,Parameters:"{\"facilityId\":8,\"costs\":[{\"id\":70001,\"number\":10}],\"unlockFacilities\":[8]}",GuideID:0,Rewards:[{Id:70001,Num:10}],AutoReceive:1}

}
