using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

/// <summary>Read-only scalar projection of existing battle owners for the declared closing boundary.</summary>
public static class ClosingNative
{
    /// <summary>Immutable clip descriptions, avoiding per-frame asset IO.</summary>
    private static readonly Dictionary<int, JObject> clips = new Dictionary<int, JObject>();

    /// <summary>Reads an actual field or property without changing its owner.</summary>
    /// <param name="owner">Actual source-owned object.</param>
    /// <param name="name">Exact existing member identity.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static object Read(object owner, string name)
    {
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var field = owner.GetType().GetField(name, flags);
        if (field != null)
            return field.GetValue(owner);

        return owner.GetType().GetProperty(name, flags).GetValue(owner);
    }

    /// <summary>Invokes an exact existing overload using actual parameter types.</summary>
    /// <param name="owner">Actual source-owned object.</param>
    /// <param name="name">Exact existing member identity.</param>
    /// <param name="values">Arguments for the matching original overload.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static object Call(object owner, string name, params object[] values)
    {
        var methods = owner.GetType().GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var method = methods.Where(item => item.Name == name && item.GetParameters().Length == values.Length)
            .Single(item => item.GetParameters().Select((parameter, index) => values[index] == null
                || parameter.ParameterType.IsInstanceOfType(values[index])).All(value => value));

        return method.Invoke(owner, values);
    }

    /// <summary>Projects a Unity vector without recursive normalized properties.</summary>
    /// <param name="value">Original scalar or value being projected.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static JArray Vector(Vector3 value)
    {
        return new JArray(value.x, value.y, value.z);
    }

    /// <summary>Captures exact native owners, queue geometry, sound binding and output.</summary>
    /// <param name="rooms">Actual rooms owned by this declared playback.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static JObject Capture(BattleLaneView[] rooms)
    {
        return new JObject
        {
            ["frame"] = Time.frameCount,
            ["realtime"] = Time.realtimeSinceStartup,
            ["dspTime"] = AudioSettings.dspTime,
            ["listenerPause"] = AudioListener.pause,
            ["listenerVolume"] = AudioListener.volume,
            ["listeners"] = new JArray(UnityEngine.Object.FindObjectsOfType<AudioListener>(true).Select(listener =>
                new JObject { ["instance"] = listener.GetInstanceID(), ["active"] = listener.isActiveAndEnabled,
                    ["owner"] = listener.gameObject.name, ["scene"] = listener.gameObject.scene.name })),
            ["rooms"] = new JArray((rooms ?? Array.Empty<BattleLaneView>()).Where(room => room).Select(Room))
        };
    }

    /// <summary>Reads current source action, actual renderer identity and per-action sound cursor.</summary>
    /// <param name="room">Actual native room.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static JObject Room(BattleLaneView room)
    {
        var effects = (BattleLaneEffects)Read(room, "effects");
        var playing = (FightAction)Read(room, "playing");
        var hidden = (MeshRenderer)Read(room, "hiddenRenderer");
        var play = (Config.FightPlay)Read(room, "choreography");
        var actors = (IDictionary)Read(room, "actors");
        var actorRows = new JArray();
        foreach (DictionaryEntry pair in actors)
        {
            var actor = (SkeletonAnimation)pair.Value;
            if (!actor)
                continue;

            var renderer = actor.GetComponent<MeshRenderer>();
            actorRows.Add(new JObject { ["battleId"] = (int)pair.Key, ["actor"] = actor.GetInstanceID(),
                ["renderer"] = renderer.GetInstanceID(), ["enabled"] = renderer.enabled,
                ["asset"] = AssetDatabase.GetAssetPath(actor.skeletonDataAsset),
                ["animation"] = actor.AnimationState.GetCurrent(0)?.Animation?.Name,
                ["cursor"] = actor.AnimationState.GetCurrent(0)?.TrackTime });
        }

        return new JObject
        {
            ["room"] = room.GetInstanceID(), ["closed"] = (bool)Read(room, "closed"),
            ["playing"] = playing == null ? null : JToken.FromObject(playing),
            ["actionTime"] = (float)Read(room, "actionTime"),
            ["nextSound"] = (int)Read(room, "nextSound"),
            ["hideDelay"] = play?.HideDelay, ["hideDuration"] = play?.HideDuration,
            ["hiddenRenderer"] = hidden ? hidden.GetInstanceID() : 0,
            ["hiddenEnabled"] = hidden ? (JToken)new JValue(hidden.enabled) : JValue.CreateNull(),
            ["actors"] = actorRows, ["deadInstances"] = JArray.FromObject(Read(room, "deadInstances")),
            ["alliedHealth"] = JObject.FromObject(Read(room, "alliedHealth")), ["effects"] = Effects(effects, play)
        };
    }

