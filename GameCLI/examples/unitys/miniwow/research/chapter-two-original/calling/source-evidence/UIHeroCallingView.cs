using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using FairyGUI;
using UnityEngine;
using Zombie.Table;

namespace Zombie;

public class UIHeroCallingView : UIView
{
	private GObject bg;

	private GComponent[] heroComs = (GComponent[])(object)new GComponent[3];

	private GGraph lightGraph;

	private Controller countCtrl;

	private HeroProxy heroProxy;

	private int resultHero;

	private bool isNewHero;

	private int fragment;

	private List<int> heroes;

	private Vector2[] lightsPos;

	private float cycleBaseDuration = 0.6f;

	private float minSpeedMultiplier = 0.12f;

	private float maxSpeedMultiplier = 1.8f;

	private int fastCycles = 6;

	private int slowDownCycles = 1;

	private int targetIndex;

	private GComponent targetCom;

	private Sequence seq;

	public override void OnInitialize()
	{
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected O, but got Unknown
		base.OnInitialize();
		heroProxy = (HeroProxy)ProxyManager.Instance.GetProxy("Hero");
		bg = gcom.GetChild("bg");
		for (int i = 0; i < heroComs.Length; i++)
		{
			heroComs[i] = gcom.GetChild($"hero_{i}").asCom;
		}
		lightGraph = gcom.GetChild("lightGraph").asGraph;
		countCtrl = gcom.GetController("count");
		bg.onClick.Add((EventCallback0)delegate
		{
			UIManager.Instance.CloseView(GetViewName());
		});
	}

