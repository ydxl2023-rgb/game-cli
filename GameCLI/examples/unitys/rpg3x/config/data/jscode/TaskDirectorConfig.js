
module('resmng');
svnnum('$Id$');



propTaskDirectorConfig = {
    [1]:{ID:1,NumID:1,TaskId:62011,Priority:110,Condition:"deadHeroes > 0 && (lastDefense != 59036 || defenseEnemies == 0 || chiefFallen)",Mode:"Once",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[2]:{ID:2,NumID:2,TaskId:62021,Priority:70,Condition:"HasCompleted(59013) && HasHeroDied(senderRecruitId) && HasHeroRevived(senderRecruitId) && !HasCompleted(completionTaskId)",Mode:"Once",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[3]:{ID:3,NumID:3,TaskId:63001,Priority:100,Condition:"night && fireReady && !lit",Mode:"While",CooldownMinutes:0,DailyLimit:0,Interrupt:1},
	[4]:{ID:4,NumID:4,TaskId:59023,Priority:85,Condition:"night && fireReady && lit && fuel <= warning",Mode:"While",CooldownMinutes:1,DailyLimit:0,Interrupt:1},
	[51]:{ID:51,NumID:51,TaskId:64010,Priority:10,Condition:"HasCompleted(62029) && IsFacilityUnlocked(11)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[52]:{ID:52,NumID:52,TaskId:64012,Priority:10,Condition:"HasCompleted(62005) && IsFacilityUnlocked(5) && !IsFacilityUnlocked(8) && HasCompleted(senderRecruitId) && !IsHeroFallen(senderRecruitId)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[53]:{ID:53,NumID:53,TaskId:64024,Priority:10,Condition:"HasCompleted(62007) && IsFacilityUnlocked(8)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[54]:{ID:54,NumID:54,TaskId:64016,Priority:10,Condition:"HasCompleted(64024) && IsFacilityUnlocked(5)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[55]:{ID:55,NumID:55,TaskId:64026,Priority:10,Condition:"HasCompleted(59017) && IsFacilityUnlocked(9)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[56]:{ID:56,NumID:56,TaskId:64027,Priority:10,Condition:"HasCompleted(64026) && IsFacilityUnlocked(5)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[57]:{ID:57,NumID:57,TaskId:64018,Priority:10,Condition:"HasCompleted(64027) && IsFacilityUnlocked(5)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[58]:{ID:58,NumID:58,TaskId:64028,Priority:10,Condition:"HasCompleted(62006) && IsFacilityUnlocked(7)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[59]:{ID:59,NumID:59,TaskId:64020,Priority:10,Condition:"HasCompleted(64019) && IsFacilityUnlocked(3)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[60]:{ID:60,NumID:60,TaskId:64029,Priority:10,Condition:"HasCompleted(64025) && IsFacilityUnlocked(12)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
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
	[48]:{ID:48,NumID:48,TaskId:59012,Priority:46,Condition:"HasCompleted(59046) && IsFacilityUnlocked(1) && Stock(materialId) >= 1",Mode:"Once",CooldownMinutes:0,DailyLimit:1,Interrupt:1},
	[61]:{ID:61,NumID:61,TaskId:64030,Priority:10,Condition:"HasCompleted(64023) && HasCompleted(64019) && Stock(78210) >= 1 && !IsFacilityUnlocked(7) && HasCompleted(senderRecruitId) && !IsHeroFallen(senderRecruitId)",Mode:"Day",CooldownMinutes:0,DailyLimit:1,Interrupt:1}

}
