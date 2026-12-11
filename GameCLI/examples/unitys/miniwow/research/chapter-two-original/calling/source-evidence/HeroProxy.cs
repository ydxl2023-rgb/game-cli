using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zombie.Table;
using zfoocs;

namespace Zombie;

public class HeroProxy : Proxy
{
	public Dictionary<int, HeroData> HeroList;

	public int PartyActionCharges;

	public bool IsGathered;

	public bool IsGatherComplete;

	public Dictionary<int, BattleGroupMeta> GatherHeroes;

	public List<int> DeployedHeroes;

	public int GroupBattleId;

	public int GroupAreaId;

	public Queue<HeroData> NewHeroPopQueue = new Queue<HeroData>();

	public int MaxTierStar = 3;

	public bool UseGeneralFragment;

	public Dictionary<int, int> CanReceiveArchive;

	public int ArchiveLevel;

	public int TotalStar;

	public int ArchiveProgress;

	public int TotalScore;

	public List<int> AllPoolList;

	public HeroDrawInitResponse CurPoolData;

	public List<PairInt> CallPool;

	public int CallLevel;

	public int CallExp;

	public long CallInvalidTime;

	public int CallRefreshFree;

	public bool CallMultiply;

	public (int, int) CallDiamond;

	public HeroCallResponse CallResult;

	public bool IsCallLvUp;

	public bool needRefreshTip = true;

	public const string HeroCallBanTip = "HeroCallBanTip";

	public bool IsSpecialHeroCall;

	public bool IsFirstView;

	private ItemProxy itemProxy;

	private PlayerProxy playerProxy;

	private ConsumableProxy consumableProxy;

	private GraveyardProxy graveyardProxy;

	private bool enablePopNewHero = true;

	public bool EnablePopNewHero
	{
		get
		{
			return enablePopNewHero;
		}
		set
		{
			enablePopNewHero = value;
			if (enablePopNewHero && NewHeroPopQueue.Count > 0)
			{
				UIManager.Instance.ShowView("Hero/NewHeroPage", UIType.MsgBox);
			}
		}
	}

	public override void OnInitialize()
	{
		base.OnInitialize();
		network.RegisterNotice(typeof(HeroUpdateNotice), this);
		network.RegisterNotice(typeof(HeroCallNumberNotice), this);
		network.RegisterNotice(typeof(DeadHeroAddNotice), this);
		network.RegisterNotice(typeof(HeroListUpdateNotice), this);
		network.RegisterNotice(typeof(CharacterRemoveNotice), this);
		network.RegisterNotice(typeof(HeroAttributeUpdateNotice), this);
		network.RegisterNotice(typeof(HeroArchiveUpdateNotice), this);
		network.RegisterNotice(typeof(HeroBackpackAddNotice), this);
		HeroList = new Dictionary<int, HeroData>();
		DissolveGroup();
		RequestData();
	}

	public override void AfterRequestData(bool isReconnect)
	{
		base.AfterRequestData(isReconnect);
		itemProxy = (ItemProxy)ProxyManager.Instance.GetProxy("Item");
		playerProxy = (PlayerProxy)ProxyManager.Instance.GetProxy("Player");
		consumableProxy = (ConsumableProxy)ProxyManager.Instance.GetProxy("Consumable");
		graveyardProxy = (GraveyardProxy)ProxyManager.Instance.GetProxy("Graveyard");
		RegisterRedDot();
	}

	public override void OnReconnect()
	{
		RequestData();
	}

	public override void OnDispose()
	{
		base.OnDispose();
		IsGathered = false;
	}

