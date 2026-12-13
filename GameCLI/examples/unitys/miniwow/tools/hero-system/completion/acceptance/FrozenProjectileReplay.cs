using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Replays the retained C41/C42 queues through current native Tick without sampling geometry again.</summary>
public sealed class FrozenProjectileReplay : MonoBehaviour
{
    /// <summary>The sole independent declared owner.</summary>
    private static FrozenProjectileReplay active;

    /// <summary>Original room effect consumer.</summary>
    private BattleLaneEffects effects;

    /// <summary>Actual original camera, detached before target release.</summary>
    private Camera roomCamera;

    /// <summary>Owned target displayed by the retained declared preview pattern.</summary>
    private RenderTexture texture;

    /// <summary>Retained exact contract, not a FightReport.</summary>
    private JObject contract;

    /// <summary>Native trace writer.</summary>
    private StreamWriter trace;

    /// <summary>Original battle multiplier.</summary>
    private int speed;

    /// <summary>Source-equivalent parent-action lifetime.</summary>
    private float elapsed;

    /// <summary>Whether the original .2-second EndAction already fired.</summary>
    private bool parentEnded;

    /// <summary>Starts only from the hash-verified old frozen geometry.</summary>
    /// <param name="path">Retained original contract file.</param>
    /// <param name="expectedSha256">Expected immutable contract hash.</param>
    /// <param name="playbackSpeed">Original one or two times playback.</param>
    /// <param name="tracePath">Fresh trace in the ignored evidence directory.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static string Begin(string path, string expectedSha256, int playbackSpeed, string tracePath)
    {
        if (active || !Application.isPlaying || (playbackSpeed != 1 && playbackSpeed != 2))
            throw new InvalidOperationException("One original declared native replay in Play is required.");

        byte[] bytes = File.ReadAllBytes(path);
        using (var sha = SHA256.Create())
            if (BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() != expectedSha256)
                throw new InvalidDataException("Frozen original projectile contract changed.");

        if (File.Exists(tracePath))
            throw new InvalidOperationException("Retained trace must not be overwritten.");

        var host = new GameObject("DeclaredFrozenProjectileReplay");
        active = host.AddComponent<FrozenProjectileReplay>();
        try
        {
            active.contract = JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));
            active.speed = playbackSpeed;
            active.trace = new StreamWriter(tracePath, false, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
            active.Initialize();

            return State();
        }
        catch
        {
            End();
            throw;
        }
    }

    /// <summary>Reads current native queue lifetime without firing or advancing it.</summary>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    public static string State()
    {
        return JsonConvert.SerializeObject(!active ? null : new
        {
            frame = Time.frameCount, realtime = Time.realtimeSinceStartup,
            active.elapsed, active.parentEnded, active.speed,
            declared = true, sourceIsFightReport = false, geometryResampled = false,
            casterModel = (int)active.contract["casterModel"], play = (int)active.contract["play"],
            effects = ClosingNative.Effects(active.effects)
        });
    }

    /// <summary>Releases only this preview's original effects, room, camera and target.</summary>
    public static void End()
    {
        if (!active)
            return;

        if (active.effects)
            active.effects.Close();
        if (active.roomCamera)
        {
            active.roomCamera.enabled = false;
            active.roomCamera.targetTexture = null;
        }
        if (active.texture)
        {
            active.texture.Release();
            Destroy(active.texture);
            active.texture = null;
        }

        active.trace?.Dispose();
        active.trace = null;
        Destroy(active.gameObject);
        active = null;
    }

    /// <summary>Reuses the old native room Spawn and independently owned preview Canvas.</summary>
    private void Initialize()
    {
        string path = (string)contract["roomPath"];
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab || !prefab.GetComponent<BattleLaneView>())
            throw new InvalidDataException(path);

        var instance = Instantiate(prefab, new Vector3(1000, 1000, 0), Quaternion.identity, transform);
        var room = instance.GetComponent<BattleLaneView>();
        effects = instance.GetComponent<BattleLaneEffects>();
        var play = new JObject { ["ID"] = (int)contract["play"] }.ToObject<Config.FightPlay>();
        if (!effects.Select(play, true))
            throw new InvalidOperationException("Frozen original particle selection is not installed.");

        foreach (var model in contract["models"])
        {
            var asset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>((string)model["asset"]);
            int id = (int)model["modelId"];
            var actor = (SkeletonAnimation)ClosingNative.Call(room, "Spawn", asset,
                Vector(model["declaredPosition"]), id, id != (int)contract["casterModel"]);
            string animation = id == (int)contract["casterModel"] ? "attack" : BattleLaneAnimationNames.idle;
            actor.AnimationState.SetAnimation(0, animation, id != (int)contract["casterModel"]);
        }

        RestoreFrozenQueue();
        effects.SetPlaybackSpeed(speed);
        roomCamera = (Camera)ClosingNative.Read(room, "laneCamera");
        texture = new RenderTexture(1080, 570, 16);
        texture.Create();
        roomCamera.targetTexture = texture;
        var canvas = new GameObject("DeclaredOriginalRoom", typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var image = new GameObject("OriginalRoomSurface", typeof(RectTransform), typeof(RawImage))
            .GetComponent<RawImage>();
        image.transform.SetParent(canvas.transform, false);
        image.texture = texture;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = new Vector2(.5f, .5f);
        image.rectTransform.anchorMax = image.rectTransform.anchorMin;
        image.rectTransform.sizeDelta = new Vector2(Screen.width, Screen.width * 570f / 1080f);
    }

    /// <summary>Restores every original private DTO property directly; no random or endpoint reconstruction occurs.</summary>
    private void RestoreFrozenQueue()
    {
        var queue = (IList)ClosingNative.Read(effects, "frozenProjectiles");
        queue.Clear();
        var type = queue.GetType().GetGenericArguments()[0];
        foreach (var row in contract["effects"]["frozenProjectiles"])
        {
            if (row["effect"].Type != JTokenType.Null || (bool)row["fired"])
                throw new InvalidDataException(
                    "Use the retained pre-fire frozen contract; partial live input is invalid.");

            var visual = Activator.CreateInstance(type, true);
            Set(visual, "definition", row["definition"].ToObject<Config.FightProjectile>());
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>((string)row["prefab"]["asset"]);
            if (!prefab)
                throw new InvalidDataException((string)row["prefab"]["asset"]);

            Set(visual, "prefab", prefab);
            Set(visual, "effect", null);
            Set(visual, "fired", (bool)row["fired"]);
            foreach (string name in new[] { "start", "end", "control" })
                Set(visual, name, Vector(row[name]));
            Set(visual, "delay", (float)row["delay"]);
            Set(visual, "elapsed", (float)row["elapsed"]);
            Set(visual, "direction", (int)row["direction"]);
            queue.Add(visual);
        }
    }

    /// <summary>Writes one exact original private DTO property.</summary>
    /// <param name="owner">Actual source-owned object.</param>
    /// <param name="name">Exact existing member identity.</param>
    /// <param name="value">Original scalar or value being projected.</param>
    private static void Set(object owner, string name, object value)
    {
        owner.GetType().GetProperty(name).SetValue(owner, value);
    }

    /// <summary>Reads original scalar coordinates.</summary>
    /// <param name="row">Original scalar coordinates.</param>
    /// <returns>Actual source result or detached scalar evidence.</returns>
    private static Vector3 Vector(JToken row)
    {
        return new Vector3((float)row[0], (float)row[1], (float)row[2]);
    }

    /// <summary>Advances only the actual current production consumer on Unity frames.</summary>
    private void Update()
    {
        if (!effects)
            return;

        elapsed += Time.deltaTime * speed;
        effects.Tick(Time.deltaTime);
        if (!parentEnded && elapsed >= .2f)
        {
            effects.EndAction();
            parentEnded = true;
        }

        trace?.WriteLine(State());
    }

    /// <summary>Detaches the native target during domain teardown without leaving an owned render texture.</summary>
    private void OnDestroy()
    {
        if (roomCamera)
            roomCamera.targetTexture = null;
        if (texture)
        {
            texture.Release();
            Destroy(texture);
        }

        trace?.Dispose();
        if (active == this)
            active = null;
    }
}
