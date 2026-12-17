using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Recover original territory emitters and motion with the existing Unity asset builders.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Native resources used only by this screen.</summary>
    private const string manorEffects = "Assets/Data/Widgets/Manor/Effects/";

    /// <summary>Stage verified dependencies and let the established importer construct native emitters.</summary>
    private static void ImportManorEffects()
    {
        var motion = JObject.Parse(File.ReadAllText(manorWork + "motion.json"));
        data["motion"] = motion;
        var imports = JObject.Parse(File.ReadAllText(manorWork + "fx-imports.json"));
        var nodes = JArray.Parse(File.ReadAllText(manorWork + "fx-source.json"));
        if (!preview)
            Directory.CreateDirectory(manorEffects);

        foreach (var item in imports["assets"])
        {
            string path = (string)item["destination"];
            string source = manorWork + "staging/client/" + path;
            if (!File.Exists(source))
                throw new FileNotFoundException(source);

            if (!preview)
                File.Copy(source, path, true);
        }

        foreach (var texture in ((JObject)motion["textures"]).Properties())
        {
            string file = texture.Name + ".png";
            if (!File.Exists(manorWork + file))
                throw new FileNotFoundException(file);

            if (!preview)
                File.Copy(manorWork + file, manorEffects + file, true);
        }

        if (preview)
            return;

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var texture in ((JObject)motion["textures"]).Properties())
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(manorEffects + texture.Name + ".png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        foreach (var node in nodes)
        {
            var effect = MiniwowOpeningEffectsSetup.CreateEffect(node);
            try
            {
                effect.SetActive(false);
                string path = manorEffects + (string)node["name"] + ".prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(effect, path))
                    throw new IOException(path);
            }
            finally
            {
                Object.DestroyImmediate(effect);
            }
        }

        foreach (var clip in ((JObject)motion["clips"]).Properties())
            CreateManorMotion(clip.Value);
    }

    /// <summary>Transform the binary stream's cubic coefficients into native Hermite keys.</summary>
    /// <param name="source">Decoded source clip.</param>
    private static void CreateManorMotion(JToken source)
    {
        string name = (string)source["name"];
        string path = manorEffects + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip)
        {
            clip = new AnimationClip { name = name, legacy = true };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        float ratio = 780 / (float)data["orthographicSize"];
        bool lane = name.StartsWith("a_manor_dian_");
        clip.wrapMode = lane ? WrapMode.Loop : WrapMode.ClampForever;
        foreach (var track in source["curves"])
        {
            string child = (string)track["path"];
            string axis = (string)track["axis"];
            bool translation = (int)track["kind"] == 1;
            float scale = translation ? ratio * unit : 1;
            float origin = 0;
            if (translation)
            {
                if (child == "res")
                    origin = (axis == "x" ? 46 : -46) * unit;
                else
                    origin = (axis == "x" ? 360 : -780 + .01f * ratio) * unit;
            }

            var keys = track["keys"].Select(key => new Keyframe((float)key[0], origin + scale * (float)key[1],
                scale * (float)key[2], scale * (float)key[3])).ToArray();
            string property = (translation ? "m_AnchoredPosition." : "m_LocalScale.") + axis;
            clip.SetCurve(child, translation ? typeof(RectTransform) : typeof(Transform),
                property, new AnimationCurve(keys));
        }

        if (name.StartsWith("e_scene_manor_"))
        {
            var alpha = AnimationCurve.Linear(0, 1, (float)source["duration"], .1f);
            clip.SetCurve("", typeof(CanvasGroup), "m_Alpha", alpha);
        }

        EditorUtility.SetDirty(clip);
    }

    /// <summary>Load a generated native clip by its source name.</summary>
    /// <param name="name">Original clip.</param>
    /// <returns>Persistent asset, or no object during dry run.</returns>
    private static AnimationClip ManorMotion(string name)
    {
        if (data["motion"]["clips"][name] == null)
            throw new InvalidDataException(name);

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(manorEffects + name + ".anim");
        if (!preview && (!clip || clip.length <= 0))
            throw new InvalidDataException(name);

        return clip;
    }

    /// <summary>Build a one-shot on the original graph without adding a hit target.</summary>
    /// <param name="node">Emitter origin.</param>
    /// <param name="field">Serialized array.</param>
    /// <param name="name">Authored effect.</param>
    /// <param name="width">Target width.</param>
    /// <param name="height">Target height.</param>
    /// <param name="density">Original projection.</param>
    private static void ManorEmitter(RectTransform node, string field, string name, int width, int height,
        float density = 156)
    {
        var mount = Rect(node, name, -width / 2f, -height / 2f, width, height);
        mount.gameObject.SetActive(false);
        mount.gameObject.AddComponent<RawImage>().raycastTarget = false;
        var effect = Add(field, mount.gameObject.AddComponent<BuildingUpgradeEffect>());
        var serialized = new SerializedObject(effect);
        if (!preview)
        {
            string folder = name == "e_ui_xianzudiaoxiang_shengpin_1" ? statueFolder + "Effects/" : manorEffects;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".prefab");
            if (!asset)
                throw new InvalidDataException(name);

            serialized.FindProperty("effectPrefab").objectReferenceValue = asset;
        }

        int stage = slots.Values.Sum(list => list.Count);
        serialized.FindProperty("oneShot").boolValue = true;
        serialized.FindProperty("pixelsPerUnit").floatValue = density * unit;
        serialized.FindProperty("stagePosition").vector3Value = new Vector3(25000, 11000 + stage * 10, 0);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Recreate both local gathering path light patterns from the scene.</summary>
    /// <param name="scene">Source camera projection.</param>
    /// <param name="index">Scene slot.</param>
    /// <param name="mode">Neutral, attacker or defender direction.</param>
    /// <param name="ratio">Scene units to UI design pixels.</param>
    private static void ManorLights(RectTransform scene, int index, int mode, float ratio)
    {
        var root = Rect(scene, "Lane" + index + "_" + mode, 0, 0, 0, 0);
        root.SetSiblingIndex(At(scene, "BG").GetSiblingIndex() + 1);
        Add("laneLights", root.gameObject);
        foreach (var source in data["motion"]["lanes"]["xian_" + index][mode])
        {
            float x = 360 + (float)source["x"] * ratio;
            float y = 780 - ((float)source["y"] + .01f) * ratio;
            var dot = Rect(root, (string)source["name"], x, y, 0, 0);
            float w = (float)source["width"] * ratio;
            float h = (float)source["height"] * ratio;
            var sprite = Rect(dot, "dian", -w / 2, -h / 2, w, h);
            sprite.localScale = new Vector3((float)source["sx"], (float)source["sy"], 1);
            sprite.localRotation = new Quaternion(0, 0, (float)source["z"], (float)source["w"]);
            var image = Paint(sprite);
            string file = manorEffects + (string)source["image"] + ".png";
            if (!preview)
            {
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(file);
                if (!image.sprite)
                    throw new FileNotFoundException(file);
            }
        }

        var player = root.gameObject.AddComponent<Animation>();
        player.clip = ManorMotion(mode == 0 ? "a_manor_dian_1" : "a_manor_dian_3");
        if (!preview)
            player.AddClip(player.clip, player.clip.name);

        player.playAutomatically = true;
        player.cullingType = AnimationCullingType.AlwaysAnimate;
        root.gameObject.SetActive(mode == 0);
    }

    /// <summary>Bind six independent resource, delivery and graph presenters.</summary>
    /// <param name="main">Primary screen.</param>
    /// <param name="aura">Blessing screen.</param>
    /// <param name="upgrade">Territory upgrade screen.</param>
    private static void BindManorEffects(RectTransform main, RectTransform aura, RectTransform upgrade)
    {
        var scene = At(main, "sceneCom");
        float ratio = 780 / (float)data["orthographicSize"];
        Add("resourceShow", ManorMotion("a_manor_res_1"));
        Add("resourceIdle", ManorMotion("a_manor_res_idle"));
        for (int i = 0; i < 6; i++)
        {
            ManorLights(scene, i, 0, ratio);
            ManorLights(scene, i, 1, ratio);
            ManorLights(scene, i, 2, ratio);
            var target = ((Component)slots["locations"][i]).transform;
            var box = At(target, "case");
            var item = At(target, "res");
            box.sizeDelta = item.sizeDelta = Vector2.one * ratio * unit;
            box.anchoredPosition = new Vector2(46, -46 - .08f * ratio) * unit;
            var source = Rect(target, "Spawn", 46, 46, 0, 0);
            ManorEmitter(source, "spawnEffects", "e_scene_manor_ziyuanshuaxin_1", 390, 390, ratio);
            var flight = Rect(scene, "Arrival" + i, 0, 0, 92, 92);
            var group = flight.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var cargo = Paint(Rect(flight, "case", 0, 0, 92, 92), "newterr_icon_19");
            cargo.preserveAspect = true;
            cargo.rectTransform.sizeDelta = box.sizeDelta;
            cargo.rectTransform.anchoredPosition = box.anchoredPosition;
            cargo.rectTransform.localScale = Vector3.one * 1.2f;
            var icon = Add("deliveredIcons", Paint(Rect(flight, "res", 0, 0, 92, 92)));
            icon.preserveAspect = true;
            icon.rectTransform.sizeDelta = item.sizeDelta;
            icon.rectTransform.anchoredPosition = new Vector2(46, -46 + .2f * ratio) * unit;
            icon.rectTransform.localScale = Vector3.one * 1.15f;
            flight.gameObject.SetActive(false);
            Add("deliveries", ManorMotion("e_scene_manor_ziyuanxiru_0" + (i + 1)));
            ManorEmitter(At(aura, "AuraCom/icon_" + i + "/effect"), "blessingEffects",
                "e_ui_zhufu_shengji_1", 360, 360);
        }

        ManorEmitter(At(aura, "AuraCom/stageGraph"), "blessingEffects", "e_ui_xianzudiaoxiang_shengpin_1", 560, 560);
        for (int i = 0; i < 13; i++)
        {
            bool resource = i < 11;
            string path = resource ? "resUpList/ResUp" : "workerUpList/WorkerUp";
            string name = resource ? "e_ui_lingdishengji_1" : "e_ui_lingdishengji_long_1";
            ManorEmitter(At(upgrade, path + i + "/effect"), "growthEffects", name, resource ? 400 : 720, 200);
        }
    }
}