	private void RequestData()
	{
		HeroGetAllRequest req = network.GetReq<HeroGetAllRequest>();
		network.Request(req, delegate(HeroGetAllResponse ack)
		{
			InitHeroesData(ack.list);
			PartyActionCharges = ack.partyActionCharges;
			DeployedHeroes = ack.deployedList;
			IsGathered = ack.group.Count > 0;
			if (IsGathered)
			{
				GatherHeroes = ack.group;
				foreach (KeyValuePair<int, BattleGroupMeta> item in ack.group)
				{
					foreach (int hero in item.Value.heros)
					{
						HeroList[hero].Group = item.Key;
					}
				}
			}
			CanReceiveArchive = ack.canReceiveArchive;
			ArchiveLevel = ack.archiveLevel;
			TotalStar = ack.totalStar;
			TotalScore = ack.totalScore;
			ArchiveProgress = ack.archiveProgress;
			foreach (HeroAdventureStatusMeta adventureStatusMeta in ack.adventureStatusMetas)
			{
				if (HeroList.ContainsKey(adventureStatusMeta.id))
				{
					HeroList[adventureStatusMeta.id].status = adventureStatusMeta;
				}
			}
			foreach (HeroExtendMeta heroExtendMeta in ack.heroExtendMetaList)
			{
				if (HeroList.ContainsKey(heroExtendMeta.id))
				{
					HeroData heroData = HeroList[heroExtendMeta.id];
					heroData.SetDeployed(heroExtendMeta.deployed);
					heroData.SetAreaID(heroExtendMeta.areaId);
					heroData.UpdateHp(heroExtendMeta.hp, Utility.CurrentTime());
					heroData.UpdateStamina(heroExtendMeta.stamina);
					if (heroExtendMeta.dead)
					{
						heroData.Dead();
					}
					else
					{
						heroData.Rebirth();
					}
				}
			}
			foreach (HeroBattleGroupMeta battleGroupMeta in ack.battleGroupMetas)
			{
				if (HeroList.ContainsKey(battleGroupMeta.heroId))
				{
					HeroData heroData2 = HeroList[battleGroupMeta.heroId];
					heroData2.ResetTaxBag();
					heroData2.taxGold = battleGroupMeta.tax;
					foreach (PairIntL item2 in battleGroupMeta.items)
					{
						heroData2.UpdateTaxBag(item2.key, item2.value);
					}
				}
			}
			foreach (KeyValuePair<int, HeroBackpackMeta> item3 in ack.heroBackpack)
			{
				if (HeroList.TryGetValue(item3.Key, out var value))
				{
					value.ResetExploreBag();
					foreach (KeyValuePair<int, long> item4 in item3.Value.items)
					{
						value.UpdateExploreBag(item4.Key, item4.Value);
					}
				}
			}
		});
	}

	private void InitHeroesData(List<HeroMeta> heroMetas)
	{
		foreach (HeroMeta heroMeta in heroMetas)
		{
			if (HeroList.ContainsKey(heroMeta.id))
			{
				HeroList[heroMeta.id].SetData(heroMeta);
			}
			else
			{
				HeroList.Add(heroMeta.id, new HeroData(heroMeta));
			}
		}
	}

	private void UpdateHeroData(List<HeroMeta> heroMetas)
	{
		foreach (HeroMeta heroMeta in heroMetas)
		{
			UpdateHeroData(heroMeta);
		}
	}

	public HeroData UpdateHeroData(HeroMeta heroMeta)
	{
		int id = heroMeta.id;
		if (HeroList.TryGetValue(id, out var value))
		{
			value.SetData(heroMeta);
		}
		else
		{
			value = new HeroData(heroMeta);
			value.status = new HeroAdventureStatusMeta();
			value.status.id = id;
			value.status.status = 1;
			HeroList.Add(id, value);
			MessageManager.Instance.Notify(MessageDefines.AddHero, value);
			NewHeroPopQueue.Enqueue(value);
			if (enablePopNewHero)
			{
				UIManager.Instance.ShowView("Hero/NewHeroPage", UIType.MsgBox);
			}
		}
		return value;
	}

