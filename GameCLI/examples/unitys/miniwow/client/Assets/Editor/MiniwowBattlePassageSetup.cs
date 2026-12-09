using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Binds the imported UGUI overlay and the native room effects.</summary>
public static class MiniwowBattlePassageSetup
{
    private const string widgets = "Assets/Data/Widgets/Battle/";
    private const string scene = "Assets/Data/Scenes/FirstBattle/";

    /// <summary>Rebuilds the source passage composition and optionally its original production room effects.</summary>
    /// <param name="hud">Explicit native fight page owned by the caller.</param>
    /// <param name="hudData">Native serialized fight-page bindings committed by the caller.</param>
    /// <param name="includeRoomEffects">Whether the original production room receives its source effects.</param>
    public static void Install(GameObject hud, SerializedObject hudData, bool includeRoomEffects = true)
    {
        var existing = hud.transform.Find("UIBattlePassage");
        var contents = hud.transform.Cast<Transform>().Where(child => child != existing)
            .Select(child => child.gameObject).ToArray();
        SetArray(hudData,"fightContents",contents);
        MiniwowBattleFidelitySetup.ApplyBorders();
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(widgets + "UIBattlePassage.prefab");
        var overlay = existing ? existing.gameObject
            : (GameObject)PrefabUtility.InstantiatePrefab(template,hud.transform);
        var rt = (RectTransform)overlay.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var view = overlay.GetComponent<BattlePassageView>() ?? overlay.AddComponent<BattlePassageView>();
        hudData.FindProperty("passage").objectReferenceValue = view;
        var data = new MiniwowBattleAuthoring(view);
        var nodes = overlay.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name)
            .ToDictionary(g=>g.Key,g=>g.First());
        void Link(string field, Object val) { data.FindProperty(field).objectReferenceValue = val; }
        void Group(string field, string id) { Link(field,nodes[id].gameObject); }
        void One<T>(string field,string id) where T:Component { Link(field,nodes[id].GetComponent<T>()); }
        void Many<T>(string field,string prefix,int start=0) where T:Component
        {
            SetArray(data,field,Enumerable.Range(start,3).Select(i=>nodes[prefix+i].GetComponent<T>()).ToArray());
        }
        void Groups(string field,string prefix)
        {
            SetArray(data,field,Enumerable.Range(0,3).Select(i=>nodes[prefix+i].gameObject).ToArray());
        }
        var portalNode = nodes["Portal"].gameObject;
        var portalImage = portalNode.GetComponent<Image>();
        if (portalImage) Object.DestroyImmediate(portalImage);
        var surface = portalNode.GetComponent<RawImage>();
        if (surface) Object.DestroyImmediate(surface);
        portalNode.SetActive(false);
        Link("portalPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(scene+"Effects/e_chuansongmen_1.prefab"));
        Link("mageModel", MiniwowBattleSceneSetup.ImportModel("npc_mage"));
        Group("statistics", "Statistics");
        Group("portalName", "PortalName");
        Group("portalLabelBacking", "PortalNameBacking");
        Group("questIcon", "QuestIcon");
        One<RectTransform>("questRibbon", "Scroll");
        One<Image>("questBadge", "QuestBadge");
        Group("questCheck", "QuestCheck");
        Group("loadingBlack", "LoadingBlack");
        Group("loadingArt", "ReturnArt");
        Many<RectTransform>("gatheringGroups", "GatherTeamGroup");
        Many<RectTransform>("gatheringHeads", "GatherHeadIcon");
        SetArray(data, "gatheringEmptyHeads", Enumerable.Range(0, 12).Select(index =>
            nodes["Slot" + (index / 4) + "_" + (index % 4 + 1)].GetComponent<RectTransform>()).ToArray());
        Many<RectTransform>("gatheringLevelShields", "GatherLevelShield");
        Many<Text>("gatheringLevels", "GatherLevel");

        SetArray(data,"gatheringCircles",Enumerable.Range(1,3).Select(i => nodes["Circle"+i].gameObject).ToArray());
        Link("gatheringHealthTemplate", BuildGatheringHealth());
        data.FindProperty("gatheringModelScale").floatValue = 1.65f;
        data.FindProperty("gatheringMoveSpeed").floatValue = 3.2f * 3f;
        data.FindProperty("gatheringTransferSlots").intValue = 15;
        data.FindProperty("gatheringTransferSpread").floatValue = 2.5f;
        var nativeScales = data.FindProperty("gatheringPartScales");
        nativeScales.arraySize = 3;
        nativeScales.GetArrayElementAtIndex(0).floatValue = 1.053f;
        nativeScales.GetArrayElementAtIndex(1).floatValue = 1f;
        nativeScales.GetArrayElementAtIndex(2).floatValue = 1f;
        One<Text>("statisticsText", "StatsText");
        One<Button>("statisticsClose", "StatsClose");
        Many<Button>("statisticsButtons", "StatsClick");
        Group("gather","Gather");
        Group("panel","GatherPanel");
        Group("lanes","LaneOverlays");
        Group("outcome","OutcomeDetails");
        var hudNodes = hud.GetComponentsInChildren<Transform>(true)
            .GroupBy(node => node.name).ToDictionary(group => group.Key, group => group.First());
        Link("outcomeBackdrop", hudNodes["SummaryBacking"].GetComponent<Image>());
        hudData.FindProperty("resultUnderlay").objectReferenceValue = hudNodes["Backdrop"].gameObject;
        Group("loading","ReturnLoading");

        One<RectTransform>("portal","Portal");
        One<Button>("depart","DepartClick");
        One<Button>("back","GatherBack");
        One<Text>("status","GatherStatus");
        var sourceUI = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(
            "../tools/first-battle/fidelity/exact/source-ui.json"));
        var headerTrack = sourceUI["components"].Single(component => (string)component["name"] == "GatherHeroPage")
            ["transitions"].Single(transition => (string)transition["name"] == "in")
            ["items"].Single(item => (string)item["name"] == "remainCount" && (int?)item["ease"] == 31);
        var points = headerTrack["customEase"].ToArray();
        var lengths = Enumerable.Range(0, points.Length - 1).Select(index =>
            Vector2.Distance(ReadPoint(points[index]["point"]), ReadPoint(points[index + 1]["point"]))).ToArray();
        float total = lengths.Sum();
        var samples = new Vector2[201];
        for (int index = 0; index <= 200; index++)
        {
            float distance = index / 200f * total;
            int segment = 0;
            while (segment < lengths.Length - 1 && distance >= lengths[segment])
                distance -= lengths[segment++];
            float progress = Mathf.Clamp01(distance / lengths[segment]);
            float inverse = 1 - progress;
            samples[index] = inverse * inverse * inverse * ReadPoint(points[segment]["point"])
                + 3 * inverse * inverse * progress * ReadPoint(points[segment]["control1"])
                + 3 * inverse * progress * progress * ReadPoint(points[segment]["control2"])
                + progress * progress * progress * ReadPoint(points[segment + 1]["point"]);
        }
        samples[0] = Vector2.zero;
        samples[200] = Vector2.one;
        Array.Sort(samples, (first, second) => first.x.CompareTo(second.x));
        var headerSamples = data.FindProperty("gatheringStatusEase");
        headerSamples.arraySize = samples.Length;
        for (int index = 0; index < samples.Length; index++)
            headerSamples.GetArrayElementAtIndex(index).vector2Value = samples[index];
        One<Image>("groupSeal","GroupSeal");
        One<Text>("clearTask","ClearTask");
        One<Text>("rewardCaption","RewardCaption");
        One<Text>("resultStage","ResultStage");
        One<Text>("loadingLabel","LoadingLabel");
        One<Image>("iris","Iris");
        Groups("warnings","Warning");
        Groups("bossBars","BossHud");
        Groups("laneEnds","LaneEnd");
        Many<Text>("warningText","WarningText");
        Many<Text>("bossNames","BossName");