    /// <summary>Reads frozen queues directly; never calls QueueProjectiles or samples a random control.</summary>
    /// <param name="effects">Actual native effect owner.</param>
    /// <param name="play">Current frozen source choreography, when present.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static JObject Effects(BattleLaneEffects effects, Config.FightPlay play = null)
    {
        var queue = new JArray();
        foreach (var entry in (IEnumerable)Read(effects, "frozenProjectiles"))
        {
            var definition = (Config.FightProjectile)Read(entry, "definition");
            var effect = (BattleEffectView)Read(entry, "effect");
            var prefab = (GameObject)Read(entry, "prefab");
            queue.Add(new JObject { ["kind"] = definition.BulletKind, ["playId"] = definition.ID,
                ["definition"] = JObject.FromObject(definition),
                ["direction"] = (int)Read(entry, "direction"),
                ["prefabName"] = prefab ? prefab.name : null,
                ["prefabAsset"] = prefab ? AssetDatabase.GetAssetPath(prefab) : null,
                ["delay"] = (float)Read(entry, "delay"), ["elapsed"] = (float)Read(entry, "elapsed"),
                ["fired"] = (bool)Read(entry, "fired"), ["start"] = Vector((Vector3)Read(entry, "start")),
                ["end"] = Vector((Vector3)Read(entry, "end")),
                ["control"] = Vector((Vector3)Read(entry, "control")),
                ["root"] = effect ? Effect(effect) : null });
        }

        var keys = (string[])Read(effects, "soundKeys");
        var bound = (AudioClip[])Read(effects, "soundClips");
        var sounds = new JArray();
        if (play != null && play.SoundKeys != null)
            for (int index = 0; index < play.SoundKeys.Count; index++)
            {
                int binding = Array.IndexOf(keys, play.SoundKeys[index]);
                sounds.Add(new JObject { ["index"] = index, ["key"] = play.SoundKeys[index],
                    ["delay"] = play.SoundDelays[index], ["volume"] = play.SoundVolumes[index],
                    ["clip"] = binding >= 0 && binding < bound.Length ? Clip(bound[binding]) : null });
            }

        var audio = (AudioSource)Read(effects, "battleAudio");
        var samples = new float[256];
        if (audio && audio.isActiveAndEnabled)
            audio.GetOutputData(samples, 0);

        return new JObject
        {
            ["owner"] = effects.GetInstanceID(), ["queued"] = queue,
            ["roots"] = new JArray(((IEnumerable)Read(effects, "liveEffects")).Cast<BattleEffectView>()
                .Where(effect => effect).Select(Effect)),
            ["sounds"] = sounds,
            ["audio"] = audio ? new JObject { ["instance"] = audio.GetInstanceID(),
                ["owner"] = audio.gameObject.GetInstanceID(), ["active"] = audio.isActiveAndEnabled,
                ["playing"] = audio.isPlaying, ["mute"] = audio.mute, ["volume"] = audio.volume,
                ["pitch"] = audio.pitch, ["spatialBlend"] = audio.spatialBlend,
                ["rms"] = Math.Sqrt(samples.Select(value => (double)value * value).Average()) } : null
        };
    }

    /// <summary>Reads the original particle root and retained child identity, including lightning root geometry.</summary>
    /// <param name="effect">Actual live particle root.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    private static JObject Effect(BattleEffectView effect)
    {
        return new JObject { ["owner"] = effect.GetInstanceID(), ["name"] = effect.name,
            ["position"] = Vector(effect.transform.position),
            ["localPosition"] = Vector(effect.transform.localPosition),
            ["scale"] = Vector(effect.transform.localScale), ["rotation"] = Vector(effect.transform.eulerAngles),
            ["particles"] = new JArray(effect.GetComponentsInChildren<ParticleSystem>(true)
                .Select(particle =>
                new JObject { ["instance"] = particle.GetInstanceID(), ["name"] = particle.name,
                    ["time"] = particle.time, ["playing"] = particle.isPlaying,
                    ["count"] = particle.particleCount })) };
    }

    /// <summary>Describes an actual bound native clip without assuming PlayOneShot populates AudioSource.clip.</summary>
    /// <param name="clip">Actual bound native audio clip.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    private static JObject Clip(AudioClip clip)
    {
        if (!clip)
            return null;

        if (clips.TryGetValue(clip.GetInstanceID(), out var cached))
            return cached;

        string path = AssetDatabase.GetAssetPath(clip);
        string hash = null;
        if (File.Exists(path))
            using (var sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                    .Replace("-", "").ToLowerInvariant();

        var result = new JObject { ["instance"] = clip.GetInstanceID(), ["name"] = clip.name,
            ["path"] = path, ["sha256"] = hash, ["samples"] = clip.samples, ["frequency"] = clip.frequency,
            ["channels"] = clip.channels, ["length"] = clip.length };

        clips.Add(clip.GetInstanceID(), result);

        return result;
    }
}