	private void RegisterRedDot()
	{
		RedDotManager.inst.Register(103004, (RedDotNode _) => CanReceiveArchive.Values.Any((int num) => num > 0) ? 1 : 0, new HashSet<MessageDefines>
		{
			MessageDefines.HeroArchiveUpdate,
			MessageDefines.ReceiveArchivePoint
		});
		RedDotManager.inst.Register(103005, delegate
		{
			if (TbHeroArchiveLevel.Data(ArchiveLevel + 1) == null)
			{
				return 0;
			}
			return (TotalStar >= TbHeroArchiveLevel.Data(ArchiveLevel).NeedStar) ? 1 : 0;
		}, new HashSet<MessageDefines>
		{
			MessageDefines.ReceiveArchivePoint,
			MessageDefines.UpgradeArchiveMaster
		});
		RedDotManager.inst.Register(103008, (RedDotNode _) => (GetMaxDeployCount() > DeployedHeroes.Count && HeroList.Count > DeployedHeroes.Count) ? 1 : 0, new HashSet<MessageDefines>
		{
			MessageDefines.RefreshGuildData,
			MessageDefines.DeployHero,
			MessageDefines.AddHero
		});
		RedDotNode.GetNum getNum = (RedDotNode node) => CanUpStar((int)node.sid) ? 1 : 0;
		HashSet<MessageDefines> messages = new HashSet<MessageDefines>
		{
			MessageDefines.HeroFragmentChange,
			MessageDefines.HeroStarUp,
			MessageDefines.HeroCompose
		};
		RedDotNode.GetNum getNum2 = (RedDotNode node) => CanCompose((int)node.sid) ? 1 : 0;
		HashSet<MessageDefines> messages2 = new HashSet<MessageDefines>
		{
			MessageDefines.HeroFragmentChange,
			MessageDefines.HeroCompose
		};
		RedDotNode.GetNum getNum3 = delegate(RedDotNode node)
		{
			if (!playerProxy.IsFeatureUnlock(Feature.Pet))
			{
				return 0;
			}
			return CanEquipPet((int)node.sid) ? 1 : 0;
		};
		HashSet<MessageDefines> messages3 = new HashSet<MessageDefines>
		{
			MessageDefines.DeployHero,
			MessageDefines.AddHero,
			MessageDefines.EquipPet,
			MessageDefines.DecomposePet,
			MessageDefines.FeatureUnlock
		};
		foreach (CfgHero data in Tables.Instance.TbHero.DataList)
		{
			int iD = data.ID;
			RedDotManager.inst.Register(103006, iD, getNum, messages);
			if (!HaveHero(iD))
			{
				RedDotManager.inst.Register(103007, iD, getNum2, messages2);
			}
			RedDotManager.inst.Register(126002, iD, getNum3, messages3);
		}
	}

	public override void RegisterMessage()
	{
		MessageManager.Instance.Register(MessageDefines.GroupBattleStart, this);
		MessageManager.Instance.Register(MessageDefines.ItemChange, this);
	}

	public override void HandleNotification(MessageDefines msgType, params object[] values)
	{
		base.HandleNotification(msgType, values);
		switch (msgType)
		{
		case MessageDefines.GroupBattleStart:
			IsGathered = false;
			IsGatherComplete = false;
			break;
		case MessageDefines.ItemChange:
			if (((ItemData)values[0]).Cfg.ShowType == ItemShowType.HeroFragment)
			{
				MessageManager.Instance.Notify(MessageDefines.HeroFragmentChange);
			}
			break;
		}
	}

	public override void NetworkNotification(Type noticeType, object ack)
	{
		base.NetworkNotification(noticeType, ack);
		if (noticeType == typeof(HeroUpdateNotice))
		{
			OnHeroUpdateNotice(ack as HeroUpdateNotice);
		}
		else if (noticeType == typeof(HeroListUpdateNotice))
		{
			OnHeroListUpdateNotice(ack as HeroListUpdateNotice);
		}
		else if (noticeType == typeof(HeroAttributeUpdateNotice))
		{
			OnHeroAttributeUpdateNotice(ack as HeroAttributeUpdateNotice);
		}
		else if (noticeType == typeof(HeroArchiveUpdateNotice))
		{
			OnHeroArchiveUpdateNotice(ack as HeroArchiveUpdateNotice);
		}
		else if (noticeType == typeof(HeroBackpackAddNotice))
		{
			OnHeroBackpackAddNotice(ack as HeroBackpackAddNotice);
		}
	}

	public static string GetTradeName(TradeType tradeType)
	{
		return tradeType switch
		{
			TradeType.Tank => UIUtils.Language("Hero_Name_2"), 
			TradeType.Captain => UIUtils.Language("Hero_Name_6"), 
			TradeType.Ranger => UIUtils.Language("Hero_Name_5"), 
			TradeType.Mage => UIUtils.Language("Hero_Name_4"), 
			TradeType.Healer => UIUtils.Language("Hero_Name_3"), 
			_ => string.Empty, 
		};
	}

	public static int GetTradePosition(TradeType tradeType)
	{
		return tradeType switch
		{
			TradeType.Tank => 0, 
			TradeType.Captain => 1, 
			TradeType.Ranger => 1, 
			TradeType.Mage => 1, 
			TradeType.Healer => 2, 
			_ => -1, 
		};
	}

	public static string GetPositionName(int position)
	{
		return position switch
		{
			0 => "坦克", 
			1 => "输出", 
			2 => "治疗", 
			_ => string.Empty, 
		};
	}

	public static string GetQualityName(HeroQualityType qualityType)
	{
		return UIUtils.Language($"Hero_Quality_{(int)qualityType}");
	}

	public void GetHeroStarAndTier(int totalStar, out int star, out int tier)
	{
		star = (totalStar - 1) % MaxTierStar + 1;
		tier = (totalStar - 1) / MaxTierStar + 1;
	}

