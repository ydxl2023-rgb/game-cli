
module('resmng');
svnnum('$Id$');



propTaskDirectorConfig = {
    [1]:{ID:1,NumID:1,TaskId:62011,Priority:110,Condition:"deadHeroes > 0 && (lastDefense != 59036 || defenseEnemies == 0 || chiefFallen)",Mode:"Once",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[2]:{ID:2,NumID:2,TaskId:62021,Priority:70,Condition:"HasCompleted(59013) && HasHeroDied(senderRecruitId) && HasHeroRevived(senderRecruitId) && !HasCompleted(completionTaskId)",Mode:"Once",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[3]:{ID:3,NumID:3,TaskId:63001,Priority:100,Condition:"night && fireReady && !lit",Mode:"While",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[4]:{ID:4,NumID:4,TaskId:59023,Priority:85,Condition:"night && fireReady && lit && fuel <= warning",Mode:"While",CooldownMinutes:1,DailyLimit:0,Interrupt:1},
	[8]:{ID:8,NumID:8,TaskId:62005,Priority:0,Condition:"HasCompleted(62029) && IsFacilityUnlocked(11)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[9]:{ID:9,NumID:9,TaskId:62008,Priority:0,Condition:"HasCompleted(64007) && IsFacilityUnlocked(5)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[10]:{ID:10,NumID:10,TaskId:62007,Priority:0,Condition:"HasCompleted(64009) && IsFacilityUnlocked(9)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[11]:{ID:11,NumID:11,TaskId:62006,Priority:0,Condition:"HasCompleted(64011) && IsFacilityUnlocked(8)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[12]:{ID:12,NumID:12,TaskId:64024,Priority:0,Condition:"day >= 9",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[13]:{ID:13,NumID:13,TaskId:62009,Priority:0,Condition:"day >= 10",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[14]:{ID:14,NumID:14,TaskId:64016,Priority:0,Condition:"day >= 11",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[15]:{ID:15,NumID:15,TaskId:64027,Priority:0,Condition:"day >= 12",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[16]:{ID:16,NumID:16,TaskId:64020,Priority:0,Condition:"day >= 13",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[17]:{ID:17,NumID:17,TaskId:64029,Priority:0,Condition:"day >= 14",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[18]:{ID:18,NumID:18,TaskId:65003,Priority:105,Condition:"season == 3 && finalDay && hour >= 18",Mode:"Repeat",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[19]:{ID:19,NumID:19,TaskId:65004,Priority:105,Condition:"season == 4 && finalDay && hour >= 18",Mode:"Repeat",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[20]:{ID:20,NumID:20,TaskId:65001,Priority:105,Condition:"season == 1 && finalDay && hour >= 18",Mode:"Repeat",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[21]:{ID:21,NumID:21,TaskId:65002,Priority:105,Condition:"season == 2 && finalDay && hour >= 18",Mode:"Repeat",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[22]:{ID:22,NumID:22,TaskId:65010,Priority:5,Condition:"idle && enemies == 0 && lastDefense != 65010 && ((HasCompleted(59018) && hour >= 6 && hour < 18) || (waitingForNpc && !chiefFallen && deadHeroes == 0))",Mode:"Patrol",CooldownMinutes:240,DailyLimit:2,Interrupt:1},
	[23]:{ID:23,NumID:23,TaskId:65011,Priority:5,Condition:"idle && enemies == 0 && lastDefense != 65011 && ((HasCompleted(59018) && hour >= 6 && hour < 18) || (waitingForNpc && !chiefFallen && deadHeroes == 0))",Mode:"Patrol",CooldownMinutes:240,DailyLimit:2,Interrupt:1},
	[24]:{ID:24,NumID:24,TaskId:65100,Priority:12,Condition:"HasCompleted(59016) && IsFacilityUnlocked(3) && Stock(materialId) < 2 && !busy && hour >= 6 && hour < 18",Mode:"Restock",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[25]:{ID:25,NumID:25,TaskId:65102,Priority:12,Condition:"HasCompleted(64007) && IsFacilityUnlocked(5) && Stock(78102) == 0 && !busy && hour >= 6 && hour < 18",Mode:"Restock",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[26]:{ID:26,NumID:26,TaskId:65104,Priority:12,Condition:"HasCompleted(64011) && IsFacilityUnlocked(8) && Stock(78103) == 0 && !busy && hour >= 6 && hour < 18",Mode:"Restock",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[27]:{ID:27,NumID:27,TaskId:65106,Priority:12,Condition:"HasCompleted(64013) && IsFacilityUnlocked(7) && Stock(78104) == 0 && !busy && hour >= 6 && hour < 18",Mode:"Restock",CooldownMinutes:1440,DailyLimit:1,Interrupt:1},
	[28]:{ID:28,NumID:28,TaskId:65200,Priority:0,Condition:"IsFacilityUnlocked(1) && hour >= 6 && hour < 20",Mode:"Sales",CooldownMinutes:0,DailyLimit:1,Interrupt:0},
	[30]:{ID:30,NumID:30,TaskId:59037,Priority:120,Condition:"lastDefense == 59036 && defenseEnemies > 0 && IsHeroFallen(senderRecruitId) && !chiefFallen",Mode:"While",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[31]:{ID:31,NumID:31,TaskId:62025,Priority:0,Condition:"HasCompleted(64023) && HasCompleted(62001)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[32]:{ID:32,NumID:32,TaskId:62012,Priority:10,Condition:"HasCompleted(59016) && !chiefFallen && enemies == 0",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[33]:{ID:33,NumID:33,TaskId:59017,Priority:0,Condition:"IsFacilityUnlocked(9) && IsFacilityUnlocked(5)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[34]:{ID:34,NumID:34,TaskId:59038,Priority:109,Condition:"lastDefense == 59036 && defenseEnemies == 0 && IsHeroFallen(senderRecruitId) && IsFacilityUnlocked(10)",Mode:"While",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[35]:{ID:35,NumID:35,TaskId:59039,Priority:115,Condition:"waitingPatients > 0 && Stock(materialId) == 0 && IsFacilityUnlocked(2) && IsFacilityUnlocked(3) && deadHeroes == 0",Mode:"Restock",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[36]:{ID:36,NumID:36,TaskId:59042,Priority:105,Condition:"clinicPatients > 0 && deadHeroes == 0",Mode:"While",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[37]:{ID:37,NumID:37,TaskId:59021,Priority:50,Condition:"day > 1 || hour >= 16 || hour < 6",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[38]:{ID:38,NumID:38,TaskId:59025,Priority:10,Condition:"day == 1 && hour >= 6 && hour < 16 && !HasCompleted(59021)",Mode:"While",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[39]:{ID:39,NumID:39,TaskId:65110,Priority:32,Condition:"((HasCompleted(59046) && Stock(materialId) == 0) || (HasCompleted(59012) && Stock(materialId) < 3) || (mealVisits > 0 && Stock(materialId) <= reservedStock && !HasCompleted(59046))) && IsFacilityUnlocked(1) && IsFacilityUnlocked(3) && !busy && enemies == 0 && !chiefFallen",Mode:"Restock",CooldownMinutes:60,DailyLimit:0,Interrupt:1},
	[40]:{ID:40,NumID:40,TaskId:59050,Priority:49,Condition:"idle && day == 1 && hour >= 6 && hour < 16 && HasCompleted(59032) && !HasCompleted(59021) && enemies == 0 && deadHeroes == 0 && lastDefense != 59050",Mode:"Patrol",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[41]:{ID:41,NumID:41,TaskId:63002,Priority:45,Condition:"nightfall && Stock(materialId) < target",Mode:"Repeat",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[42]:{ID:42,NumID:42,TaskId:65301,Priority:0,Condition:"idle && HasCompleted(59032) && !chiefFallen && enemies == 0 && !waitingForNpc && Stock(77001) < 3",Mode:"Errand",CooldownMinutes:30,DailyLimit:6,Interrupt:0},
	[43]:{ID:43,NumID:43,TaskId:65302,Priority:0,Condition:"idle && HasCompleted(59032) && !chiefFallen && enemies == 0 && !waitingForNpc && wood < 12",Mode:"Errand",CooldownMinutes:45,DailyLimit:5,Interrupt:0},
	[44]:{ID:44,NumID:44,TaskId:65303,Priority:0,Condition:"idle && HasCompleted(59032) && !chiefFallen && enemies == 0 && !waitingForNpc && deadHeroes == 0 && IsFacilityUnlocked(6) && lastDefense != 65303 && (day > 1 || hour < 15 || hour >= 18)",Mode:"Errand",CooldownMinutes:90,DailyLimit:3,Interrupt:0},
	[45]:{ID:45,NumID:45,TaskId:65304,Priority:0,Condition:"idle && HasCompleted(59032) && !chiefFallen && enemies == 0 && !waitingForNpc && deadHeroes == 0 && IsFacilityUnlocked(1) && lastDefense != 65304 && (day > 1 || hour < 15 || hour >= 18)",Mode:"Errand",CooldownMinutes:90,DailyLimit:3,Interrupt:0},
	[46]:{ID:46,NumID:46,TaskId:65310,Priority:0,Condition:"idle && HasCompleted(59032) && !chiefFallen && enemies == 0 && !waitingForNpc && IsFacilityUnlocked(2) && Stock(materialId) < 3 && waitingPatients == 0 && (day > 1 || hour < 15 || hour >= 18)",Mode:"Errand",CooldownMinutes:180,DailyLimit:2,Interrupt:0},
	[47]:{ID:47,NumID:47,TaskId:65320,Priority:0,Condition:"idle && !HasCompleted(59046) && HasCompleted(59032) && !chiefFallen && enemies == 0 && !waitingForNpc && IsFacilityUnlocked(1) && IsFacilityUnlocked(3) && gold >= 5 && Stock(materialId) < 5 && Stock(77011) == 0 && hour >= 6 && hour < 15",Mode:"Errand",CooldownMinutes:180,DailyLimit:2,Interrupt:0},
	[48]:{ID:48,NumID:48,TaskId:59012,Priority:46,Condition:"HasCompleted(59046) && IsFacilityUnlocked(1) && Stock(materialId) >= 1",Mode:"Once",CooldownMinutes:0,DailyLimit:1,Interrupt:1}

}
