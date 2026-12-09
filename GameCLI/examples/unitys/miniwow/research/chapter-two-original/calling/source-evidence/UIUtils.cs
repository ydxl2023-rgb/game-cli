using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using FairyGUI;
using FairyGUI.Utils;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Networking;
using Zombie.Table;
using zfoocs;

namespace Zombie;

public class UIUtils
{
	[Serializable]
	[CompilerGenerated]
	private sealed class _003C_003Ec
	{
		public static readonly _003C_003Ec _003C_003E9 = new _003C_003Ec();

		public static EventCallback0 _003C_003E9__47_0;

		internal void _003COpenNetworkErrorMsgBox_003Eb__47_0()
		{
			SceneManager.Instance.EnterLoginScene();
		}
	}

	public const string Red = "#ff2b2b";

	public const string Green = "#4fec18";

	public const string White = "#ffffff";

	public const string CostNoMeetRed = "#e93c35";

	public const string CostMeetGreen = "#206100";

	private const int TipOffset = 0;

	private const long msPerSecond = 1000L;

	private const long msPerMinute = 60000L;

	private const long msPerHour = 3600000L;

	private const long msPerDay = 86400000L;

	private static readonly Dictionary<string, Texture2D> wxAvatarCache = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, UniTaskCompletionSource<Texture2D>> wxAvatarTasks = new Dictionary<string, UniTaskCompletionSource<Texture2D>>();

	private static float unitsPerPixel => StageCamera.main.orthographicSize * 2f / 1560f;

	public static void SetGLoader(UIView view, GComponent com, string loaderName, string imagePath)
	{
		GObject child = com.GetChild(loaderName);
		SetGLoader(view, child, loaderName, imagePath);
	}

	public static void SetGLoader(UIView view, GObject loaderObj, string loaderName, string imagePath)
	{
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		string icon = "Assets/Data/UI/" + imagePath;
		if (loaderObj == null)
		{
			Debug.LogError((object)("SetGLoader : " + loaderName + " Is Null."));
			return;
		}
		GLoader asLoader = loaderObj.asLoader;
		if (asLoader == null)
		{
			Debug.LogError((object)(loaderName + " type is not GLoader."));
			return;
		}
		((GObject)asLoader).icon = icon;
		view?.CollectGLoader(asLoader);
		if (!(loaderName.ToLower() == "bgloader"))
		{
			return;
		}
		asLoader.autoSize = false;
		asLoader.fill = (FillType)4;
		((GObject)asLoader).pivot = Vector2.one * 0.5f;
		((GObject)asLoader).pivotAsAnchor = true;
		asLoader.align = (AlignType)1;
		asLoader.verticalAlign = (VertAlignType)1;
		((GObject)asLoader).xy = new Vector2(((GObject)asLoader).width / 2f, ((GObject)asLoader).height / 2f);
		if (Screen.width < Screen.height)
		{
			float num = 720f * (float)Screen.height / (float)Screen.width;
			if (num < 1560f)
			{
				((GObject)asLoader).width = ((GObject)GRoot.inst).width;
				((GObject)asLoader).height = ((GObject)GRoot.inst).width * 2.1666667f;
			}
			else
			{
				((GObject)asLoader).width = num * 0.46153846f;
				((GObject)asLoader).height = num;
			}
		}
		else
		{
			float num2 = (((GObject)asLoader).width = 1560f * (float)Screen.width / (float)Screen.height);
			((GObject)asLoader).height = num2 * 0.46153846f;
		}
	}

