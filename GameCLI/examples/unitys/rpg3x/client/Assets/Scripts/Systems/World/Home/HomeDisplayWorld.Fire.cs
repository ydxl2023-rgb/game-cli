using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using Oathx.Bundle.Assets;
using Oathx.Entity;
using UnityEngine;

/// <summary>Owns three-dimensional weather and task fire presentation.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Preloaded area effects indexed by configured skill.</summary>
    private readonly Dictionary<int, GameObject> environmentTemplates = new Dictionary<int, GameObject>();

    /// <summary>Disaster fires, separate from permanent village lights and furnaces.</summary>
    private readonly Dictionary<int, GameObject> disasterFires = new Dictionary<int, GameObject>();

    /// <summary>Authored emitter rates restored after interrupted channels.</summary>
    private readonly Dictionary<ParticleSystem, float> fireEmissionRates = new Dictionary<ParticleSystem, float>();

    /// <summary>Current channel effect and its finite particle tail.</summary>
    private GameObject environmentView;

    /// <summary>Unarmed wrapping motion used by first-aid channels.</summary>
    private BandagePose bandage;

    /// <summary>Simulation-independent visual lifetime.</summary>
    private float environmentAge;

    /// <summary>Configured channel lifetime before particle cleanup.</summary>
    private float environmentDuration;

    /// <summary>Fire whose emission is fading under the current area.</summary>
    private int fadingFire;

    /// <summary>Find the building ground center without including NPCs.</summary>
    /// <param name="facilityId">Authored facility.</param>
    /// <returns>Ground position for area effects.</returns>
    public Vector3 GetFirePosition(int facilityId)
    {
        var bounds = facilityBounds[facilityId];

        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    /// <summary>Restore disaster visibility from committed task progress.</summary>
    public void RefreshFireEffects()
    {
        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var current = master.tasks.GetCurrentTask();
        var progress = master.tasks.Capture().ToDictionary(value => value.taskId);
        foreach (var task in Config.Excel.taskConfig.Values.Where(value => value.Condition == "ExtinguishFire"))
        {
            int facilityId = TaskParameters.Read(task.ID).facilityId;
            if (disasterFires.TryGetValue(facilityId, out var fire))
            {
                bool completed = progress.TryGetValue(task.ID, out var value)
                    && (value.claimed || value.progress >= task.Target);
                fire.SetActive(current?.taskId == task.ID && !completed && !master.IsFacilityUnlocked(facilityId));
            }
        }
    }

    /// <summary>Show the area captured by the logical cast.</summary>
    /// <param name="skillId">Configured environmental skill.</param>
    /// <param name="point">Fixed world center.</param>
    public void PlayEnvironmentSkill(int skillId, F64Vector3D point)
    {
        EndEnvironmentSkill(true);
        if (environmentView)
            EffectPool.GetSingleton().Release(environmentView);

        var effect = HomeEnvironmentSkill.Read(skillId);
        environmentView = EffectPool.GetSingleton().Rent(environmentTemplates[skillId], root.transform);
        environmentView.transform.SetPositionAndRotation(
            new Vector3(point.X.Float, point.Y.Float, point.Z.Float), Quaternion.identity);
        environmentView.SetActive(true);
        environmentAge = 0f;
        environmentDuration = effect.duration;
        if (effect.kind == HomeEnvironmentEffect.FirstAid && TryGetView(actorId, out var chief))
        {
            bandage = new BandagePose(chief, environmentView.transform.position);

            return;
        }

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        var task = master.tasks.GetCurrentTask();
        if (task != null && Config.Excel.taskConfig[task.taskId].Condition == "ExtinguishFire")
        {
            var parameters = TaskParameters.Read(task.taskId);
            if (parameters.useBucket)
                return;

            int id = parameters.facilityId;
            var offset = GetFirePosition(id) - environmentView.transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= effect.radius * effect.radius)
                fadingFire = id;
        }
    }

    /// <summary>Stop interrupted weather without changing logical fire progress.</summary>
    /// <param name="interrupted">Whether the logical channel was canceled.</param>
    public void EndEnvironmentSkill(bool interrupted)
    {
        if (bandage != null)
        {
            bandage.Restore();
            bandage = null;
            EffectPool.GetSingleton().Release(environmentView);
            environmentView = null;
        }

        if (interrupted && environmentView)
            foreach (var particle in environmentView.GetComponentsInChildren<ParticleSystem>())
                particle.Stop(false, ParticleSystemStopBehavior.StopEmitting);

        if (fadingFire != 0)
        {
            if (interrupted)
                SetFireEmission(fadingFire, 1f);
            fadingFire = 0;
        }
    }

    /// <summary>Load area particles and install all unresolved tutorial fires.</summary>
    /// <returns>World-owned asset preparation.</returns>
    private IEnumerator PrepareFireEffects()
    {
        foreach (var skill in Config.Excel.skillConfig.Values
            .Where(value => !string.IsNullOrEmpty(value.EnvironmentEffect)))
        {
            var effect = HomeEnvironmentSkill.Read(skill.ID);
            GameObject template = null;
            yield return XRes.LoadAsync<GameObject>(effect.effectPath, value => template = (GameObject)value);
            if (state != DisplayWorldState.Loading)
                yield break;

            environmentTemplates.Add(skill.ID, template);
        }

        GameObject fireTemplate = null;
        var path = Config.Excel.propConstById(Config.Excel.CONST_DISASTER_FIRE_EFFECT).Value;
        yield return XRes.LoadAsync<GameObject>(path, value => fireTemplate = (GameObject)value);
        if (state != DisplayWorldState.Loading)
            yield break;

        foreach (var task in Config.Excel.taskConfig.Values.Where(value => value.Condition == "ExtinguishFire"))
        {
            int facilityId = TaskParameters.Read(task.ID).facilityId;
            if (disasterFires.ContainsKey(facilityId))
                continue;

            var fire = UnityEngine.Object.Instantiate(fireTemplate, GetFirePosition(facilityId),
                Quaternion.identity, root.transform);
            fire.name = "DisasterFire_" + facilityId;
            disasterFires.Add(facilityId, fire);
            foreach (var particle in fire.GetComponentsInChildren<ParticleSystem>())
                fireEmissionRates.Add(particle, particle.emission.rateOverTimeMultiplier);
        }

        RefreshFireEffects();
    }

    /// <summary>Advance only visual fading while the world is running.</summary>
    /// <param name="deltaTime">Presentation seconds.</param>
    private void UpdateFireEffects(float deltaTime)
    {
        if (environmentView)
        {
            environmentAge += deltaTime;
            bandage?.Sample(environmentAge, environmentDuration);
            if (fadingFire != 0)
                SetFireEmission(fadingFire, Mathf.Clamp01(1f - environmentAge / environmentDuration));

            if (bandage == null && environmentAge >= environmentDuration + 1f)
            {
                EffectPool.GetSingleton().Release(environmentView);
                environmentView = null;
            }
        }
    }

    /// <summary>Aim the water arc at the roof of the burning building.</summary>
    internal Vector3 FireSplashPoint(int facilityId)
    {
        var bounds = facilityBounds[facilityId];
        return bounds.center + Vector3.up * bounds.extents.y;
    }

    /// <summary>Reduce emission during the pour and restore it on interruption.</summary>
    /// <param name="facilityId">Task fire.</param>
    /// <param name="progress">Fraction of the pour completed.</param>
    internal void DouseFire(int facilityId, float progress)
    {
        SetFireEmission(facilityId, 1f - Mathf.SmoothStep(0f, 1f, (progress - 0.43f) * 2f));
    }

    private void SetFireEmission(int facilityId, float scale)
    {
        var fire = disasterFires[facilityId];
        foreach (var particle in fire.GetComponentsInChildren<ParticleSystem>())
        {
            var emission = particle.emission;
            emission.rateOverTimeMultiplier = fireEmissionRates[particle] * scale;
        }
    }

    /// <summary>Pause all task particles together with the world.</summary>
    /// <param name="paused">World pause state.</param>
    private void PauseFireEffects(bool paused)
    {
        var objects = disasterFires.Values.ToList();
        if (environmentView)
            objects.Add(environmentView);

        foreach (var item in objects.Where(value => value.activeSelf))
            foreach (var particle in item.GetComponentsInChildren<ParticleSystem>())
            {
                if (paused)
                    particle.Pause(false);
                else if (particle.isPaused)
                    particle.Play(false);
            }
    }

    /// <summary>Release scene-owned particles and loaded template references.</summary>
    private void ClearFireEffects()
    {
        bandage?.Restore();
        bandage = null;
        if (environmentView)
            EffectPool.GetSingleton().Release(environmentView);

        environmentView = null;
        foreach (var fire in disasterFires.Values)
            UnityEngine.Object.Destroy(fire);

        disasterFires.Clear();
        fireEmissionRates.Clear();
        environmentTemplates.Clear();
        fadingFire = 0;
    }
}
