using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using Oathx.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Inspect real game resources on the login screen without acquiring a player session.</summary>
[InitializeOnLoad]
public static class WorkshopMonsterProbe
{
    /// <summary>Explicit play mode request.</summary>
    private const string marker = "Library/WorkshopMonsterProbe.request";

    /// <summary>Evidence outside the client.</summary>
    private const string output = "../runs/20261230-workshop-monsters/";

    /// <summary>Preview cell size.</summary>
    private const int width = 324;

    /// <summary>Observe only this project.</summary>
    static WorkshopMonsterProbe()
    {
        EditorApplication.update += Check;
    }

    /// <summary>Start only after the actual game has loaded the configuration tables.</summary>
    private static void Check()
    {
        if (!File.Exists(marker) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        if (EditorApplication.isPlaying && Object.FindObjectOfType<UILogin>())
        {
            File.Delete(marker);
            XCoroutine.Run(Guard(Verify()));
        }
        else if (!EditorApplication.isPlaying && File.ReadAllText(marker).Trim() == "remove")
        {
            File.Delete(marker);
            AssetDatabase.DeleteAsset("Assets/Editor/WorkshopMonsterProbe.cs");
        }
    }

    /// <summary>Record unexpected failures across asynchronous resource loads.</summary>
    private static IEnumerator Guard(IEnumerator routine)
    {
        while (true)
        {
            try
            {
                if (!routine.MoveNext())
                    yield break;
            }
            catch (Exception error)
            {
                File.AppendAllText(output + "runtime.txt", "FAIL " + error);
                Debug.LogException(error);
                yield break;
            }

            yield return routine.Current;
        }
    }

    /// <summary>Capture one skinned pose and verify the material is visible on the rendered mesh.</summary>
    private static void Capture(Camera camera, Texture2D atlas, int index, Vector3[] points)
    {
        var target = RenderTexture.GetTemporary(width, width, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        var previous = RenderTexture.active;
        try
        {
            var local = Quaternion.Inverse(camera.transform.rotation);
            var bounds = new Bounds(local * points[0], Vector3.zero);
            foreach (var point in points)
                bounds.Encapsulate(local * point);

            camera.transform.position = camera.transform.rotation * bounds.center - camera.transform.forward * 10f;
            camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.15f;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            atlas.ReadPixels(new Rect(0, 0, width, width), (index % 5) * width, (5 - index / 5) * width);
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    /// <summary>Exercise the same assembly, battle configuration, hit gate and death routes used for invasions.</summary>
    private static IEnumerator Verify()
    {
        var log = output + "runtime.txt";
        File.WriteAllText(log, "Login screen • ActorShapeFactory.LoadAsync / BuildCombatant\n");
        var monsterType = typeof(WorldEventConfiguration).GetNestedType("ConfiguredMonster", BindingFlags.NonPublic);
        var roster = JArray.Parse(File.ReadAllText("../tools/workshop-monsters/roster.json"));
        var root = new GameObject("Workshop Verification");
        var camera = root.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.transform.rotation = Quaternion.Euler(21f, -30f, 0f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.13f, 0.19f, 0.26f);
        camera.cullingMask = 1 << 30;
        camera.allowHDR = false;

        var sun = new GameObject("Preview Key").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(42, 29, 0);
        sun.intensity = 1.04f;
        sun.cullingMask = camera.cullingMask;
        var atlas = new Texture2D(5 * width, 6 * width, TextureFormat.RGB24, false);
        var fill = new GameObject("Preview Fill").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.transform.rotation = Quaternion.Euler(12, -71, 0);
        fill.intensity = 0.32f;
        fill.cullingMask = camera.cullingMask;
        var parent = new GameObject("Loaded creatures");
        var mesh = new Mesh();

        try
        {
            for (int i = 0; i < roster.Count; i++)
            {
                var row = roster[i];
                int id = (int)row["id"];
                File.AppendAllText(log, id + " " + (string)row["name"] + " ");
                var character = Config.Excel.characterConfig[id];
                if (CommonText.GetLegacy(character.Name) != (string)row["cn"] || character.Equips.Count != 0)
                    throw new InvalidDataException("Localized name or equipment");

                var description = WorldEventConfiguration.BuildAvatar(id);
                ActorShape shape = null;
                Exception failure = null;
                yield return ActorShapeFactory.LoadAsync(description, parent.transform, value =>
                {
                    shape = value;

                    return true;
                }, error => failure = error);

                if (failure != null)
                    throw failure;

                var unit = (UnitEntity)Activator.CreateInstance(monsterType, new object[] { id });
                var candidate = WorldEventConfiguration.BuildCombatant(unit, shape);
                unit.Destroy();
                var action = candidate.skills.Single().skill;
                if (action.skillId != (int)row["skill"] || candidate.detectionRadius <= f64.Zero ||
                    candidate.bodyRadius <= f64.Zero || action.timeline.events.Count == 0)
                    throw new InvalidDataException("Combat configuration");

                var window = shape.hitTimeline.events;
                if (window.Count != 2 || window[0].open || !window[1].open ||
                    window[1].time != shape.hitTimeline.duration * f64.Ratio(8, 10))
                    throw new InvalidDataException("AttackWindow markers");

                shape.transform.SetPositionAndRotation(new Vector3(116f, 32f, 78f), Quaternion.Euler(0, 180, 0));
                var anim = shape.transform.GetComponentInChildren<Animator>();
                var skin = shape.transform.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.gameObject.layer = 30;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                shape.Play("Idle");
                anim.Update(0.05f);
                skin.BakeMesh(mesh);
                var first = mesh.vertices.Select(p => skin.transform.position + skin.transform.TransformDirection(p)).ToArray();
                float height = first.Max(p => p.y) - first.Min(p => p.y);
                var live = skin.sharedMaterial;
                var texture = live.GetTexture("_BaseMap");
                if (!texture || !live.shader.isSupported || skin.sharedMesh.GetIndexCount(0) != 6000 ||
                    Mathf.Abs(height - (float)row["height"]) > 0.25f * (float)row["height"])
                    throw new InvalidDataException($"Skin height={height}, scale={skin.transform.lossyScale}, texture={texture}, shader={live.shader}");

                Capture(camera, atlas, i, first);
                var target = shape.GetBoneNogPoint("43");
                if (!target || target.position.y <= 0f)
                    throw new InvalidDataException("Missing muzzle");

                anim.Update(2.03f);
                skin.BakeMesh(mesh);
                var next = mesh.vertices.Select(p => skin.transform.position + skin.transform.TransformDirection(p));
                if (first.Zip(next, Vector3.Distance).Max() < 0.0001f)
                    throw new InvalidDataException("Frozen idle loop");

                shape.PlaySkill(1, "Attack1", 1f);
                anim.Update(0.01f);
                anim.Update(0.4f);
                skin.BakeMesh(mesh);
                var hit = mesh.vertices.Select(p => skin.transform.position + skin.transform.TransformDirection(p));
                if (!anim.GetCurrentAnimatorStateInfo(0).IsName("Attack1") || first.Zip(hit, Vector3.Distance).Max() < 0.01f)
                    throw new InvalidDataException("Attack did not play");

                shape.PlayReaction(0.24f);
                anim.Update(0.05f);
                if (!anim.GetCurrentAnimatorStateInfo(0).IsName("Hit"))
                    throw new InvalidDataException("Hit did not play");

                shape.PlayDeath();
                anim.Update(0.05f);
                if (!anim.GetCurrentAnimatorStateInfo(0).IsName("Dead") || skin.sharedMaterial == live ||
                    skin.sharedMaterial.GetTexture("_MainTex") != texture)
                    throw new InvalidDataException("Death or dissolve texture");

                shape.Update(3f, 1f);
                if (!Mathf.Approximately(skin.sharedMaterial.GetFloat("_Clip"), 0.25f))
                    throw new InvalidDataException("Dissolve progress");

                shape.Update(3f, 1f);
                if (shape.transform.gameObject.activeSelf)
                    throw new InvalidDataException("Dissolve completion");

                File.AppendAllText(log, $"height={height:F3} origin={target.name} skill={action.skillId} PASS\n");
                shape.Dispose();
                yield return null;
            }

            atlas.Apply();
            File.WriteAllBytes(output + "unity.png", atlas.EncodeToPNG());
            File.AppendAllText(log, "ALL PASS\n");
        }
        finally
        {
            Object.Destroy(mesh);
            Object.Destroy(atlas);
            Object.Destroy(parent);
            Object.Destroy(sun.gameObject);
            Object.Destroy(fill.gameObject);
            Object.Destroy(root);
        }
    }
}

