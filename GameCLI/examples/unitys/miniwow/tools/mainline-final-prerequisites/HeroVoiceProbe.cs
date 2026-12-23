using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>Exercise the visible town actor through the scene input owner, with no payment or storage writes.</summary>
public static class HeroVoiceProbe
{
    /// <summary>Exercise one visible renderer with an unobstructed ray and sample the scene sound source.</summary>
    /// <returns>JSON dispatch, actor, frame and audio observations, or a non-dispatched record.</returns>
    public static string Click()
    {
        var input = Object.FindObjectOfType<HomeSceneInput>();
        var camera = Read<Camera>(input, "sceneCamera");
        var audio = Read<AudioSource>(input, "heroAudio");
        var profiles = Read<object[]>(input, "heroVoices");
        var hits = new[] { "hospitalCollider", "buildingCollider", "visitorCollider" }
            .Select(name => Read<Collider>(input, name)).ToArray();
        var actors = profiles.Where(p => Read<MeshRenderer>(p, "visual").isVisible)
            .Where(p => Read<MeshRenderer>(p, "visual").enabled).ToArray();
        foreach (var profile in actors)
        {
            var visual = Read<MeshRenderer>(profile, "visual");
            var position = camera.WorldToScreenPoint(visual.bounds.center);
            var ray = camera.ScreenPointToRay(position);
            if (position.z <= 0 || !camera.pixelRect.Contains(position) || audio.isPlaying
                || hits.Any(c => c.Raycast(ray, out _, camera.farClipPlane))
                || actors.Count(p => Read<MeshRenderer>(p, "visual").bounds.IntersectRay(ray)) != 1)
                continue;

            if (!input.BeginPointer(position, -1))
                continue;

            bool dispatched = input.EndPointer(position, -1);

            return JsonConvert.SerializeObject(new
            {
                dispatched,
                frame = Time.frameCount,
                slot = System.Array.IndexOf(profiles, profile),
                visual = visual.name,
                x = position.x,
                y = position.y,
                choices = Read<AudioClip[]>(profile, "clips").Select(clip => clip.name).ToArray(),
                playing = audio.isPlaying,
                muted = audio.mute,
                listener = AudioListener.volume
            });
        }

        return JsonConvert.SerializeObject(new { dispatched = false, visible = actors.Length, busy = audio.isPlaying });
    }

    /// <summary>Run voice playback on a detached map instance using only the public presentation API.</summary>
    /// <returns>Individual playback and cleanup observations with no report or village writes.</returns>
    public static string Exits()
    {
        const string path = "Assets/Data/Scenes/Battle/map_30.prefab";
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var room = Object.Instantiate(prefab, Vector3.up * 10000, Quaternion.identity);
        try
        {
            var fx = room.GetComponent<BattleLaneEffects>();
            var audio = Read<AudioSource>(fx, "battleAudio");
            var deathClip = Read<AudioClip[]>(fx, "heroDeathSounds").Single();
            var fleeClip = Read<AudioClip[]>(fx, "heroFleeSounds").Single();
            fx.PlayHeroExit(137, false);
            bool silent = !audio.isPlaying;

            fx.PlayHeroExit(125, false);
            bool death = audio.isPlaying;
            audio.Stop();
            fx.PlayHeroExit(125, true);
            bool flee = audio.isPlaying;
            fx.Close();

            return JsonConvert.SerializeObject(new
            {
                path,
                frame = Time.frameCount,
                silent,
                death,
                deathKey = deathClip.name,
                deathSamples = deathClip.samples,
                flee,
                fleeKey = fleeClip.name,
                fleeSamples = fleeClip.samples,
                muted = audio.mute,
                volume = audio.volume,
                stopped = !audio.isPlaying
            });
        }
        finally
        {
            Object.Destroy(room);
        }
    }


    /// <summary>Reads the existing serialized scene or actor binding.</summary>
    /// <param name="owner">Loaded component or voice profile.</param>
    /// <param name="name">Serialized field name.</param>
    /// <returns>The bound field value.</returns>
    private static T Read<T>(object owner, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        return (T)owner.GetType().GetField(name, flags).GetValue(owner);
    }
}