        Many<Image>("seals","ResultSeal");
        Many<Image>("members","Member");
        var memberButtons = Enumerable.Range(0, 3).Select(index => {
            var node = nodes["Member" + index].gameObject;
            var button = node.GetComponent<Button>() ?? node.AddComponent<Button>();
            button.targetGraphic = node.GetComponent<Image>();
            return button;
        }).ToArray();

        Group("heroOperation", "HeroOperation");
        One<Button>("heroOperationClose", "HeroOperationClose");
        One<Button>("heroSwap", "HeroSwap");
        One<Button>("heroReplace", "HeroReplace");
        One<Image>("operatedPortrait", "OperatedPortrait");
        SetArray(data, "operatedLabels", new[] { "OperatedName", "OperatedLevel", "OperatedPower", "OperatedHealth" }
            .Select(name => nodes[name].GetComponent<Text>()).ToArray());
        nodes["HeroOperationClose"].GetComponent<Image>().color = Color.clear;
        nodes["HeroOperation"].gameObject.SetActive(false);
        Many<Image>("gatheringCards","GatherCard");
        Many<Image>("gatheringHeaders","GatherHeader");
        Link("emptyProfession", Art("expl_bg_64"));
        Link("activeProfession", Art("expl_bg_65"));
        SetArray(data,"gatheringProfessionCells",Enumerable.Range(0,9)
            .Select(i => nodes["GatherProfessionCell"+(i/3)+"_"+(i%3)].GetComponent<Image>()).ToArray());