	public static void SetGLoader(UIView view, GLoader loader, string imagePath, Vector2 originSize)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		string icon = "Assets/Data/UI/" + imagePath;
		((CustomLoader)(object)loader).originSize = originSize;
		((GObject)loader).icon = icon;
		view?.CollectGLoader(loader);
	}

	public static void FitWidthByScale(GObject com)
	{
		float num = ((GObject)GRoot.inst).width / (float)com.sourceWidth;
		com.SetScale(num, num);
	}

	public static string Language(string id)
	{
		CfgLanguage cfgLanguage = TbLanguage.Data(id);
		if (cfgLanguage != null)
		{
			return cfgLanguage.SimpleChinese;
		}
		return id;
	}

	public static string Language(string id, params object[] param)
	{
		CfgLanguage cfgLanguage = TbLanguage.Data(id);
		string result = string.Empty;
		if (cfgLanguage != null)
		{
			try
			{
				result = string.Format(cfgLanguage.SimpleChinese, param);
			}
			catch (Exception ex)
			{
				Debug.LogError((object)ex);
			}
			return result;
		}
		try
		{
			result = string.Format(id, param);
		}
		catch (Exception ex2)
		{
			Debug.LogError((object)ex2);
		}
		return result;
	}

	public static Vector2 GetPoupPosition(GObject popup)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		Vector2 val = ((GObject)GRoot.inst).GlobalToLocal(Stage.inst.touchPosition);
		float num = val.x;
		bool flag = false;
		if (num + popup.width > ((GObject)GRoot.inst).width)
		{
			num -= popup.width;
			flag = true;
		}
		num = ((num < popup.width / 2f) ? (num + 0f) : (flag ? (num - 0f) : (num - popup.width / 2f)));
		float num2 = val.y;
		bool flag2 = false;
		if (num2 + popup.height > ((GObject)GRoot.inst).height)
		{
			flag2 = true;
			num2 -= popup.height;
		}
		if (num2 > popup.height + 0f)
		{
			if (!flag2)
			{
				num2 = num2 - popup.height - 0f;
			}
		}
		else
		{
			num2 += 0f;
		}
		return new Vector2((float)Mathf.RoundToInt(num), (float)Mathf.RoundToInt(num2));
	}

	public static string FormatNum(double num, bool isInt = true)
	{
		double num2 = Math.Abs(num);
		if (num2 >= 10000.0 && num2 < 100000000.0)
		{
			double num3 = Math.Floor(num2 / 1000.0) / 10.0;
			if (num < 0.0)
			{
				num3 = 0.0 - num3;
			}
			return Language("Res_wan", num3.ToString("F1"));
		}
		if (num2 >= 100000000.0 && num2 < 1000000000000.0)
		{
			double num4 = Math.Floor(num2 / 10000000.0) / 10.0;
			if (num < 0.0)
			{
				num4 = 0.0 - num4;
			}
			return Language("Res_yi", num4.ToString("F1"));
		}
		if (num2 >= 1000000000000.0)
		{
			double num5 = Math.Floor(num2 / 100000000000.0) / 10.0;
			if (num < 0.0)
			{
				num5 = 0.0 - num5;
			}
			return Language("Res_zhao", num5.ToString("F1"));
		}
		if (isInt)
		{
			return ((long)num).ToString();
		}
		return num.ToString("F1");
	}

	public static Vector2 GetUIPos(Vector3 worldPos, Camera camera = null)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		Camera val = camera ?? CameraController.Instance.GetActiveCamera();
		if (!Object.op_Implicit((Object)(object)val))
		{
			return Vector2.zero;
		}
		Vector3 val2 = val.WorldToScreenPoint(worldPos);
		val2.y = (float)Screen.height - val2.y;
		return ((GObject)GRoot.inst).GlobalToLocal(Vector2.op_Implicit(val2));
	}

	public static Vector2 UIGlobalPos(GObject obj)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		return ((GObject)GRoot.inst).GlobalToLocal(obj.LocalToGlobal(Vector2.zero));
	}

	public static async UniTaskVoid Tips(string content)
	{
		UITipsBar obj = await UIManager.Instance.ShowComponent<UITipsBar>("Common/TipsBarCom", null, Array.Empty<object>());
		UIManager.SetAdaptiveCom((GComponent)(object)obj);
		UIManager.SetLayer((GComponent)(object)obj, UIManager.GetLayerByUIType(UIType.Top) + 500 - 1);
		obj.SetContent(content);
	}

	public static void ShowRewards(List<DropItemMeta> rewards, Action onClose = null)
	{
		if (rewards != null && rewards.Count != 0)
		{
			UIManager.Instance.CloseView("Common/RewardPage");
			UIManager.Instance.ShowView("Common/RewardPage", UIType.Popup, rewards, ShowRewardType.Item, onClose);
		}
	}

	public static void ShowRewards(List<DropItemMeta> rewards, ShowRewardType showRewardType, Action onClose = null)
	{
		if (rewards != null && rewards.Count != 0)
		{
			UIManager.Instance.CloseView("Common/RewardPage");
			UIManager.Instance.ShowView("Common/RewardPage", UIType.Popup, rewards, showRewardType, onClose);
		}
	}

	public static GObject GetComByPath(string path, bool isForceTop = false)
	{
		string[] array = path.Split('/');
		if (array.Length > 1)
		{
			UIView view = UIManager.Instance.GetView(array[0] + "/" + array[1]);
			if (view != null)
			{
				if (isForceTop)
				{
					if (UIManager.Instance.GetTopView(view.GetUIType()) == view)
					{
						GComponent val = view.GetGCom();
						for (int i = 2; i < array.Length - 1; i++)
						{
							if (val != null)
							{
								GObject childCom = GetChildCom(val, array[i]);
								if (childCom == null)
								{
									return null;
								}
								val = childCom.asCom;
							}
						}
						if (val != null)
						{
							return GetChildCom(val, array[array.Length - 1]);
						}
						return null;
					}
					return null;
				}
				GComponent val2 = view.GetGCom();
				for (int j = 2; j < array.Length - 1; j++)
				{
					if (val2 != null)
					{
						val2 = GetChildCom(val2, array[j]).asCom;
					}
				}
				if (val2 != null)
				{
					return GetChildCom(val2, array[array.Length - 1]);
				}
				return null;
			}
		}
		return null;
	}

	private static GObject GetChildCom(GComponent com, string match)
	{
		if (int.TryParse(match, out var result))
		{
			GList val = (GList)(object)((com is GList) ? com : null);
			if (val != null)
			{
				if (((GComponent)val).numChildren > 0)
				{
					val.ScrollToView(result);
					int num = val.ItemIndexToChildIndex(result);
					return ((GComponent)val).GetChildAt(num);
				}
				return null;
			}
			return com.GetChild(match);
		}
		return com.GetChild(match);
	}

	public static bool CatchError(int errorCode)
	{
		if (errorCode == 0)
		{
			return true;
		}
		string text = Language($"Error_Message_{errorCode}");
		Tips(text);
		Debug.LogError((object)text);
		return false;
	}

	public static void ShowErrorCodePage(int errorCode)
	{
		if (errorCode != 0)
		{
			UICommonCheck.CheckParams checkParams = new UICommonCheck.CheckParams();
			checkParams.contentTxt = Language($"Error_Message_{errorCode}");
			checkParams.onlyConfirm = true;
			UIManager.Instance.ShowView("Common/CommonCheckBox2", UIType.MsgBox, checkParams);
		}
	}

	public static async UniTask<EffectBehaviour> ShowUIEffect(string name, GGraph com, bool isAutoRelease = true, Action onFinish = null, bool cloneMat = false)
	{
		return await ShowUIEffect(name, com, Vector3.zero, Vector3.zero, Vector3.one, isAutoRelease, onFinish, cloneMat);
	}

	public static async UniTask<EffectBehaviour> ShowUIEffect(string name, GGraph com, Vector3 pos, Vector3 rot, Vector3 scale, bool isAutoRelease = true, Action onFinish = null, bool cloneMat = false)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		EffectBehaviour effectBehaviour = await EffectManager.Instance.CreateEffect(name, isAutoRelease);
		if (com != null && ((GObject)com).displayObject != null)
		{
			DisplayObject displayObject = ((GObject)com).displayObject;
			GoWrapper val = (GoWrapper)(object)((displayObject is GoWrapper) ? displayObject : null);
			if (val != null)
			{
				GameObject wrapTarget = val.wrapTarget;
				if ((Object)(object)wrapTarget != (Object)null)
				{
					EffectBehaviour component = wrapTarget.GetComponent<EffectBehaviour>();
					if ((Object)(object)component != (Object)null)
					{
						EffectManager.Instance.DisposeEffect(component);
					}
				}
				val.SetWrapTarget(((Component)effectBehaviour).gameObject, cloneMat);
			}
			else
			{
				GoWrapper val2 = new GoWrapper();
				val2.SetWrapTarget(((Component)effectBehaviour).gameObject, cloneMat);
				com.SetNativeObject((DisplayObject)(object)val2);
			}
			((Component)effectBehaviour).transform.localPosition = pos;
			((Component)effectBehaviour).transform.localRotation = Quaternion.Euler(rot);
			float num = 1f / unitsPerPixel;
			((Component)effectBehaviour).transform.localScale = scale * num;
			ApplyGraphScaleToDisplayObject((GObject)(object)com);
			effectBehaviour.Play(delegate
			{
				if (((GObject)com).displayObject != null)
				{
					DisplayObject displayObject2 = ((GObject)com).displayObject;
					GoWrapper val3 = (GoWrapper)(object)((displayObject2 is GoWrapper) ? displayObject2 : null);
					if (val3 != null)
					{
						val3.wrapTarget = null;
					}
					onFinish?.Invoke();
				}
			});
		}
		return effectBehaviour;
	}

	internal static void ApplyGraphScaleToDisplayObject(GObject com)
	{
		if (com.displayObject != null)
		{
			com.displayObject.SetScale(com.scaleX, com.scaleY);
		}
	}

	public static void DestroyUIEffect(GGraph com)
	{
		if (((GObject)com).displayObject == null)
		{
			return;
		}
		DisplayObject displayObject = ((GObject)com).displayObject;
		GoWrapper val = (GoWrapper)(object)((displayObject is GoWrapper) ? displayObject : null);
		if (val == null || ((DisplayObject)val).isDisposed)
		{
			return;
		}
		GameObject wrapTarget = val.wrapTarget;
		if ((Object)(object)wrapTarget != (Object)null)
		{
			EffectBehaviour component = wrapTarget.GetComponent<EffectBehaviour>();
			if ((Object)(object)component != (Object)null)
			{
				EffectManager.Instance.DisposeEffect(component);
			}
		}
		val.wrapTarget = null;
	}

	public static async UniTask<GameObject> ShowSpine(string name, GGraph com, CancellationTokenSource cts = null)
	{
		return await ShowSpine(name, com, Vector3.zero, Vector3.zero, Vector3.one, "", loop: false, null, cts);
	}

	public static async UniTask<GameObject> ShowSpine(string name, GGraph com, Vector3 pos, Vector3 rot, Vector3 scale, string animationName = "", bool loop = false, TrackEntryDelegate callback = null, CancellationTokenSource cts = null)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		DisplayObject displayObject = ((GObject)com).displayObject;
		GoWrapper wrapper = (GoWrapper)(object)((displayObject is GoWrapper) ? displayObject : null);
		if (wrapper == null)
		{
			wrapper = new GoWrapper();
			com.SetNativeObject((DisplayObject)(object)wrapper);
		}
		GameObject val;
		if (((GObject)com).data is string text && text == name)
		{
			val = wrapper.wrapTarget;
		}
		else
		{
			((GObject)com).data = name;
			if ((Object)(object)wrapper.wrapTarget != (Object)null)
			{
				Object.Destroy((Object)(object)wrapper.wrapTarget);
				wrapper.wrapTarget = null;
			}
			GameObject val2 = await ResourceManager.Instance.LoadAsync<GameObject>("Assets/Data/Spines/" + name + ".prefab", 0u, isManualUnload: false, canCancel: true, cts);
			if (!(((GObject)com).data is string text2) || text2 != name)
			{
				return null;
			}
			if (((GObject)com).isDisposed)
			{
				((GObject)com).data = null;
				return null;
			}
			val = Object.Instantiate<GameObject>(val2);
		}
		val.transform.localPosition = pos;
		val.transform.localRotation = Quaternion.Euler(rot);
		float num = 1f / unitsPerPixel;
		val.transform.localScale = scale * num;
		wrapper.wrapTarget = val;
		ApplyGraphScaleToDisplayObject((GObject)(object)com);
		if (animationName != "")
		{
			val.GetComponentInChildren<SkeletonAnimation>().AnimationState.SetAnimation(0, animationName, loop).Complete += callback;
		}
		return val;
	}

	public static void ShowHeroSpine(CfgHero heroCfg, GGraph com, string anim = "idle")
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		ShowSpine(heroCfg.FightModel[0], com, Vector3.zero, Vector3.zero, Vector3.one, anim, loop: true).Forget();
	}

	public static void DestroySpine(GGraph com)
	{
		((GObject)com).data = null;
		DisplayObject displayObject = ((GObject)com).displayObject;
		GoWrapper val = (GoWrapper)(object)((displayObject is GoWrapper) ? displayObject : null);
		if (val != null)
		{
			GameObject wrapTarget = val.wrapTarget;
			if ((Object)(object)wrapTarget != (Object)null)
			{
				Object.Destroy((Object)(object)wrapTarget);
			}
			val.wrapTarget = null;
		}
	}

	public static string FormatTime(long ms, int digit = 0)
	{
		if (ms < 0)
		{
			ms = 0L;
		}
		long num = ms / 86400000;
		long num2 = ms / 3600000 % 24;
		long num3 = ms / 60000 % 60;
		long num4 = ms / 1000 % 60;
		if (num > 0 || digit == 4)
		{
			return $"{num}天{num2:D2}:{num3:D2}:{num4:D2}";
		}
		if (num2 > 0 || digit == 3)
		{
			return $"{num2:D2}:{num3:D2}:{num4:D2}";
		}
		return $"{num3:D2}:{num4:D2}";
	}

	public static string FormatTime2(long ms, int digit = 0)
	{
		if (ms < 0)
		{
			ms = 0L;
		}
		long num = ms / 86400000;
		long num2 = ms / 3600000 % 24;
		long num3 = ms / 60000 % 60;
		long num4 = ms / 1000 % 60;
		if (num > 0 || digit == 4)
		{
			return $"{num}天{num2}小时{num3}分{num4}秒";
		}
		if (num2 > 0 || digit == 3)
		{
			return $"{num2}小时{num3}分{num4}秒";
		}
		if (num3 > 0 || digit == 2)
		{
			return $"{num3}分{num4}秒";
		}
		return $"{num4}秒";
	}

	public static string FormatTime3(long ms)
	{
		if (ms <= 0)
		{
			ms = 0L;
		}
		if (ms >= 86400000)
		{
			long num = (ms + 86400000 - 1) / 86400000;
			return $"{num}天";
		}
		if (ms >= 3600000)
		{
			long num2 = (ms + 3600000 - 1) / 3600000;
			return $"{num2}小时";
		}
		if (ms >= 60000)
		{
			long num3 = (ms + 60000 - 1) / 60000;
			return $"{num3}分钟";
		}
		long num4 = (ms + 1000 - 1) / 1000;
		return $"{num4}秒";
	}

	public static async UniTask<T> ShowArrowsBubble<T>(string name, GObject target, Vector2 offset, UIArrowsBubble.Direction direction = UIArrowsBubble.Direction.UpOrDown, bool middle = false) where T : UIArrowsBubble
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		UIArrowsBubbleView uIArrowsBubbleView = await UIManager.Instance.ShowComponent<UIArrowsBubbleView>("Common/ArrowsBubblePage", null, Array.Empty<object>());
		((GObject)uIArrowsBubbleView).MakeFullScreen();
		((GObject)uIArrowsBubbleView).sortingOrder = UIManager.Instance.GetSortingOrder(UIType.Top);
		T obj = await UIManager.Instance.ShowComponent<T>(name, (GComponent)(object)uIArrowsBubbleView, Array.Empty<object>());
		obj?.Show(target, offset, direction, middle);
		return obj;
	}

	public static async UniTask<UICommonShowRewardListCom> OpenShowRewardListBubble(GObject obj, List<KeyValuePair<int, int>> reward)
	{
		UICommonShowRewardListCom obj2 = await ShowArrowsBubble<UICommonShowRewardListCom>("Common/CommonShowRewardListCom", obj, new Vector2(obj.width / 2f, 0f));
		obj2.Refresh(reward);
		return obj2;
	}

	public static string GetColoredTxt(long value)
	{
		if (value > 0)
		{
			return string.Format("[color={0}]+{1}[/color]", "#4fec18", value);
		}
		if (value < 0)
		{
			return string.Format("[color={0}]{1}[/color]", "#ff2b2b", value);
		}
		return string.Empty;
	}

	public static string GetPayTxt(PayItemMeta meta)
	{
		if (meta.limitType == 1)
		{
			return "每日限购：";
		}
		if (meta.limitType == 0)
		{
			return "限购：";
		}
		return string.Empty;
	}

	public static string AddColoredRichTxt(string text, string color)
	{
		return "[color=" + color + "]" + text + "[/color]";
	}

	public static string GetAttrColorByQuality(QualityType quality)
	{
		string empty = string.Empty;
		return quality switch
		{
			QualityType.Ordinary => "#27130c", 
			QualityType.HighQuality => "#206100", 
			QualityType.Elite => "#004a79", 
			QualityType.Rare => "#a506bd", 
			QualityType.Epic => "#c04800", 
			_ => "#27130c", 
		};
	}

	public static string AddRichTextIconUrl(string iconUrl, int width = 0, int height = 0)
	{
		if (width <= 0 || height <= 0)
		{
			return "<img src='" + iconUrl + "'/>";
		}
		return $"<img src='{iconUrl}' width='{width}' height='{height}'/>";
	}

	public static async UniTaskVoid OpenNetworkErrorMsgBox(string content)
	{
		UIManager.Instance.CloseView("Loading/TimeoutPage");
		UICommonCheck obj = (await UIManager.Instance.ShowViewAwait("Common/CommonCheckBox", UIType.MsgBox)) as UICommonCheck;
		string confirmTxt = Language("Btn_Confirm");
		string cancelTxt = Language("Btn_Cancel");
		string empty = string.Empty;
		object obj2 = _003C_003Ec._003C_003E9__47_0;
		if (obj2 == null)
		{
			EventCallback0 val = delegate
			{
				SceneManager.Instance.EnterLoginScene();
			};
			_003C_003Ec._003C_003E9__47_0 = val;
			obj2 = (object)val;
		}
		obj.Set(content, confirmTxt, cancelTxt, empty, showCheck: false, onlyConfirm: true, (EventCallback0)obj2);
	}

	public static void OnClickTxtDescLink(EventContext context)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected O, but got Unknown
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Invalid comparison between Unknown and I4
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected O, but got Unknown
		string href = (string)context.data;
		GRichTextField txt = (GRichTextField)context.sender;
		SelectionShape val = null;
		for (int i = 0; i < txt.richTextField.htmlElementCount; i++)
		{
			HtmlElement htmlElementAt = txt.richTextField.GetHtmlElementAt(i);
			if ((int)htmlElementAt.type == 1 && htmlElementAt.GetString("href") == href && htmlElementAt.htmlObject != null)
			{
				val = (SelectionShape)htmlElementAt.htmlObject.displayObject;
				break;
			}
		}
		if (val != null)
		{
			Rect val2 = val.rects[0];
			Vector2 offset = new Vector2(((Rect)(ref val2)).x + ((Rect)(ref val2)).width / 2f, ((Rect)(ref val2)).y);
			UniTask.Void(async delegate
			{
				(await ShowArrowsBubble<UICommonDescBubble>("Common/CommonDescBubble", (GObject)(object)txt, offset, UIArrowsBubble.Direction.Up)).Refresh(Language(href));
			});
		}
	}

	public static string GetAttributeName(int attrId, bool showTrade = true)
	{
		CfgAttribute cfgAttribute = TbAttribute.Data(attrId);
		if (cfgAttribute == null)
		{
			return string.Empty;
		}
		return GetAttributeName(cfgAttribute, showTrade);
	}

	public static string GetAttributeName(CfgAttribute attrCfg, bool showTrade = true)
	{
		CfgTotalAttribute cfgTotalAttribute = TbTotalAttribute.Data(attrCfg.AttributeType);
		if (showTrade && attrCfg.Trade != TradeType.Common)
		{
			return HeroProxy.GetTradeName(attrCfg.Trade) + Language(cfgTotalAttribute.Name);
		}
		return Language(cfgTotalAttribute.Name);
	}

	public static void BindListItemRedDot(GList list, int[] redDotIDList)
	{
		for (int i = 0; i < redDotIDList.Length; i++)
		{
			BindListItemRedDot(list, i, redDotIDList[i]);
		}
	}

	public static void BindListItemRedDot(GList list, int index, int redDotID)
	{
		GComponent asCom = ((GComponent)list).GetChildAt(index).asCom;
		GObject val = asCom.GetChild("RedDot") ?? asCom.GetChild("redDot");
		if (val != null)
		{
			UIRedDot uiRedDot = val as UIRedDot;
			RedDotManager.inst.Bind(redDotID, uiRedDot);
		}
	}

	public static void UnbindListItemRedDot(GList list)
	{
		for (int i = 0; i < ((GComponent)list).numChildren; i++)
		{
			GComponent asCom = ((GComponent)list).GetChildAt(i).asCom;
			UIRedDot uIRedDot = (UIRedDot)(object)((asCom != null) ? asCom.GetChild("redDot") : null);
			if (uIRedDot != null)
			{
				RedDotManager.inst.Unbind(uIRedDot);
			}
		}
	}

	public static void CleanWXAvatarCache()
	{
		foreach (Texture2D value in wxAvatarCache.Values)
		{
			if ((Object)(object)value != (Object)null)
			{
				Object.Destroy((Object)(object)value);
			}
		}
		wxAvatarCache.Clear();
	}

	public static void SetPlatformAvatarByUrl(GComponent com, string loaderName, string url, UIView view = null)
	{
		if (com == null)
		{
			Debug.LogError((object)("SetPlatformAvatarByUrl : " + loaderName + " Is Null."));
			return;
		}
		GObject child = com.GetChild(loaderName);
		SetPlatformAvatarByUrl((child != null) ? child.asLoader : null, url, view);
	}

	public static void SetPlatformAvatarByUrl(GLoader loader, string url, UIView view = null)
	{
		if (loader == null)
		{
			Debug.LogError((object)"SetPlatformAvatarByUrl : loader Is Null.");
		}
		else if (!string.IsNullOrEmpty(url))
		{
			SetWXAvatarAsync(view, loader, url).Forget();
		}
	}

	private static async UniTaskVoid SetWXAvatarAsync(UIView view, GLoader loader, string url)
	{
		try
		{
			Texture2D val = await GetWXAvatarTexture(url);
			if (!((Object)(object)val == (Object)null) && !((GObject)loader).isDisposed)
			{
				NTexture val2 = new NTexture((Texture)(object)val);
				val2.destroyMethod = (DestroyMethod)2;
				loader.texture = val2;
				view?.CollectGLoader(loader);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)("SetPlatformAvatar error : " + ex));
		}
	}

	private static async UniTask<Texture2D> GetWXAvatarTexture(string url)
	{
		if (wxAvatarCache.TryGetValue(url, out var value))
		{
			return value;
		}
		if (wxAvatarTasks.TryGetValue(url, out var value2))
		{
			return await value2.Task;
		}
		UniTaskCompletionSource<Texture2D> tcs = new UniTaskCompletionSource<Texture2D>();
		wxAvatarTasks.Add(url, tcs);
		try
		{
			UnityWebRequest www = UnityWebRequestTexture.GetTexture(url);
			await www.SendWebRequest();
			if ((int)www.result != 1)
			{
				Debug.LogError((object)("SetPlatformAvatar : download avatar failed. " + www.error));
				tcs.TrySetResult(null);
				return null;
			}
			Texture2D content = DownloadHandlerTexture.GetContent(www);
			CacheWXAvatar(url, content);
			tcs.TrySetResult(content);
			return content;
		}
		finally
		{
			wxAvatarTasks.Remove(url);
		}
	}

	private static void CacheWXAvatar(string url, Texture2D texture)
	{
		if (!((Object)(object)texture == (Object)null) && !wxAvatarCache.ContainsKey(url))
		{
			wxAvatarCache.Add(url, texture);
		}
	}
}
