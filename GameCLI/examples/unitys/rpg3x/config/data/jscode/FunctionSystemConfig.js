
module('resmng');
svnnum('$Id$');

SYSTEM_LOGIN=1
SYSTEM_MASTER=2
SYSTEM_HOME=3
SYSTEM_TASK=4
SYSTEM_BAG=5
SYSTEM_EQUIPMENT=6
SYSTEM_TALENT=7


propFunctionSystemConfig = {
    [1]:{ID:1,NumID:1,ClassType:"LoginSystem",InstallOnStartup:1},
	[2]:{ID:2,NumID:2,ClassType:"MasterSystem",InstallOnStartup:1},
	[3]:{ID:3,NumID:3,ClassType:"HomeSystem",InstallOnStartup:0},
	[4]:{ID:4,NumID:4,ClassType:"TaskSystem",InstallOnStartup:1},
	[5]:{ID:5,NumID:5,ClassType:"BagSystem",InstallOnStartup:1},
	[6]:{ID:6,NumID:6,ClassType:"EquipmentSystem",InstallOnStartup:1},
	[7]:{ID:7,NumID:7,ClassType:"TalentSystem",InstallOnStartup:1}

}