        SetArray(data,"gatheringProfessionButtons",Enumerable.Range(0,9)
            .Select(i => nodes["GatherProfessionCell"+(i/3)+"_"+(i%3)].GetComponent<Button>()).ToArray());
        SetArray(data,"gatheringProfessionTexts",Enumerable.Range(0,9)
            .Select(i => nodes["GatherProfessionText"+(i/3)+"_"+(i%3)].GetComponent<Text>()).ToArray());
        SetArray(data,"resultProfessionTexts",Enumerable.Range(0,9)
            .Select(i => nodes["ResultProfessionText"+(i/3)+"_"+(i%3)].GetComponent<Text>()).ToArray());
        One<Button>("detailToggle", "DetailToggle");
        Groups("routeDetails", "RouteDetail");

        Many<Image>("cardSeals","CardSeal");
        SetArray(data,"overviewPortraits",Enumerable.Range(1,3).Select(i =>
            hud.GetComponentsInChildren<Image>(true).Single(image => image.name == "Portrait"+i)).ToArray());
        Many<Text>("teams","GatherTeam");
        Many<Text>("stats","GatherPower");
        Many<RectTransform>("gatheringPowerIcons", "GatherPowerIcon");
        Many<RectTransform>("settlementPowerIcons", "ResultPowerIcon");

