
module('resmng');
svnnum('$Id$');

BUFF_NR_ADDHP01=10001
BUFF_TM_ADDHP01=10002
BUFF_NR_ADDMP01=10003
BUFF_TM_ADDMP01=10004
BUFF_SUB_SPEED_50=10005
BUFF_ADD_SPEED_50=10006
BUFF_ADD_DEFENSE_50=10007
BUFF_ADD_ATTACK_50=10008
BUFF_ADD_DODGE_50=10009
BUFF_ADD_SHIELD_10=10010
BUFF_ADD_SHIELD_50=10011
BUFF_SILENCE_10=10012
BUFF_GOLDEN_SHIELD=10013
BUFF_URGENT_TRAVEL=30001
BUFF_CHARGE_STUN=30002


propBuffConfig = {
    [10001]:{ID:10001,NumID:10001,GroupId:10001,Type:1,Quality:1,Cost:"",GroupType:0,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:1,Effects:"[[\"Attr\",[[\"ADD\",50,12]]]]",Icon:"",Skin:"",AcquireSfx:"",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,AcquireSfx,VanishSfx,Version"},
	[10002]:{ID:10002,NumID:10002,GroupId:10002,Type:1,Quality:1,Cost:"",GroupType:0,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:1,Effects:"[[\"Timer\",0,1,[[\"Attr\",[[\"ADD\",50,\"return <MAXHP> * 0.02\"]]]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/buff_addhp\",\"effects/configs/common/effect_surround02\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10003]:{ID:10003,NumID:10003,GroupId:10003,Type:1,Quality:1,Cost:"",GroupType:0,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:1,Effects:"[[\"Attr\",[[\"ADD\",52,12]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/effect_surround03_thunder\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10004]:{ID:10004,NumID:10004,GroupId:10004,Type:1,Quality:1,Cost:"",GroupType:0,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:1,Effects:"[[\"Timer\",0,1,[[\"Attr\",[[\"ADD\",52,\"return <MAXMP> * 0.02\"]]]]]]",Icon:"",Skin:"",AcquireSfx:"",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,AcquireSfx,VanishSfx,Version"},
	[10005]:{ID:10005,NumID:10005,GroupId:10005,Type:2,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"ADD\",502,\"return <MAXSPEED> * 0.5 * -1\"]]]]",Icon:"",Skin:"",AcquireSfx:"",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,AcquireSfx,VanishSfx,Version"},
	[10006]:{ID:10006,NumID:10006,GroupId:10006,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"ADD\",502,\"return <MAXSPEED> * 2\"]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war02\",\"effects/configs/common/lu_war03\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10007]:{ID:10007,NumID:10007,GroupId:10007,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"MUL\",525,50]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war01\",\"effects/configs/common/lu_war03\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10008]:{ID:10008,NumID:10008,GroupId:10008,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"MUL\",524,50]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war02\",\"effects/configs/common/lu_war11\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10009]:{ID:10009,NumID:10009,GroupId:10009,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"MUL\",510,50]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war01\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10010]:{ID:10010,NumID:10010,GroupId:10010,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"SET\",527,\"return <MAXHP> * 0.1\"]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war05\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10011]:{ID:10011,NumID:10011,GroupId:10011,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"SET\",527,\"return <MAXHP> * 0.5\"]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war05\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10012]:{ID:10012,NumID:10012,GroupId:10012,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"AddStatus\",128,10]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war07\",\"effects/configs/common/lu_war08\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[10013]:{ID:10013,NumID:10013,GroupId:10013,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:6,Effects:"[[\"Attr\",[[\"MUL\",525,300]]]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/lu_war13\"]",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,VanishSfx,Version"},
	[30001]:{ID:30001,NumID:30001,GroupId:30001,Type:1,Quality:1,Cost:"",GroupType:1,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:0,Effects:"[[\"Attr\",[[\"MUL\",502,60]]]]"},
	[30002]:{ID:30002,NumID:30002,GroupId:30002,Type:1,Quality:1,Cost:"",GroupType:2,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:2,Effects:"[[\"AddStatus\",1,0]]",Icon:"",Skin:"",AcquireSfx:"[\"effects/configs/common/skill_effect_stun\"]"},
	[30101]:{ID:30101,NumID:30101,GroupId:30101,Type:2,Quality:1,Cost:"",GroupType:0,CombineType:1,Layer:1,MutexId:"",Dispels:"",Tooltip:"",Duration:8,Effects:"[]",Icon:"",Skin:"",AcquireSfx:"",VanishSfx:"",Version:"",MissingFields:"Cost,MutexId,Dispels,Tooltip,Icon,Skin,AcquireSfx,VanishSfx,Version"}

}
