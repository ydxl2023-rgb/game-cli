using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zombie;

public class EffectBehaviour : MonoBehaviour
{
	private Action onFinish;

	private bool isLoop;

	private bool isAutoRelease;

	private float maxTime;

	private float startTime;

	private bool isPause;

	private List<ParticleSystem> psList = new List<ParticleSystem>();

	private bool isInited;

	private float speed;

	private float deltaTime;

	public string effectName;

	public bool isInPool;

	public void Initialize(bool isAutoRelease)
	{
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		ResetData();
		this.isAutoRelease = isAutoRelease;
		if (isInited)
		{
			return;
		}
		isInited = true;
		isLoop = false;
		maxTime = 0f;
		psList = new List<ParticleSystem>();
		if (((Component)this).gameObject.transform.childCount > 0)
		{
			psList.AddRange(((Component)this).gameObject.GetComponentsInChildren<ParticleSystem>());
		}
		ParticleSystem component = ((Component)this).gameObject.GetComponent<ParticleSystem>();
		if (Object.op_Implicit((Object)(object)component))
		{
			psList.Add(component);
		}
		foreach (ParticleSystem ps in psList)
		{
			ps.Stop();
			MainModule main = ps.main;
			if (((MainModule)(ref main)).loop)
			{
				isLoop = true;
			}
			main = ps.main;
			MinMaxCurve startLifetime = ((MainModule)(ref main)).startLifetime;
			float constantMax = ((MinMaxCurve)(ref startLifetime)).constantMax;
			main = ps.main;
			startLifetime = ((MainModule)(ref main)).startLifetime;
			float num = Mathf.Max(constantMax, ((MinMaxCurve)(ref startLifetime)).constantMin);
			main = ps.main;
			float num2 = ((MainModule)(ref main)).startDelayMultiplier + num;
			main = ps.main;
			float num3 = num2 + ((MainModule)(ref main)).duration;
			if (num3 > maxTime)
			{
				maxTime = num3;
			}
		}
	}

	public void ResetData()
	{
		isAutoRelease = false;
		onFinish = null;
		startTime = -1f;
		isPause = false;
		speed = 1f;
	}

	public void Play(Action onFinish = null)
	{
		startTime = 0.0001f;
		isPause = false;
		foreach (ParticleSystem ps in psList)
		{
			ps.Play();
		}
		if (onFinish != null)
		{
			this.onFinish = onFinish;
		}
	}

	public void Stop()
	{
		startTime = -1f;
		foreach (ParticleSystem ps in psList)
		{
			ps.Stop();
		}
		onFinish?.Invoke();
	}

	public void Pause()
	{
		isPause = true;
	}

	public void SetSpeed(float speed)
	{
		this.speed = speed;
	}

	public bool IsLoop()
	{
		return isLoop;
	}

	private void Update()
	{
		float num = (isPause ? 0f : speed);
		float num2 = Time.deltaTime * num;
		foreach (ParticleSystem ps in psList)
		{
			ps.Simulate(num2, false, false, false);
		}
		if (!isLoop && !isPause && isAutoRelease && startTime >= 0f)
		{
			startTime += num2;
			if (startTime >= maxTime)
			{
				startTime = -1f;
				EffectManager.Instance.DisposeEffect(this);
			}
		}
	}
}