	public override void OnShow(params object[] values)
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		base.OnShow(values);
		heroes = (List<int>)values[0];
		resultHero = heroProxy.CallResult.heroId;
		isNewHero = heroProxy.CallResult.newHero;
		fragment = heroProxy.CallResult.fragmentNum;
		countCtrl.selectedIndex = ((heroes.Count != 3) ? 1 : 0);
		lightsPos = (Vector2[])(object)new Vector2[heroes.Count];
		for (int i = 0; i < lightsPos.Length; i++)
		{
			lightsPos[i] = ((GObject)heroComs[i]).xy;
		}
		for (int j = 0; j < heroes.Count; j++)
		{
			CfgHero cfgHero = TbHero.Data(heroes[j]);
			GComponent obj = heroComs[j];
			obj.GetChild("heroIcon").asLoader.url = cfgHero.BodyIcon;
			obj.GetController("quality").selectedIndex = (int)cfgHero.HeroQuality;
			obj.GetController("gray").selectedIndex = 0;
			GGraph asGraph = obj.GetChild("qualityGraph").asGraph;
			UIUtils.ShowUIEffect($"e_zhaomu_beiguang_{(int)cfgHero.HeroQuality}", asGraph).Forget();
		}
		targetIndex = heroes.FindIndex((int x) => x == resultHero);
		targetCom = heroComs[targetIndex];
		Play().Forget();
	}

	public override void OnHide()
	{
		base.OnHide();
		Sequence obj = seq;
		if (obj != null)
		{
			TweenExtensions.Kill((Tween)(object)obj, false);
		}
		seq = null;
		UIUtils.DestroyUIEffect(lightGraph);
		GGraph asGraph = targetCom.GetChild("bgGraph").asGraph;
		GGraph asGraph2 = targetCom.GetChild("qualityGraph").asGraph;
		UIUtils.DestroyUIEffect(asGraph);
		UIUtils.DestroyUIEffect(asGraph2);
		UIManager.Instance.ShowView("Hero/HeroCallResultPage", UIType.MsgBox);
		heroProxy.EnablePopNewHero = true;
	}

	private async UniTaskVoid Play()
	{
		((GObject)lightGraph).xy = ((GObject)GRoot.inst).size / 2f;
		await UIUtils.ShowUIEffect("e_zhaomu_dengguang_1", lightGraph);
		if (((GObject)gcom).visible)
		{
			DoLooping();
		}
	}

	private void DoLooping()
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Expected O, but got Unknown
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Expected O, but got Unknown
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Expected O, but got Unknown
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Expected O, but got Unknown
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Expected O, but got Unknown
		seq = DOTween.Sequence();
		TweenSettingsExtensions.AppendInterval(seq, 2f);
		TweenSettingsExtensions.AppendCallback(seq, (TweenCallback)delegate
		{
			UIUtils.ShowUIEffect("e_zhaomu_choukaguang_1", lightGraph).Forget();
		});
		int num = fastCycles * lightsPos.Length;
		for (int num2 = 0; num2 < num; num2++)
		{
			float num3 = (float)num2 / (float)num;
			num3 = 1f - Mathf.Pow(1f - num3, 5f);
			float num4 = cycleBaseDuration * Mathf.Lerp(1f, minSpeedMultiplier, num3);
			int index = num2 % lightsPos.Length;
			Vector2 pos = lightsPos[index];
			if (num2 > 0)
			{
				TweenSettingsExtensions.AppendInterval(seq, num4);
			}
			TweenSettingsExtensions.AppendCallback(seq, (TweenCallback)delegate
			{
				//IL_000c: Unknown result type (might be due to invalid IL or missing references)
				((GObject)lightGraph).xy = pos;
				((GObject)lightGraph).InvalidateBatchingState();
				for (int i = 0; i < lightsPos.Length; i++)
				{
					heroComs[i].GetController("gray").selectedIndex = ((i != index) ? 1 : 0);
				}
			});
		}
		int num5 = slowDownCycles * lightsPos.Length + targetIndex;
		for (int num6 = 0; num6 <= num5; num6++)
		{
			float num7 = (float)num6 / (float)num5;
			num7 *= num7;
			float num8 = Mathf.Lerp(cycleBaseDuration * minSpeedMultiplier, cycleBaseDuration * maxSpeedMultiplier, num7);
			int index2 = num6 % lightsPos.Length;
			Vector2 pos2 = lightsPos[index2];
			TweenSettingsExtensions.AppendInterval(seq, num8);
			TweenSettingsExtensions.AppendCallback(seq, (TweenCallback)delegate
			{
				//IL_000c: Unknown result type (might be due to invalid IL or missing references)
				((GObject)lightGraph).xy = pos2;
				((GObject)lightGraph).InvalidateBatchingState();
				for (int i = 0; i < lightsPos.Length; i++)
				{
					heroComs[i].GetController("gray").selectedIndex = ((i != index2) ? 1 : 0);
				}
			});
		}
		TweenSettingsExtensions.AppendInterval(seq, 1f);
		TweenSettingsExtensions.AppendCallback(seq, (TweenCallback)delegate
		{
			UIUtils.ShowUIEffect("e_zhaomu_baokai_1", lightGraph).Forget();
		});
		TweenSettingsExtensions.AppendInterval(seq, 1f);
		TweenSettingsExtensions.AppendCallback(seq, (TweenCallback)delegate
		{
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_0075: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			GGraph asGraph = targetCom.GetChild("bgGraph").asGraph;
			GGraph asGraph2 = targetCom.GetChild("qualityGraph").asGraph;
			int heroQuality = (int)TbHero.Data(resultHero).HeroQuality;
			UIUtils.ShowUIEffect($"e_zhaomu_chouzhongguang_{heroQuality}", asGraph2).Forget();
			UIUtils.ShowUIEffect("e_zhaomu_dibuguanghuan_1", asGraph, new Vector3(0f, 0f, 100f), Vector3.zero, Vector3.one).Forget();
		});
		TweenSettingsExtensions.AppendInterval(seq, 3f);
		TweenSettingsExtensions.OnComplete<Sequence>(seq, (TweenCallback)delegate
		{
			UIManager.Instance.CloseView(GetViewName());
			seq = null;
		});
	}
}
