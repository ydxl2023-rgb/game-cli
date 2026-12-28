
module('resmng');
svnnum('$Id$');



propAIConfig = {
    [1]:{ID:1,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[10001]:{ID:10001,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:1,ProtectPriority:30,RangedThreat:0,EliteThreat:0,GuardPolicy:"{\"skills\":[11021,11008,11022],\"radius\":14,\"intervalMs\":200,\"warningPercent\":85,\"criticalHp\":30,\"criticalBonus\":100,\"woundedHp\":50,\"woundedBonus\":50,\"extraAttacker\":20,\"eliteBonus\":30,\"castingBonus\":20,\"sweepRadius\":3,\"sweepTargets\":2,\"shoutSeconds\":6,\"revengeThreat\":400,\"slamThreat\":500,\"clapThreat\":400,\"sweepThreat\":400}"},
	[10002]:{ID:10002,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:1,ProtectPriority:90,RangedThreat:1,EliteThreat:0,GuardPolicy:""},
	[10003]:{ID:10003,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:1,ProtectPriority:100,RangedThreat:1,EliteThreat:0,GuardPolicy:""},
	[10004]:{ID:10004,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:1,ProtectPriority:60,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[10005]:{ID:10005,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:1,ProtectPriority:70,RangedThreat:1,EliteThreat:0,GuardPolicy:""},
	[21001]:{ID:21001,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[22001]:{ID:22001,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[23001]:{ID:23001,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[24001]:{ID:24001,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[25001]:{ID:25001,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28013]:{ID:28013,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28014]:{ID:28014,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28015]:{ID:28015,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28016]:{ID:28016,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28017]:{ID:28017,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28018]:{ID:28018,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28019]:{ID:28019,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28020]:{ID:28020,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28021]:{ID:28021,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""},
	[28022]:{ID:28022,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:1,GuardPolicy:""},
	[28023]:{ID:28023,DetectionRadius:8,FollowRadius:3,PursuitDuration:4,ThinkTime:[0.2,1],Version:"",MissingFields:"Version",AssistRadius:20,AssistDuration:10,AssistEnable:0,ProtectPriority:0,RangedThreat:0,EliteThreat:0,GuardPolicy:""}

}