	public static int GetSkillUnlockStar(int heroId, int skillId)
	{
		CfgHeroStarMapToSkillList cfgHeroStarMapToSkillList = TbHeroStarMapToSkillList.Data(heroId);
		int num = int.MaxValue;
		foreach (KeyValuePair<int, List<int>> starMapToSkill in cfgHeroStarMapToSkillList.StarMapToSkillList)
		{
			if (starMapToSkill.Value.Contains(skillId) && starMapToSkill.Key < num)
			{
				num = starMapToSkill.Key;
			}
		}
		if (num != int.MaxValue)
		{
			return num;
		}
		return 0;
	}

	public void GroupMatchRequest(int areaID, int battleID, long eventID, int rate = 1, Action callback = null)
	{
		if (DeployedHeroes.Count <= 2)
		{
			UIUtils.Tips("请先上阵2个以上的英雄！");
			return;
		}
		GroupMatchRequest req = network.GetReq<GroupMatchRequest>();
		req.areaId = areaID;
		req.battleId = battleID;
		req.eventId = eventID;
		req.rate = rate;
		network.Request(req, delegate(GroupMatchResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				GroupBattleId = ack.battleId;
				GroupAreaId = ack.areaId;
				PartyActionCharges = ack.partyActionCharges;
				GatherHeroes = ack.groupMap;
				foreach (var (num2, battleGroupMeta2) in ack.groupMap)
				{
					foreach (int hero in battleGroupMeta2.heros)
					{
						HeroList[hero].Group = num2;
					}
				}
				IsGathered = true;
				MessageManager.Instance.Notify(MessageDefines.GatherHero);
				callback?.Invoke();
			}
		});
	}

	public void DissolveGroup()
	{
		GroupMatchCancelRequest req = network.GetReq<GroupMatchCancelRequest>();
		network.Request(req, delegate(GroupMatchCancelResponse ack)
		{
			PartyActionCharges = 0;
			IsGathered = false;
			IsGatherComplete = false;
			GatherHeroes = null;
			ResetGroup();
			HashSet<int> hashSet = new HashSet<int>();
			foreach (HeroAdventureStatusMeta statusMeta in ack.statusMetas)
			{
				if (HeroList.ContainsKey(statusMeta.id))
				{
					HeroList[statusMeta.id].status = statusMeta;
				}
				hashSet.Add(statusMeta.id);
			}
			MessageManager.Instance.Notify(MessageDefines.DissolveHero, hashSet);
		});
	}

	public void GroupKickRequest(int heroID)
	{
		GroupKickRequest req = network.GetReq<GroupKickRequest>();
		req.heroId = heroID;
		req.groupId = HeroList[heroID].Group;
		network.Request(req, delegate(GroupKickResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				PartyActionCharges = ack.partyActionCharges;
				HeroList[ack.remove].Group = -1;
				HeroList[ack.add].Group = ack.groupId;
				GatherHeroes[ack.groupId].heros.Remove(ack.remove);
				GatherHeroes[ack.groupId].heros.Add(ack.add);
				MessageManager.Instance.Notify(MessageDefines.RefreshHeroInfo, true, heroID);
				MessageManager.Instance.Notify(MessageDefines.KickoffHero, ack.remove, ack.add);
			}
		});
	}

	public void GroupSwapRequest(int heroID)
	{
		GroupSwapRequest req = network.GetReq<GroupSwapRequest>();
		req.heroId = heroID;
		req.groupId = HeroList[heroID].Group;
		network.Request(req, delegate(GroupSwapResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				PartyActionCharges = ack.partyActionCharges;
				HeroList[ack.source.value].Group = ack.source.key;
				HeroList[ack.target.value].Group = ack.target.key;
				int index = GatherHeroes[ack.source.key].heros.FindIndex((int id) => id == ack.target.value);
				int index2 = GatherHeroes[ack.target.key].heros.FindIndex((int id) => id == ack.source.value);
				GatherHeroes[ack.source.key].heros[index] = ack.source.value;
				GatherHeroes[ack.target.key].heros[index2] = ack.target.value;
				MessageManager.Instance.Notify(MessageDefines.RefreshHeroInfo, true, heroID);
				MessageManager.Instance.Notify(MessageDefines.SwapHero, ack.source.value, ack.target.value);
			}
		});
	}

	public void GatherHeroAllFinish()
	{
		IsGatherComplete = true;
		MessageManager.Instance.Notify(MessageDefines.GatherHeroAllFinish);
	}

	public void ResetGroup()
	{
		foreach (HeroData value in HeroList.Values)
		{
			value.Group = -1;
		}
		IsGathered = false;
	}

	public void GroupQuickRecover(Action callback = null)
	{
		HeroQuickRecoverRequest req = network.GetReq<HeroQuickRecoverRequest>();
		network.Request(req, delegate(HeroQuickRecoverResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				foreach (HeroAdventureStatusMeta statusMeta in ack.statusMetas)
				{
					GetHeroData(statusMeta.id).status = statusMeta;
				}
				consumableProxy.OnFinishUseConsumable(ack.recovers);
				graveyardProxy.OnReviveFinished(ack.rebirths);
				callback?.Invoke();
				MessageManager.Instance.Notify(MessageDefines.HeroQuickUseConsumable);
			}
		});
	}

	public HeroData GetHeroData(int id)
	{
		return HeroList.GetValueOrDefault(id, null);
	}

	public bool HaveHero(int id)
	{
		return HeroList.ContainsKey(id);
	}

	public bool IsDeployed(int id)
	{
		return DeployedHeroes.Contains(id);
	}

	public List<HeroData> GetHeroByGroup(int groupID)
	{
		return HeroList.Values.Where((HeroData data) => data.Group == groupID && data.Deployed).ToList();
	}

	private void UpdateDeployedHero(HeroDeployMeta meta)
	{
		if (HeroList.TryGetValue(meta.id, out var value))
		{
			value.SetDeployed(meta.deployed);
			value.UpdateHp(meta.hp, Utility.CurrentTime());
			value.UpdateStamina(meta.stamina);
			value.SetAreaID(meta.areaId);
			value.status.status = meta.status;
			if (meta.dead)
			{
				value.Dead();
			}
			else
			{
				value.Rebirth();
			}
		}
		else
		{
			Debug.LogError((object)("Can not find Hero. Id:" + meta.id));
		}
	}

	public void OnHeroUpdateNotice(HeroUpdateNotice response)
	{
		Debug.Log((object)"xxx OnHeroUpdateNotice");
		UpdateHeroData(response.heroMeta);
		MessageManager.Instance.Notify(MessageDefines.RefreshHeroInfo, true, response.heroMeta.id);
		if (response.deployUpdateMeta == null)
		{
			return;
		}
		DeployedHeroes = response.deployUpdateMeta.deployedList;
		HashSet<int> hashSet = new HashSet<int>();
		foreach (HeroDeployMeta meta in response.deployUpdateMeta.metas)
		{
			UpdateDeployedHero(meta);
			hashSet.Add(meta.id);
		}
		MessageManager.Instance.Notify(MessageDefines.DeployHero, hashSet);
	}

	public void OnHeroListUpdateNotice(HeroListUpdateNotice response)
	{
		Debug.Log((object)"OnHeroListUpdateNotice");
		UpdateHeroData(response.heros);
		MessageManager.Instance.Notify(MessageDefines.RefreshHeroInfo, true, 0);
		if (response.deployUpdateMeta == null)
		{
			return;
		}
		DeployedHeroes = response.deployUpdateMeta.deployedList;
		HashSet<int> hashSet = new HashSet<int>();
		foreach (HeroDeployMeta meta in response.deployUpdateMeta.metas)
		{
			UpdateDeployedHero(meta);
			hashSet.Add(meta.id);
		}
		MessageManager.Instance.Notify(MessageDefines.DeployHero, hashSet);
	}

	private void OnHeroAttributeUpdateNotice(HeroAttributeUpdateNotice response)
	{
		foreach (HeroAttributePoMeta hero in response.heros)
		{
			if (!HeroList.TryGetValue(hero.heroId, out var value))
			{
				continue;
			}
			foreach (AttributePoMeta attributePoMeta in hero.attributePoMetas)
			{
				AttributeType id = (AttributeType)attributePoMeta.id;
				value.UpdateAttribute(id, attributePoMeta.value);
			}
			value.CombatPower = hero.combatPower;
			value.UpdateHp(hero.currentHp, Utility.CurrentTime());
		}
	}

	public void UploadHeroMood(List<PairInt> data)
	{
		HeroMoodValueRequest req = network.GetReq<HeroMoodValueRequest>();
		req.heros = data;
		network.Request(req);
	}

	public HeroData[] GetHeroesByTrade(TradeType trade)
	{
		return HeroList.Values.Where((HeroData x) => x.Cfg.TradeType == trade).ToArray();
	}

	public void ResetAllHeroesBuyTavernGoodsNum()
	{
		foreach (HeroData value in HeroList.Values)
		{
			value.ResetBuyTavernGoodsNum();
		}
	}

	private void OnHeroArchiveUpdateNotice(HeroArchiveUpdateNotice response)
	{
		if (CanReceiveArchive != null)
		{
			CanReceiveArchive[response.heroDefId] = response.star;
			MessageManager.Instance.Notify(MessageDefines.HeroArchiveUpdate, response);
		}
	}

	private void OnHeroBackpackAddNotice(HeroBackpackAddNotice response)
	{
		foreach (HeroBackpackMeta heroBackpackMeta in response.heroBackpackMetas)
		{
			if (!HeroList.ContainsKey(heroBackpackMeta.heroId))
			{
				continue;
			}
			HeroData heroData = HeroList[heroBackpackMeta.heroId];
			foreach (KeyValuePair<int, long> item in heroBackpackMeta.items)
			{
				heroData.UpdateExploreBag(item.Key, item.Value);
			}
		}
	}

	public bool CanCompose(int id)
	{
		if (HaveHero(id))
		{
			return false;
		}
		CfgHero cfgHero = TbHero.Data(id);
		return itemProxy.GetItemNum(cfgHero.ChipID) >= cfgHero.UnlockChip;
	}

	public void Compose(int id, Action callback = null)
	{
		HeroActiveRequest req = network.GetReq<HeroActiveRequest>();
		req.defId = id;
		network.Request(req, delegate(HeroActiveResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				HeroData heroData = UpdateHeroData(ack.heroMeta);
				callback?.Invoke();
				MessageManager.Instance.Notify(MessageDefines.HeroCompose, heroData);
			}
		});
	}

	public void EnhanceEquipment(long equipId)
	{
		HeroEquipEnhanceRequest req = network.GetReq<HeroEquipEnhanceRequest>();
		req.equipId = equipId;
		network.Request(req, delegate(HeroEquipEnhanceResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				GetHeroData(ack.equipMeta.heroId)?.UpdateEquipment(ack.equipMeta);
				MessageManager.Instance.Notify(MessageDefines.EnhanceEquipment, ack.equipMeta);
			}
		});
	}

	public bool CanEquipPet(int id)
	{
		if (!IsDeployed(id))
		{
			return false;
		}
		return GetHeroData(id).PetID <= 0;
	}

	public bool CanUpStar(int id)
	{
		if (!HaveHero(id))
		{
			return false;
		}
		HeroData heroData = GetHeroData(id);
		if (heroData.Star >= heroData.Cfg.MaxStar)
		{
			return false;
		}
		CfgHeroStar cfgHeroStar = TbHeroStar.Data(heroData.StarCfgId);
		return itemProxy.GetItemNum(heroData.Cfg.ChipID) >= cfgHeroStar.CostValue;
	}

	public void UpStar(int id, bool useGeneral, Action callback = null)
	{
		HeroStarUpRequest req = network.GetReq<HeroStarUpRequest>();
		req.id = id;
		req.useGeneralFragments = useGeneral;
		network.Request(req, delegate(HeroStarUpResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				HeroData heroData = UpdateHeroData(ack.heroMeta);
				callback?.Invoke();
				MessageManager.Instance.Notify(MessageDefines.HeroStarUp, heroData);
				UIManager.Instance.ShowView("Hero/HeroStarUpPage", UIType.Popup, ack);
			}
		});
	}

	public void ReceiveArchivePoint()
	{
		HeroArchiveReceiveRequest req = network.GetReq<HeroArchiveReceiveRequest>();
		network.Request(req, delegate(HeroArchiveReceiveResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				TotalStar = ack.totalStar;
				TotalScore = ack.totalScore;
				Dictionary<int, int> dictionary = new Dictionary<int, int>(CanReceiveArchive);
				CanReceiveArchive.Clear();
				MessageManager.Instance.Notify(MessageDefines.ReceiveArchivePoint, dictionary);
			}
		});
	}

	public void ReceiveArchiveReward(Action callback = null)
	{
		HeroArchiveScoreRewardReceiveRequest req = network.GetReq<HeroArchiveScoreRewardReceiveRequest>();
		network.Request(req, delegate(HeroArchiveScoreRewardReceiveResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				ArchiveProgress = ack.archiveProgress;
				UIUtils.ShowRewards(ack.items);
				callback?.Invoke();
			}
		});
	}

	public void UpgradeArchiveMaster(Action callback = null)
	{
		HeroArchiveUpgradeRequest req = network.GetReq<HeroArchiveUpgradeRequest>();
		network.Request(req, delegate(HeroArchiveUpgradeResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				ArchiveLevel = ack.level;
				callback?.Invoke();
				MessageManager.Instance.Notify(MessageDefines.UpgradeArchiveMaster);
			}
		});
	}

	public void OpenHeroDrawView()
	{
		RequestAllPool(delegate
		{
			UIManager.Instance.ShowView("Hero/HeroDrawPage", UIType.Screen);
		});
	}

	public void RequestAllPool(Action callback = null)
	{
		HeroDrawPoolListRequest req = network.GetReq<HeroDrawPoolListRequest>();
		network.Request(req, delegate(HeroDrawPoolListResponse ack)
		{
			AllPoolList = ack.list;
			callback?.Invoke();
		});
	}

	public void RequestPoolInitData(int poolId, Action callback = null)
	{
		HeroDrawInitRequest req = network.GetReq<HeroDrawInitRequest>();
		req.id = poolId;
		network.Request(req, delegate(HeroDrawInitResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				CurPoolData = ack;
				callback?.Invoke();
			}
		});
	}

	public void DrawHero(int poolId, int num, Action<List<DropViewMeta>> callback = null)
	{
		HeroDrawRequest req = network.GetReq<HeroDrawRequest>();
		req.id = poolId;
		req.num = num;
		req.buy = true;
		network.Request(req, delegate(HeroDrawResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				callback?.Invoke(ack.result);
				MessageManager.Instance.Notify(MessageDefines.DrawHero);
			}
		});
	}

	public void ReceiveDrawPointReward(Action<List<DropViewMeta>> callback = null)
	{
		HeroDrawRequest req = network.GetReq<HeroDrawRequest>();
		req.id = CurPoolData.exchangePoolId;
		req.num = 1;
		req.buy = false;
		network.Request(req, delegate(HeroDrawResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				callback?.Invoke(ack.result);
				MessageManager.Instance.Notify(MessageDefines.ReceiveDrawPointReward);
			}
		});
	}

	public void RequestDeployHero(int heroId, bool deploy, Action callback = null)
	{
		if (IsGathered)
		{
			UIUtils.Tips("集结中无法更换英雄").Forget();
			return;
		}
		HeroDeployRequest req = network.GetReq<HeroDeployRequest>();
		req.id = heroId;
		req.deploy = deploy;
		network.Request(req, delegate(HeroDeployResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				DeployedHeroes = ack.deployedList;
				if (HeroList.TryGetValue(ack.deployMeta.id, out var value))
				{
					value.SetDeployed(ack.deployMeta.deployed);
					value.UpdateHp(ack.deployMeta.hp, Utility.CurrentTime());
					value.SetAreaID(ack.deployMeta.areaId);
					value.status.status = ack.deployMeta.status;
					if (ack.deployMeta.dead)
					{
						value.Dead();
					}
					else
					{
						value.Rebirth();
					}
					MessageManager.Instance.Notify(MessageDefines.DeployHero, new HashSet<int> { ack.deployMeta.id });
				}
				else
				{
					Debug.LogError((object)("Can not find Hero. Id:" + ack.deployMeta.id));
				}
				consumableProxy.OnDeployHero();
				graveyardProxy.OnDeployHero();
				callback?.Invoke();
			}
		});
	}

	public void RequestFastDeployHero(Action callback = null)
	{
		if (IsGathered)
		{
			UIUtils.Tips("集结中无法更换英雄").Forget();
			return;
		}
		HeroFastDeployRequest req = network.GetReq<HeroFastDeployRequest>();
		network.Request(req, delegate(HeroFastDeployResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				DeployedHeroes = ack.deployedList;
				HashSet<int> hashSet = new HashSet<int>();
				foreach (HeroDeployMeta deployMeta in ack.deployMetas)
				{
					HeroData heroData = GetHeroData(deployMeta.id);
					heroData.SetDeployed(deployMeta.deployed);
					heroData.UpdateHp(deployMeta.hp, Utility.CurrentTime());
					heroData.SetAreaID(deployMeta.areaId);
					heroData.status.status = deployMeta.status;
					if (deployMeta.dead)
					{
						heroData.Dead();
					}
					else
					{
						heroData.Rebirth();
					}
					hashSet.Add(deployMeta.id);
				}
				consumableProxy.OnDeployHero();
				graveyardProxy.OnDeployHero();
				MessageManager.Instance.Notify(MessageDefines.DeployHero, hashSet);
				callback?.Invoke();
			}
		});
	}

	public int GetMaxDeployCount()
	{
		return TbGuildLevel.Data(playerProxy.guildLevel).DeployHero;
	}

	public HeroData GetMaxPowerHero()
	{
		HeroData heroData = null;
		foreach (HeroData value in HeroList.Values)
		{
			if (heroData == null || value.CombatPower > heroData.CombatPower)
			{
				heroData = value;
			}
		}
		return heroData;
	}

	private void UpdateCallPool(List<PairInt> weights)
	{
		CallPool = new List<PairInt>();
		int num = weights.Sum((PairInt weight) => weight.value);
		if (num == 0)
		{
			foreach (PairInt weight in weights)
			{
				PairInt pairInt = new PairInt();
				pairInt.key = weight.key;
				pairInt.value = 0;
				CallPool.Add(pairInt);
			}
			return;
		}
		foreach (PairInt weight2 in weights)
		{
			PairInt pairInt2 = new PairInt();
			pairInt2.key = weight2.key;
			if (weight2.value == 0)
			{
				pairInt2.value = 0;
			}
			else
			{
				double num2 = (double)weight2.value / (double)num;
				pairInt2.value = (int)Math.Round(num2 * 10000.0);
			}
			CallPool.Add(pairInt2);
		}
	}

	public void RequestCallHeroInitData(Action callback = null)
	{
		HeroCallInitRequest req = network.GetReq<HeroCallInitRequest>();
		network.Request(req, delegate(HeroCallInitResponse ack)
		{
			UpdateCallPool(ack.callPool);
			CallLevel = ack.level;
			CallExp = ack.exp;
			CallInvalidTime = ack.invalidTime;
			CallRefreshFree = ack.freeRefreshTimes;
			CallMultiply = ack.multipleCall;
			CallDiamond = (ack.originalDiamond, ack.discountDiamond);
			IsSpecialHeroCall = ack.hideButton;
			IsFirstView = ack.firstView;
			callback?.Invoke();
		});
	}

	public void RequestCallHero(bool useDiamond, Action callback = null)
	{
		EnablePopNewHero = false;
		HeroCallRequest req = network.GetReq<HeroCallRequest>();
		req.multipleCall = CallMultiply;
		req.useDiamond = useDiamond;
		network.Request(req, delegate(HeroCallResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				CallResult = ack;
				List<int> list = new List<int>();
				foreach (PairInt item in CallPool)
				{
					if (item.value > 0)
					{
						list.Add(item.key);
					}
				}
				UpdateCallPool(ack.callPool);
				IsCallLvUp = ack.level > CallLevel;
				CallLevel = ack.level;
				CallExp = ack.exp;
				CallInvalidTime = ack.invalidTime;
				CallMultiply = ack.multipleCall;
				CallDiamond = (ack.originalDiamond, ack.discountDiamond);
				IsSpecialHeroCall = ack.hideButton;
				if (!ack.newPool)
				{
					UIManager.Instance.ShowView("Hero/HeroCallingPage", UIType.MsgBox, list);
				}
				else
				{
					UIManager.Instance.ShowView("Hero/HeroCallResultPage", UIType.MsgBox);
					EnablePopNewHero = true;
				}
				callback?.Invoke();
			}
		});
	}

	public void RequestHeroCallRefresh(int type, Action callback = null)
	{
		HeroCallRefreshRequest req = network.GetReq<HeroCallRefreshRequest>();
		req.type = type;
		network.Request(req, delegate(HeroCallRefreshResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				needRefreshTip = true;
				UpdateCallPool(ack.callPool);
				CallRefreshFree = ack.freeRefreshTimes;
				CallMultiply = ack.multipleCall;
				CallInvalidTime = ack.invalidTime;
				CallDiamond = (ack.originalDiamond, ack.discountDiamond);
				IsSpecialHeroCall = ack.hideButton;
				callback?.Invoke();
				MessageManager.Instance.Notify(MessageDefines.RefreshHeroCallView);
			}
		});
	}

	public void RequestHeroReceive(int heroID, Action callback)
	{
		HeroReceiveRequest req = network.GetReq<HeroReceiveRequest>();
		req.heroId = heroID;
		network.Request(req, delegate(HeroReceiveResponse ack)
		{
			if (UIUtils.CatchError(ack.code))
			{
				callback();
			}
		});
	}
}