        Many<Text>("resultTeams","ResultTeam");
        Many<Text>("resultStats","Power");
        var keys = new[] {125,129,133};
        var portraits=data.FindProperty("portraitKeys");
        portraits.arraySize=keys.Length;
        for(int i=0;i<3;i++) portraits.GetArrayElementAtIndex(i).intValue=keys[i];
        SetArray(data,"portraits",new[]{"hero_head_20025_native","hero_head_20029_native","hero_head_20033_native"}.Select(Art).ToArray());
        var bodies = new[]{"hero_20025_body","hero_20029_body","hero_20033_body"}.Select(Art).ToArray();
        SetArray(data,"bodyPortraits",bodies);
        var sizes = data.FindProperty("bodySizes");
        sizes.arraySize = 3;
        for (int i = 0; i < 3; i++)
            sizes.GetArrayElementAtIndex(i).vector2Value = bodies[i].rect.size;
        Link("bossAnnouncement",MiniwowBattleSceneSetup.ImportModel("e_ui_bosslaixi_1"));
        Link("defeat",Art("expl_bg_68"));
        Link("groupDefeat",Art("common_title_14_15"));
        Link("spineMaterial",AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Plugins/Spine/Runtime/spine-unity/Materials/SkeletonGraphic-PMATexture/SkeletonGraphicDefault.mat"));
        var irisPath=scene+"PortalIris.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(irisPath);
        if(!mat){mat=new Material(Shader.Find("Miniwow/PortalIris"));AssetDatabase.CreateAsset(mat,irisPath);}
        Link("irisTemplate",mat);
        var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf");
        foreach(var text in overlay.GetComponentsInChildren<Text>(true))
        {
            text.font = font;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }
        var defaultFont = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf");
        foreach (var text in overlay.GetComponentsInChildren<Text>(true).Where(text =>
            text.name.StartsWith("GatherProfessionText") || text.name.StartsWith("ResultProfessionText")
            || text.name.StartsWith("GatherLevel") || text.name.StartsWith("ResultLevel")
            || text.name == "ResultStage" || text.name == "RewardCaption" || text.name == "RewardQuantity"))
            text.font = defaultFont;
        foreach(var image in overlay.GetComponentsInChildren<Image>(true))
        {
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 2f / 3f;
            image.raycastTarget = image.GetComponent<Button>() != null;
            if (image.sprite && image.sprite.border.sqrMagnitude > 0)
                image.type = Image.Type.Sliced;
        }
        nodes["GatherStatus"].GetComponent<Text>().supportRichText = true;
        nodes["GatherStatus"].GetComponent<Text>().color = new Color32(34,16,4,255);
        foreach (var cell in nodes.Values.Where(node => node.name.StartsWith("ResultProfessionCell")))
            cell.GetComponent<Image>().color = new Color32(231,197,155,255);

        for(int i=0;i<3;i++)
        {
            var fill=nodes["BossFill"+i].GetComponent<Image>();
            fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;
            nodes["Shade"+i].GetComponent<Image>().color=new Color(0,0,0,.65f);
            nodes["RedStrip"+i].gameObject.SetActive(false);
            nodes["WarningText"+i].gameObject.SetActive(false);
            foreach (var slot in nodes.Values.Where(t => t.name.StartsWith("Slot"+i+"_")
                || t.name.StartsWith("ResultSlot"+i+"_")))
                slot.GetComponent<Image>().color = Color.white;
            nodes["Slot" + i + "_0"].gameObject.SetActive(false);
            var teamTitle = nodes["GatherTeam"+i].GetComponent<Text>();
            teamTitle.color = new Color32(245,219,178,255);
            var outline = teamTitle.GetComponent<Outline>() ?? teamTitle.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(67,41,17,255);
            outline.effectDistance = new Vector2(2,-2);
            nodes["GatherRoles"+i].gameObject.SetActive(false);
            nodes["ResultRoles"+i].gameObject.SetActive(false);
            nodes["GatherPower"+i].GetComponent<Text>().color=new Color32(96,39,6,255);
            nodes["Power"+i].GetComponent<Text>().color=new Color32(96,39,6,255);
            nodes["GatherRoles"+i].GetComponent<Text>().color=new Color(.25f,.14f,.08f);
            nodes["ResultRoles"+i].GetComponent<Text>().color=new Color(.25f,.14f,.08f);
            nodes["ResultTeam"+i].GetComponent<Text>().color=new Color32(74,33,11,255);
            nodes["Circle"+(i+1)].GetComponent<Image>().color=new Color(1,.89f,.58f,.72f);
        }

        for (int i = 1; i <= 3; i++)
        {
            var card = hud.GetComponentsInChildren<Image>(true).Single(image => image.name == "Card"+i);
            card.type = Image.Type.Sliced;
            card.preserveAspect = false;
            card.pixelsPerUnitMultiplier = 2f / 3f;
            if (nodes.TryGetValue("RouteHealth" + (i - 1), out var legacyHealth))
            {
                var health = legacyHealth.GetComponent<Image>();
                health.type = Image.Type.Filled;
                health.fillMethod = Image.FillMethod.Horizontal;
                health.color = new Color(.3f, .75f, .2f);
            }
        }
        nodes["RewardBacking"].GetComponent<Image>().color=new Color(.16f,.12f,.10f,.95f);
        nodes["Scroll"].GetComponent<RectTransform>().pivot = new Vector2(.5f,.5f);
        nodes["LoadingBlack"].GetComponent<Image>().color = Color.black;
        nodes["RewardCaption"].GetComponent<Text>().horizontalOverflow = HorizontalWrapMode.Wrap;
        nodes["ClearTask"].GetComponent<Text>().fontSize = 36;
        nodes["QuestBadge"].GetComponent<Image>().color = new Color32(136,103,74,255);
        nodes["ResultStage"].GetComponent<Text>().color = new Color32(245,166,29,255);
        var stageOutline = nodes["ResultStage"].GetComponent<Outline>() ?? nodes["ResultStage"].gameObject.AddComponent<Outline>();
        stageOutline.effectColor = new Color32(37,26,22,255);
        stageOutline.effectDistance = new Vector2(3,-3);
        for (int i = 0; i < 3; i++)
        {
            var group = nodes["GatherTeamGroup"+i].GetComponent<RectTransform>();
            group.pivot = new Vector2(.5f,.5f);
            nodes["GatherHeadIcon"+i].GetComponent<RectTransform>().pivot = new Vector2(.5f,.5f);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        MiniwowBattleResultSetup.Apply(hud);
        MiniwowBattleTransitionSetup.Apply(hud);
        hudData.FindProperty("returnSprite").objectReferenceValue=Art("common_button_2");
        if (includeRoomEffects)
            BindEffects();
    }

    /// <summary>Reads a detached source curve point for native authoring.</summary>
    /// <param name="point">Two original single-precision coordinates.</param>
    /// <returns>The source curve point.</returns>
    private static Vector2 ReadPoint(Newtonsoft.Json.Linq.JToken point)
    {
        return new Vector2((float)point[0], (float)point[1]);
    }

    private static Sprite Art(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(widgets+"Images/"+name+".png");
    }

    /// <summary>Restores the native exploration bar's measured quad transforms and source textures.</summary>
    /// <returns>The source-owned health presentation prefab.</returns>
    private static GameObject BuildGatheringHealth()
    {
        const string directory = "Assets/Data/Scenes/FirstBattle/Health/";
        Directory.CreateDirectory(directory);
        var materials = new Material[2];
        string[] textures = { "fight_bg_4_0", "fight_bg_4" };
        for (int index = 0; index < textures.Length; index++)
        {
            string path = directory + textures[index] + ".png";
            File.Copy("../extracted-resources/assets/data/spines/attrbar/image/" + textures[index] + ".png", path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            string materialPath = directory + textures[index] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Miniwow/WorldProgress"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            materials[index] = material;
        }

        var root = new GameObject("GatheringHealth");
        try
        {
            var bar = new GameObject("hpBar").transform;
            bar.SetParent(root.transform, false);
            bar.localPosition = new Vector3(0, -.08f, 0);
            bar.localScale = new Vector3(.6f, .1f, .1f);
            MeshRenderer foreground = null;
            for (int index = 0; index < 2; index++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = index == 0 ? "Background" : "Foreground";
                quad.transform.SetParent(bar, false);
                quad.transform.localPosition = new Vector3(0, 0, index == 0 ? 0 : -.1f);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                var renderer = quad.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = materials[index];
                renderer.sortingOrder = 10 + index;
                if (index == 1)
                    foreground = renderer;
            }
            var view = root.AddComponent<BattleGatheringHealth>();
            var data = new SerializedObject(view);
            data.FindProperty("foreground").objectReferenceValue = foreground;
            data.ApplyModifiedPropertiesWithoutUndo();
            string prefab = directory + "GatheringHealth.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefab);

            return AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void SetArray(SerializedObject data,string field,Object[] values)
    {
        var prop=data.FindProperty(field);
        prop.arraySize=values.Length;
        for(int i=0;i<values.Length;i++) prop.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
    }

    private static void BindEffects()
    {
        var room=PrefabUtility.LoadPrefabContents(scene+"map_0.prefab");
        try
        {
            BindEffects(room);
            PrefabUtility.SaveAsPrefabAsset(room,scene+"map_0.prefab");
        }
        finally {PrefabUtility.UnloadPrefabContents(room);}
    }

    /// <summary>Uses the same production operation on concrete battle component bindings.</summary>
    private static void SetArray(MiniwowBattleAuthoring data,string field,Object[] values)
    {
        var prop=data.FindProperty(field);
        prop.arraySize=values.Length;
        for(int i=0;i<values.Length;i++) prop.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
    }

    /// <summary>Rebuilds the original legacy effects on an explicit isolated or production room.</summary>
    /// <param name="room">Native room hierarchy owned by the caller.</param>
    internal static void BindEffects(GameObject room)
    {
        var data=new MiniwowBattleAuthoring(room.GetComponent<BattleLaneView>());
        int[] keys = { 20001, 30012, 30018, 30001, 30030, 30044, 30003, 8000001, 2002901,
            2002501, 2003301, 30026 };
        string[] casts = { "ef_yx_1_attack", "DaggerCast", "GunCast", null, "DaggerCast", null,
            "DaggerCast", "BossWarning", "ShadowCast", "ef_yx_1_attack", "GunCast", "DaggerCast" };
        string[] hits = { "ef_yx_1_attack_hit", "DaggerHit", "HitSpark", "HitSpark", "HitSpark",
            "HitSpark", "HitSpark", "BossImpact", null, "ef_yx_1_attack_hit", "HitSpark", "HitSpark" };
        var effectKeys = data.FindProperty("effectKeys");
        effectKeys.arraySize = keys.Length;
        for (int i = 0; i < keys.Length; i++)
            effectKeys.GetArrayElementAtIndex(i).intValue = keys[i];

        SetArray(data, "castEffects", casts.Select(key => key == null ? null :
            AssetDatabase.LoadAssetAtPath<GameObject>(scene + "Effects/" + key + ".prefab")).ToArray());
        SetArray(data, "hitEffects", hits.Select(key => key == null ? null :
            AssetDatabase.LoadAssetAtPath<GameObject>(scene + "Effects/" + key + ".prefab")).ToArray());
        data.FindProperty("projectilePrefab").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(scene + "Effects/Bullet.prefab");
        data.FindProperty("bossFinish").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(scene + "Effects/BossFinish.prefab");
        data.FindProperty("defeatDebris").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<GameObject>(scene + "Effects/ef_guai_dead.prefab");
        var iconImporter = (TextureImporter)AssetImporter.GetAtPath(scene + "Effects/buff_23.png");
        iconImporter.textureType = TextureImporterType.Sprite;
        iconImporter.spritePixelsPerUnit = 100;
        iconImporter.SaveAndReimport();
        var monsterKeys = data.FindProperty("monsterIds");
        var monsterModels = data.FindProperty("monsterModels");
        if (monsterKeys.arraySize == 4)
        {
            monsterKeys.arraySize = monsterModels.arraySize = 5;
            monsterKeys.GetArrayElementAtIndex(4).intValue = 30003;
            monsterModels.GetArrayElementAtIndex(4).objectReferenceValue =
                MiniwowBattleSceneSetup.ImportModel("moster_37_zhizhu");
        }
        data.FindProperty("comboIcon").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Sprite>(scene + "Effects/buff_23.png");
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
