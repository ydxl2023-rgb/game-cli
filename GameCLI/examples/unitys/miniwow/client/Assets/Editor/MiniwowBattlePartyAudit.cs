using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Reads installed battle resources and bindings without changing assets or entering play mode.</summary>
public static class MiniwowBattlePartyAudit
{
    /// <summary>Reviewed source evidence outside the Unity asset directory.</summary>
    private const string evidence = "../tools/multi-party-battle/b/";

    /// <summary>Installed battle widget directory.</summary>
    private const string widgets = "Assets/Data/Widgets/Battle/";

    /// <summary>Installed original battle room directory.</summary>
    private const string scene = "Assets/Data/Scenes/FirstBattle/";

    /// <summary>Returns structured comparisons of actual installed resources against frozen source evidence.</summary>
    /// <returns>Read-only evidence and explicit errors; this does not grant visual or gameplay acceptance.</returns>
    public static string Audit()
    {
        var errors = new JArray();

        var report = new JObject {
            ["readOnly"] = true, ["visualAcceptance"] = false,
            ["unityVersion"] = Application.unityVersion, ["errors"] = errors,
            ["comparisonPolicy"] = new JArray("Only source PPtr(0,0) maps to native instanceID:0.",
                "Only an absent source curve-key tangentMode maps to native tangentMode:0.",
                "Only absent source CustomDataModule Inspector labels map to exact Color/X/Y/Z/W defaults.",
                "All other object fields, pointer values and tangentMode values are compared.")
        };

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            errors.Add("Audit requires edit mode.");
            report["ok"] = false;
            return report.ToString();
        }

        Section("shader", () => ShaderMessages(errors), report, errors);
        Section("evidence", () => Evidence(errors), report, errors);
        Section("materials", () => Materials(errors), report, errors);
        Section("samplers", () => Samplers(errors), report, errors);
        Section("particleStreams", () => ParticleStreams(errors), report, errors);
        Section("room", () => Room(errors), report, errors);
        Section("hud", () => Hud(errors), report, errors);
        Section("rewards", () => Rewards(Load<GameObject>(widgets + "UIFight.prefab")
            .GetComponent<UIFight>(), null, false, errors), report, errors);
        report["normalizationsApplied"] = report["particleStreams"] is JArray particleRows
            ? new JArray(particleRows.SelectMany(row => row["normalizationsApplied"].Children())
                .Select(value => value.DeepClone())) : new JArray();
        report["ok"] = errors.Count == 0;
        return report.ToString();
    }

    /// <summary>Reads card ownership or compares the visible live settlement with its committed grant.</summary>
    /// <returns>Actual card ownership, sprites, quantities and explicit mismatches without changing the page.</returns>
    public static string AuditRewards()
    {
        var errors = new JArray();

        var report = new JObject { ["readOnly"] = true, ["visualAcceptance"] = false,
            ["runtime"] = EditorApplication.isPlaying, ["errors"] = errors };

        Section("rewards", () => {
            if (!EditorApplication.isPlaying)
                return Rewards(Load<GameObject>(widgets + "UIFight.prefab").GetComponent<UIFight>(),
                    null, false, errors);

            var screen = Object.FindObjectsOfType<UIFight>(true).SingleOrDefault();
            if (!screen)
                throw new InvalidOperationException("No unique live UIFight for result inspection.");

            var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
            var settled = home.village.Snapshot().lastFight;
            if (settled == null)
                throw new InvalidOperationException("No committed result for live reward comparison.");

            return Rewards(screen, settled, true, errors);
        }, report, errors);
        report["ok"] = errors.Count == 0;
        return report.ToString();
    }

    /// <summary>Compares card descendants and displayed values against actual accepted reward items.</summary>
    /// <param name="screen">Existing prefab or live fight screen.</param>
    /// <param name="settled">Actual committed report for runtime comparison, or null in edit mode.</param>
    /// <param name="runtime">Whether displayed values must match the committed reward list.</param>
    /// <param name="errors">Explicit hierarchy and content failures.</param>
    /// <returns>Current parent-child identities, content and the committed expectations.</returns>
    private static JToken Rewards(UIFight screen, FightReport settled, bool runtime, JArray errors)
    {
        var hud = new SerializedObject(screen);
        var passage = hud.FindProperty("passage").objectReferenceValue as BattlePassageView;
        if (!passage)
            throw new InvalidOperationException("Missing real reward passage.");

        var data = new MiniwowBattleAuthoring(passage, false);
        var outcome = data.FindProperty("outcome").objectReferenceValue as GameObject;
        Check(!runtime || outcome && outcome.activeInHierarchy, "Live settlement page is not visible", errors);
        var inputs = JObject.Parse(File.ReadAllText(evidence + "battle-input-v9/bindings.json"));
        var cards = data.FindProperty("rewardCards");
        var icons = data.FindProperty("rewardIcons");
        var quantities = data.FindProperty("rewardQuantities");
        var keys = data.FindProperty("rewardIconKeys");
        var sprites = data.FindProperty("rewardIconSprites");
        int expectedCount = inputs["rewards"].Count();
        Check(cards.arraySize == expectedCount && icons.arraySize == expectedCount
            && quantities.arraySize == expectedCount, "Reward card binding count mismatch", errors);
        Check(keys.arraySize == sprites.arraySize && keys.arraySize >= expectedCount,
            "Reward artwork mapping count mismatch", errors);
        var mappedKeys = Enumerable.Range(0, keys.arraySize)
            .Select(index => keys.GetArrayElementAtIndex(index).intValue).ToArray();
        Check(mappedKeys.Distinct().Count() == mappedKeys.Length,
            "Reward artwork contains duplicate item keys", errors);
        Check(Enumerable.Range(0, sprites.arraySize).All(index =>
            sprites.GetArrayElementAtIndex(index).objectReferenceValue),
            "Reward artwork contains an unbound supported item", errors);
        var granted = settled?.grantedRewards;
        Check(!runtime || granted != null && granted.Count <= expectedCount,
            "Committed reward list is missing or exceeds bound cards", errors);
        var retired = passage.GetComponentsInChildren<Transform>(true).Where(node =>
            node.name.StartsWith("GrantedRewardIcon", StringComparison.Ordinal)
            || node.name.StartsWith("GrantedRewardQuantity", StringComparison.Ordinal)).ToArray();
        Check(retired.Length == 0, "Retired detached reward parts remain", errors);
        var rows = new JArray();
        int count = Math.Min(cards.arraySize, Math.Min(icons.arraySize, quantities.arraySize));
        for (int index = 0; index < count; index++)
        {
            var card = cards.GetArrayElementAtIndex(index).objectReferenceValue as GameObject;
            var icon = icons.GetArrayElementAtIndex(index).objectReferenceValue as Image;
            var quantity = quantities.GetArrayElementAtIndex(index).objectReferenceValue as Text;
            bool owned = card && icon && quantity && icon.transform.IsChildOf(card.transform)
                && quantity.transform.IsChildOf(card.transform);
            Check(owned, "Reward icon/count are not owned by card " + index, errors);
            Check(card && card.GetComponentsInChildren<Image>(true).Count(value => value.name == "Whistle") == 1,
                "Reward card has duplicate/missing icon: " + index, errors);
            Check(card && card.GetComponentsInChildren<Text>(true).Count(value => value.name == "RewardQuantity") == 1,
                "Reward card has duplicate/missing count: " + index, errors);
            bool visible = runtime && granted != null && index < granted.Count;
            int itemId = runtime ? visible ? granted[index].itemId : 0 : (int)inputs["rewards"][index]["id"];
            int art = Find(keys, itemId);
            var expectedSprite = art >= 0 && art < sprites.arraySize
                ? sprites.GetArrayElementAtIndex(art).objectReferenceValue as Sprite : null;
            if (!runtime || visible)
            {
                Check(expectedSprite && icon && icon.sprite == expectedSprite,
                    "Reward card sprite does not match item " + itemId, errors);
                if (runtime)
                    Check(quantity && quantity.text == granted[index].amount.ToString(),
                        "Reward card count does not match committed item " + itemId, errors);
            }
            if (runtime)
                Check(card && card.activeSelf == visible && icon && icon.gameObject.activeSelf == visible
                    && quantity && quantity.gameObject.activeSelf == visible,
                    "Reward card visibility does not match actual grant: " + index, errors);

            rows.Add(new JObject { ["index"] = index, ["card"] = Identity(card), ["icon"] = Identity(icon),
                ["quantity"] = Identity(quantity), ["ownedByCard"] = owned,
                ["active"] = card && card.activeInHierarchy, ["sprite"] = Identity(icon ? icon.sprite : null),
                ["text"] = quantity ? quantity.text : null, ["expectedItemId"] = itemId,
                ["expectedSprite"] = Identity(expectedSprite),
                ["expectedAmount"] = visible ? new JValue(granted[index].amount) : JValue.CreateNull() });
        }

        var ribbon = data.FindProperty("questRibbon").objectReferenceValue as RectTransform;
        var ribbonImage = ribbon ? ribbon.GetComponent<Image>() : null;
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        return new JObject { ["runtime"] = runtime, ["attemptId"] = settled?.attemptId,
            ["stageId"] = settled?.stageId, ["outcomeVisible"] = outcome && outcome.activeInHierarchy,
            ["retiredNodes"] = new JArray(retired.Select(node => Identity(node))), ["cards"] = rows,
            ["questRibbon"] = new JObject { ["identity"] = Identity(ribbon),
                ["active"] = ribbon && ribbon.gameObject.activeInHierarchy,
                ["alpha"] = ribbonImage ? new JValue(ribbonImage.color.a) : JValue.CreateNull(),
                ["questCompleted"] = JToken.FromObject(typeof(BattleOutcomeView)
                    .GetField("questCompleted", flags).GetValue(passage.GetComponent<BattleOutcomeView>())),
                ["outcomeTime"] = JToken.FromObject(typeof(BattleOutcomeView)
                    .GetField("outcomeTime", flags).GetValue(passage.GetComponent<BattleOutcomeView>())) } };
    }

    /// <summary>Records frozen evidence hashes and verifies original decoded program bytes.</summary>
    /// <param name="errors">Explicit source evidence failures.</param>
    /// <returns>Current input hashes and the original shader-program hash comparisons.</returns>
    private static JToken Evidence(JArray errors)
    {
        var hashes = new JObject();
        foreach (string file in new[] { "source-skill-shader-v10/index.json",
            "source-skill-shader-v10/program-audit.json",
            "source-skill-shader-v10/samplers.json", "battle-input-v9/bindings.json" })
            hashes[file] = Hash(evidence + file);
        Check((string)hashes["source-skill-shader-v10/index.json"]
            == "abc207bc8b3cc716d8fa96d98e231d4c239a186756a517bbe5a0012b0b3ac7eb",
            "Original material evidence hash changed", errors);
        Check((string)hashes["source-skill-shader-v10/program-audit.json"]
            == "b75d82773d48d61814428674acc643a9ff3e2b5875a7d6daba158e43f932cfaf",
            "Original program evidence hash changed", errors);
        Check((string)hashes["source-skill-shader-v10/samplers.json"]
            == "371e7f7c1b6702f1d4d09a3855b56b9c25966089edc9b9a0117a060d62d450c9",
            "Original sampler evidence hash changed", errors);
        var programs = JObject.Parse(File.ReadAllText(evidence + "source-skill-shader-v10/program-audit.json"));
        var entries = new JArray();
        foreach (var program in programs["programs"])
        {
            string path = evidence + "source-skill-shader-v10/program-" + (int)program["index"] + ".glsl";
            string actual = Hash(path);
            Check(actual == (string)program["sha256"], "Original GLSL hash changed: " + path, errors);
            entries.Add(new JObject { ["program"] = program["index"].DeepClone(), ["sha256"] = actual });
        }

        return new JObject { ["files"] = hashes, ["programs"] = entries,
            ["rawTemplateSha256"] = Hash(widgets + "UIBattlePassage.prefab") };
    }

    /// <summary>Keeps independent read failures visible without suppressing the remaining audit sections.</summary>
    /// <param name="name">Structured result key.</param>
    /// <param name="read">Read-only section operation.</param>
    /// <param name="report">Result receiving actual evidence.</param>
    /// <param name="errors">Explicit mismatch and read failures.</param>
    private static void Section(string name, Func<JToken> read, JObject report, JArray errors)
    {
        try { report[name] = read(); }
        catch (Exception exception)
        {
            errors.Add(name + ": " + exception.GetType().Name + ": " + exception.Message);
        }
    }

    /// <summary>Reads current shader compiler messages using the installed Unity overload.</summary>
    /// <param name="errors">Explicit shader failures.</param>
    /// <returns>The actual shader identity and messages.</returns>
    private static JToken ShaderMessages(JArray errors)
    {
        var shader = Load<Shader>(widgets + "SourceBattleParticle.shader");
        var messages = new JArray();
        foreach (var message in ShaderUtil.GetShaderMessages(shader))
        {
            messages.Add(new JObject {
                ["message"] = message.message, ["details"] = message.messageDetails,
                ["file"] = message.file, ["line"] = message.line,
                ["platform"] = message.platform.ToString(), ["severity"] = message.severity.ToString()
            });

            Check(message.severity.ToString() != "Error", "Shader compiler error: " + message.message, errors);
        }

        return new JObject { ["asset"] = Identity(shader), ["name"] = shader.name, ["messages"] = messages };
    }

    /// <summary>Compares actual program uniforms and original render-state fields.</summary>
    /// <param name="errors">Explicit material mismatches.</param>
    /// <returns>All 36 installed material comparisons, including the original trail material.</returns>
    private static JToken Materials(JArray errors)
    {
        var source = JObject.Parse(File.ReadAllText(evidence + "source-skill-shader-v10/index.json"));
        var programs = JObject.Parse(File.ReadAllText(evidence + "source-skill-shader-v10/program-audit.json"));
        var rows = new JArray();
        foreach (var row in source["materials"])
        {
            string name = (string)row["name"];
            try { rows.Add(Material(row, programs, errors)); }
            catch (Exception exception)
            {
                errors.Add("Material " + name + ": " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        Check(rows.Count == 36, "Expected 36 original skill materials; read " + rows.Count, errors);
        return rows;
    }

    /// <summary>Reads one actual material and compares source-active state.</summary>
    /// <param name="row">Original material identity and consumer evidence.</param>
    /// <param name="programs">Exact decoded GLSL uniform inventory.</param>
    /// <param name="errors">Explicit mismatches.</param>
    /// <returns>Actual material values and their original expectations.</returns>
    private static JToken Material(JToken row, JObject programs, JArray errors)
    {
        string name = (string)row["name"];
        var material = Load<Material>(widgets + "RecoveredSkills/" + name + ".mat");
        var native = row["source"];
        var saved = native["m_SavedProperties"];
        var keys = new HashSet<string>(programs["programs"]
            .Where(program => row["programs"].Values<int>().Contains((int)program["index"]))
            .SelectMany(program => program["activeUniforms"].Values<string>()));
        keys.UnionWith(new[] { "_BlendModeSrc", "_BlendModeDst", "_CullMode", "_ZWriteMode", "_ZTestMode",
            "_Stencil", "_StencilComp", "_StencilOp", "_StencilReadMask", "_StencilWriteMask" });
        var values = new JArray();
        var expectedKeywords = row["keywords"].Values<string>().OrderBy(value => value).ToArray();
        var actualKeywords = material.shaderKeywords.OrderBy(value => value).ToArray();
        Check(material.shader && material.shader.name == "Miniwow/SourceBattleParticle",
            name + ": shader mismatch", errors);
        Check(actualKeywords.SequenceEqual(expectedKeywords), name + ": keyword mismatch", errors);
        Check(material.renderQueue == (int)native["m_CustomRenderQueue"]
            || (int)native["m_CustomRenderQueue"] == -1 && material.renderQueue == material.shader.renderQueue,
            name + ": render queue mismatch", errors);
        foreach (string key in keys.OrderBy(value => value))
        {
            if (key == "_Time" || key.EndsWith("_ST", StringComparison.Ordinal))
                continue;

            Check(material.HasProperty(key), name + ": missing active property " + key, errors);
            if (!material.HasProperty(key))
                continue;

            var number = saved["m_Floats"].FirstOrDefault(pair => (string)pair[0] == key);
            var color = saved["m_Colors"].FirstOrDefault(pair => (string)pair[0] == key);
            var texture = saved["m_TexEnvs"].FirstOrDefault(pair => (string)pair[0] == key);
            if (number != null)
            {
                float actual = material.GetFloat(key);
                Check(Near(actual, (float)number[1]), name + ": " + key + " mismatch", errors);
                values.Add(new JObject { ["property"] = key, ["actual"] = actual,
                    ["expected"] = number[1].DeepClone() });
            }
            else if (color != null)
            {
                var actual = Numbers(material.GetVector(key));
                var expected = Numbers(color[1]);
                Check(EqualNumbers(actual, expected), name + ": " + key + " mismatch", errors);
                values.Add(new JObject { ["property"] = key, ["actual"] = actual, ["expected"] = expected });
            }
            else if (texture != null)
            {
                string expected = (string)row["textures"][key];
                var actual = material.GetTexture(key);
                string actualPath = actual ? AssetDatabase.GetAssetPath(actual) : null;
                Check(string.IsNullOrEmpty(expected) ? string.IsNullOrEmpty(actualPath)
                    || actualPath.IndexOf("unity default resources", StringComparison.OrdinalIgnoreCase) >= 0
                    || actualPath == "Resources/unity_builtin_extra"
                    : actualPath == expected, name + ": " + key + " texture mismatch", errors);
                var scale = material.GetTextureScale(key);
                var offset = material.GetTextureOffset(key);
                var coordinates = new JArray(scale.x, scale.y, offset.x, offset.y);
                var expectedCoordinates = new JArray(texture[1]["m_Scale"]["x"], texture[1]["m_Scale"]["y"],
                    texture[1]["m_Offset"]["x"], texture[1]["m_Offset"]["y"]);
                Check(EqualNumbers(coordinates, expectedCoordinates),
                    name + ": " + key + " scale/offset mismatch", errors);
                values.Add(new JObject { ["property"] = key, ["actual"] = Identity(actual), ["expectedPath"] = expected,
                    ["scaleOffset"] = coordinates, ["expectedScaleOffset"] = expectedCoordinates });
            }
            else
                errors.Add(name + ": original active value missing: " + key);
        }

        return new JObject { ["name"] = name, ["asset"] = Identity(material), ["shader"] = Identity(material.shader),
            ["keywords"] = new JArray(actualKeywords), ["expectedKeywords"] = new JArray(expectedKeywords),
            ["renderQueue"] = material.renderQueue, ["expectedQueue"] = native["m_CustomRenderQueue"].DeepClone(),
            ["programs"] = row["programs"].DeepClone(), ["activeValues"] = values,
            ["sourceIdentity"] = row["identity"].DeepClone() };
    }

    /// <summary>Compares all 37 installed texture sampler settings to original Texture2D objects.</summary>
    /// <param name="errors">Explicit sampler mismatches.</param>
    /// <returns>Actual and original sampler settings.</returns>
    private static JToken Samplers(JArray errors)
    {
        var rows = new JArray();
        foreach (var row in JArray.Parse(File.ReadAllText(evidence + "source-skill-shader-v10/samplers.json")))
        {
            string path = (string)row["destination"];
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
            {
                errors.Add("Missing texture importer: " + path);
                continue;
            }

            var actual = new JObject { ["m_FilterMode"] = (int)importer.filterMode, ["m_Aniso"] = importer.anisoLevel,
                ["m_MipBias"] = importer.mipMapBias, ["m_WrapU"] = (int)importer.wrapModeU,
                ["m_WrapV"] = (int)importer.wrapModeV, ["m_WrapW"] = (int)importer.wrapModeW };
            foreach (var expected in ((JObject)row["settings"]).Properties())
                Check(Near((float)actual[expected.Name], (float)expected.Value),
                    path + ": sampler " + expected.Name, errors);
            rows.Add(new JObject { ["asset"] = Identity(Load<Texture2D>(path)), ["actual"] = actual,
                ["expected"] = row["settings"].DeepClone() });
        }

        Check(rows.Count == 37, "Expected 37 skill texture samplers; read " + rows.Count, errors);
        return rows;
    }

    /// <summary>Reads the native claw custom curves and both projectile renderer and trail consumers.</summary>
    /// <param name="errors">Explicit particle mismatches.</param>
    /// <returns>Actual native stream lists and serialized source-compatible particle fields.</returns>
    private static JToken ParticleStreams(JArray errors)
    {
        var rows = new JArray();
        foreach (string file in new[] { "extra-effects-source.json",
            "extra-effects-02-source.json", "extra-effects-03-source.json" })
            foreach (var source in JArray.Parse(File.ReadAllText("../tools/multi-party-battle/" + file)))
            {
                string name = (string)source["name"];
                if (name != "ef_pre_gw_zhua_hit_01" && name != "ef_pre_gw_biaoqiang_zd_01"
                    && name != "ef_pre_gw_gongjian_zd_01")
                    continue;

                var prefab = Load<GameObject>(widgets + "RecoveredSkills/" + name + ".prefab");
                ReadParticleNode(source, prefab.transform, name, rows, errors);
            }

        Check(rows.Count == 3, "Expected claw and two projectile particle consumers; read " + rows.Count, errors);
        return rows;
    }

    /// <summary>Follows exact original hierarchy paths without instantiating or simulating particles.</summary>
    /// <param name="source">One frozen original particle node.</param>
    /// <param name="node">Installed prefab node at that exact path.</param>
    /// <param name="path">Readable source hierarchy path.</param>
    /// <param name="rows">Matched consumer evidence.</param>
    /// <param name="errors">Explicit hierarchy and native-data mismatches.</param>
    private static void ReadParticleNode(JToken source, Transform node, string path, JArray rows, JArray errors)
    {
        if (!node)
        {
            errors.Add("Missing particle node: " + path);
            return;
        }

        string materialName = (string)source["material"]?["m_Name"];
        if (materialName == "ef_tex_zhua_3x3_01" || materialName == "ef_mat_zd_biaoqiang_01"
            || materialName == "ef_mat_zd_gongjian_01")
        {
            var renderer = node.GetComponent<ParticleSystemRenderer>();
            var particles = node.GetComponent<ParticleSystem>();
            if (!renderer || !particles)
                throw new InvalidOperationException("Missing native particle consumer: " + path);

            var streams = new List<ParticleSystemVertexStream>();
            renderer.GetActiveVertexStreams(streams);
            var trails = new List<ParticleSystemVertexStream>();
            renderer.GetActiveTrailVertexStreams(trails);
            var actualRenderer = JObject.Parse(EditorJsonUtility.ToJson(renderer))["ParticleSystemRenderer"];
            var actualParticles = JObject.Parse(EditorJsonUtility.ToJson(particles))["ParticleSystem"];
            var expectedStreams = source["renderer"]["m_VertexStreams"].Values<int>().ToArray();
            if ((bool)source["renderer"]["m_UseCustomVertexStreams"])
                Check(streams.Select(value => (int)value).SequenceEqual(expectedStreams),
                    path + ": active custom vertex streams mismatch", errors);
            Check(JsonNumbersEqual(actualRenderer["m_VertexStreams"], source["renderer"]["m_VertexStreams"]),
                path + ": serialized vertex streams mismatch", errors);
            Check(JToken.DeepEquals(actualRenderer["m_UseCustomVertexStreams"],
                source["renderer"]["m_UseCustomVertexStreams"]),
                path + ": custom stream flag mismatch", errors);
            var normalizations = new JArray();
            Check(JsonNumbersEqual(actualParticles["CustomDataModule"], source["particles"]["CustomDataModule"],
                normalizations, path + "/CustomDataModule"),
                path + ": custom data module mismatch", errors);
            Check(JsonNumbersEqual(actualParticles["UVModule"], source["particles"]["UVModule"],
                normalizations, path + "/UVModule"),
                path + ": UV module mismatch", errors);
            Check(renderer.sharedMaterial && renderer.sharedMaterial.name == materialName,
                path + ": material mismatch", errors);
            string trailName = (string)source["trail"]?["material"]?["m_Name"];
            if (trailName != null)
                Check(renderer.trailMaterial && renderer.trailMaterial.name == trailName,
                    path + ": trail material mismatch", errors);

            var custom = particles.customData;
            var vectors = new JArray();
            if (custom.GetMode(ParticleSystemCustomData.Custom1) == ParticleSystemCustomDataMode.Vector)
                for (int index = 0; index < custom.GetVectorComponentCount(ParticleSystemCustomData.Custom1); index++)
                {
                    var curve = custom.GetVector(ParticleSystemCustomData.Custom1, index);
                    vectors.Add(new JObject { ["component"] = index, ["mode"] = curve.mode.ToString(),
                        ["multiplier"] = curve.curveMultiplier, ["constant"] = curve.constant,
                        ["keys"] = JArray.FromObject(curve.curve == null
                            ? Array.Empty<Keyframe>() : curve.curve.keys) });
                }

            rows.Add(new JObject { ["path"] = path,
                ["normalizationsApplied"] = normalizations,
                ["rendererVersion"] = actualRenderer["serializedVersion"]?.DeepClone(),
                ["sourceRendererVersion"] = source["renderer"]["serializedVersion"]?.DeepClone(),
                ["particleVersion"] = actualParticles["serializedVersion"]?.DeepClone(),
                ["sourceParticleVersion"] = source["particles"]["serializedVersion"]?.DeepClone(),
                ["activeStreams"] = new JArray(streams.Select(value => value.ToString())),
                ["activeStreamIds"] = new JArray(streams.Select(value => (int)value)),
                ["expectedStreamIds"] = source["renderer"]["m_VertexStreams"].DeepClone(),
                ["usesCustomStreams"] = actualRenderer["m_UseCustomVertexStreams"]?.DeepClone(),
                ["serializedStreamIds"] = actualRenderer["m_VertexStreams"]?.DeepClone(),
                ["activeTrailStreams"] = new JArray(trails.Select(value => value.ToString())),
                ["material"] = Identity(renderer.sharedMaterial), ["trailMaterial"] = Identity(renderer.trailMaterial),
                ["customEnabled"] = custom.enabled,
                ["customMode"] = custom.GetMode(ParticleSystemCustomData.Custom1).ToString(),
                ["vectors"] = vectors, ["actualCustomData"] = actualParticles["CustomDataModule"]?.DeepClone(),
                ["expectedCustomData"] = source["particles"]["CustomDataModule"].DeepClone(),
                ["actualUVModule"] = actualParticles["UVModule"]?.DeepClone(),
                ["expectedUVModule"] = source["particles"]["UVModule"].DeepClone() });
        }

        foreach (var child in source["children"])
            ReadParticleNode(child, node.Find((string)child["name"]), path + "/" + (string)child["name"], rows, errors);
    }

    /// <summary>Checks all 19 exact source effect mappings and installed enemy model identities.</summary>
    /// <param name="errors">Explicit room binding mismatches.</param>
    /// <returns>Actual effect and model paths and GUIDs.</returns>
    private static JToken Room(JArray errors)
    {
        var inputs = JObject.Parse(File.ReadAllText(evidence + "battle-input-v9/bindings.json"));
        var root = Load<GameObject>(scene + "map_0.prefab");
        var data = new MiniwowBattleAuthoring(root.GetComponent<BattleLaneView>(), false);
        var keys = data.FindProperty("sourceEffectKeys");
        Check(keys.arraySize == 19, "Room must have 19 reviewed source effect keys", errors);
        var effects = new JArray();
        foreach (var play in inputs["plays"])
        {
            int id = (int)play["id"];
            int index = Find(keys, id);
            Check(index >= 0, "Missing room source effect key: " + id, errors);
            if (index < 0)
                continue;

            var entry = new JObject { ["id"] = id };
            foreach (string field in new[] { "cast", "hit", "bullet" })
            {
                string binding = field == "cast" ? "sourceCastEffects"
                    : field == "hit" ? "sourceHitEffects" : "sourceProjectileEffects";
                var array = data.FindProperty(binding);
                Check(array.arraySize == keys.arraySize,
                    "Room source effect parallel array mismatch: " + binding, errors);
                var actual = index < array.arraySize ? array.GetArrayElementAtIndex(index).objectReferenceValue : null;
                string file = Path.GetFileName((string)play[field]);
                string expected = string.IsNullOrEmpty(file) ? null
                    : (file == "ef_yx_1_attack" || file == "ef_yx_1_attack_hit"
                    ? scene + "Effects/" : widgets + "RecoveredSkills/") + file + ".prefab";
                Check(string.IsNullOrEmpty(expected) ? !actual
                    : actual && AssetDatabase.GetAssetPath(actual) == expected,
                    "Room source effect mismatch: " + id + "/" + field, errors);
                entry[field] = new JObject { ["actual"] = Identity(actual), ["expectedPath"] = expected };
            }

            effects.Add(entry);
        }

        var models = new JArray();
        foreach (var model in inputs["models"].Where(row => (int)row["id"] >= 30000))
        {
            int id = (int)model["id"];
            int index = Find(data.FindProperty("monsterIds"), id);
            var array = data.FindProperty("monsterModels");
            var actual = index >= 0 && index < array.arraySize
                ? array.GetArrayElementAtIndex(index).objectReferenceValue : null;
            string expected = scene + (string)model["model"] + "/Skeleton.asset";
            Check(actual && AssetDatabase.GetAssetPath(actual) == expected, "Room enemy model mismatch: " + id, errors);
            models.Add(new JObject { ["id"] = id, ["actual"] = Identity(actual), ["expectedPath"] = expected });
        }

        return new JObject { ["asset"] = Identity(root), ["effects"] = effects, ["models"] = models };
    }

    /// <summary>Follows UIFight's real passage and checks all 15 native slots on each supported stage page.</summary>
    /// <param name="errors">Explicit HUD and original hero identity mismatches.</param>
    /// <returns>Actual stage groups, array entries and the six retained Town model GUIDs.</returns>
    private static JToken Hud(JArray errors)
    {
        var inputs = JObject.Parse(File.ReadAllText(evidence + "battle-input-v9/bindings.json"));
        var root = Load<GameObject>(widgets + "UIFight.prefab");
        var data = new SerializedObject(root.GetComponent<UIFight>());
        var passage = data.FindProperty("passage").objectReferenceValue as BattlePassageView;
        if (!passage)
            throw new InvalidOperationException("UIFight.passage is missing.");

        Check(passage.transform.IsChildOf(root.transform), "UIFight.passage points outside the HUD", errors);
        var view = new MiniwowBattleAuthoring(passage, false);
        var stages = new JObject();
        foreach (string field in new[] { "gather", "outcome" })
        {
            var page = view.FindProperty(field).objectReferenceValue as GameObject;
            Check(page && page.transform.IsChildOf(passage.transform), "Missing real stage page: " + field, errors);
            stages[field] = Identity(page);
        }

        var arrays = new JObject();
        foreach (string field in new[] { "partyHeads", "partyFrames", "partyIconGroups", "partyShields", "partyLevels",
            "partyControls", "settlementHeads", "settlementMemberLevels", "settlementFrames", "settlementShields" })
        {
            var array = view.FindProperty(field);
            Check(array.arraySize == 15, "Expected 15 passage slots: " + field, errors);
            var entries = new JArray();
            var objects = new HashSet<Object>();
            string stage = field.StartsWith("settlement", StringComparison.Ordinal) ? "outcome" : "gather";
            var page = view.FindProperty(stage).objectReferenceValue as GameObject;
            for (int index = 0; index < array.arraySize; index++)
            {
                var value = array.GetArrayElementAtIndex(index).objectReferenceValue;
                var component = value as Component;
                Check(component && component.transform.IsChildOf(passage.transform),
                    "Missing/foreign passage slot: " + field + "/" + index, errors);
                Check(component && page && component.transform.IsChildOf(page.transform),
                    "Passage slot belongs to wrong stage: " + field + "/" + index, errors);
                Check(value && objects.Add(value), "Duplicate passage slot: " + field + "/" + index, errors);
                entries.Add(Identity(value));
            }

            arrays[field] = entries;
        }

        var heroes = new JArray();
        foreach (var hero in inputs["heroes"])
        {
            int id = (int)hero["id"];
            int index = Find(data.FindProperty("heroIds"), id);
            var array = data.FindProperty("heroes");
            var actual = index >= 0 && index < array.arraySize
                ? array.GetArrayElementAtIndex(index).objectReferenceValue : null;
            Check(actual && AssetDatabase.GetAssetPath(actual) == (string)hero["skeletonPath"]
                && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(actual)) == (string)hero["skeletonGuid"],
                "Retained Town model mismatch: " + id, errors);
            heroes.Add(new JObject { ["id"] = id, ["actual"] = Identity(actual),
                ["expectedGuid"] = hero["skeletonGuid"].DeepClone() });
        }

        return new JObject { ["asset"] = Identity(root), ["passage"] = Identity(passage), ["stages"] = stages,
            ["arrays"] = arrays, ["heroes"] = heroes,
            ["rawTemplate"] = Identity(Load<GameObject>(widgets + "UIBattlePassage.prefab")) };
    }

    /// <summary>Loads a typed installed asset without creating or refreshing any resource.</summary>
    /// <typeparam name="T">Expected native type.</typeparam>
    /// <param name="path">Exact installed path.</param>
    /// <returns>The existing typed asset.</returns>
    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new InvalidOperationException("Missing " + typeof(T).Name + ": " + path);

        return asset;
    }

    /// <summary>Returns stable asset identity and native object names without exposing mutable references.</summary>
    /// <param name="value">Actual inspected asset or component.</param>
    /// <returns>Path, GUID, type, name and local hierarchy path, or null.</returns>
    private static JToken Identity(Object value)
    {
        if (!value)
            return JValue.CreateNull();

        string path = AssetDatabase.GetAssetPath(value);
        var component = value as Component;
        var node = component ? component.transform : (value as GameObject)?.transform;
        string hierarchy = node ? node.name : null;
        for (var parent = node ? node.parent : null; parent; parent = parent.parent)
            hierarchy = parent.name + "/" + hierarchy;

        return new JObject { ["name"] = value.name, ["type"] = value.GetType().Name,
            ["path"] = path, ["guid"] = AssetDatabase.AssetPathToGUID(path), ["hierarchy"] = hierarchy };
    }

    /// <summary>Finds a serialized identity using the same explicit key arrays as the installer.</summary>
    /// <param name="keys">Actual serialized key array.</param>
    /// <param name="id">Reviewed source identity.</param>
    /// <returns>The exact index, or minus one.</returns>
    private static int Find(SerializedProperty keys, int id)
    {
        for (int index = 0; index < keys.arraySize; index++)
            if (keys.GetArrayElementAtIndex(index).intValue == id)
                return index;

        return -1;
    }

    /// <summary>Records a mismatch without hiding later evidence.</summary>
    /// <param name="condition">Expected invariant.</param>
    /// <param name="message">Actionable failure detail.</param>
    /// <param name="errors">Structured failure collection.</param>
    private static void Check(bool condition, string message, JArray errors)
    {
        if (!condition)
            errors.Add(message);
    }

    /// <summary>Compares source single-precision values with a small serialization tolerance.</summary>
    /// <param name="first">Actual value.</param>
    /// <param name="second">Original value.</param>
    /// <returns>Whether the values agree.</returns>
    private static bool Near(float first, float second)
    {
        return first == second || Mathf.Abs(first - second) <= 0.00001f * Mathf.Max(1f, Mathf.Abs(second));
    }

    /// <summary>Hashes existing bytes without changing any asset or evidence file.</summary>
    /// <param name="path">Existing source or asset file.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>Serializes native vector components without Unity helper properties.</summary>
    /// <param name="value">Actual vector or color storage.</param>
    /// <returns>Four numeric components.</returns>
    private static JArray Numbers(Vector4 value)
    {
        return new JArray(value.x, value.y, value.z, value.w);
    }

    /// <summary>Reads an original color or vector property in its serialized channel order.</summary>
    /// <param name="value">Original material color data.</param>
    /// <returns>Four numeric components.</returns>
    private static JArray Numbers(JToken value)
    {
        return new JArray(value["r"], value["g"], value["b"], value["a"]);
    }

    /// <summary>Compares numeric vector sequences.</summary>
    /// <param name="first">Actual components.</param>
    /// <param name="second">Original components.</param>
    /// <returns>Whether every component agrees.</returns>
    private static bool EqualNumbers(JArray first, JArray second)
    {
        return first.Count == second.Count
            && first.Zip(second, (left, right) => Near((float)left, (float)right)).All(value => value);
    }

    /// <summary>Compares native serialized data without collecting representation mappings.</summary>
    /// <param name="actual">Actual Unity component subtree.</param>
    /// <param name="expected">Frozen original subtree.</param>
    /// <returns>Whether all original semantic fields agree.</returns>
    private static bool JsonNumbersEqual(JToken actual, JToken expected)
    {
        return JsonNumbersEqual(actual, expected, null, "");
    }

    /// <summary>Compares native data with only proven zero/default and exact Inspector label mappings.</summary>
    /// <param name="actual">Actual Unity component subtree.</param>
    /// <param name="expected">Frozen original subtree.</param>
    /// <param name="normalizations">Optional record of every permitted mapping.</param>
    /// <param name="path">Exact source field path being compared.</param>
    /// <returns>Whether all semantic values and all other fields agree.</returns>
    private static bool JsonNumbersEqual(JToken actual, JToken expected, JArray normalizations, string path)
    {
        if (actual == null || expected == null)
            return actual == expected;

        if (expected is JObject expectedObject)
        {
            if (!(actual is JObject actualObject))
                return false;

            if (expectedObject.Count == 2 && actualObject.Count == 1
                && ZeroInteger(expectedObject["m_FileID"]) && ZeroInteger(expectedObject["m_PathID"])
                && ZeroInteger(actualObject["instanceID"]))
            {
                normalizations?.Add(new JObject { ["path"] = path, ["kind"] = "zeroPPtrToZeroInstance",
                    ["reason"] = "The original null asset pointer and native null instance have the same identity.",
                    ["expected"] = expectedObject.DeepClone(), ["actual"] = actualObject.DeepClone() });
                return true;
            }

            foreach (var extra in actualObject.Properties().Where(property => expectedObject[property.Name] == null))
            {
                if (EditorLabel(extra, path))
                {
                    normalizations?.Add(new JObject { ["path"] = path + "/" + extra.Name,
                        ["kind"] = "absentSourceInspectorLabelToEditorDefault", ["actual"] = extra.Value.DeepClone(),
                        ["reason"] = "This exact default labels an Inspector control; it is not particle custom data."
                    });
                    continue;
                }

                bool curveKey = expectedObject["time"] != null && expectedObject["value"] != null
                    && expectedObject["inSlope"] != null && expectedObject["outSlope"] != null;
                if (!curveKey || extra.Name != "tangentMode" || !ZeroInteger(extra.Value))
                    return false;

                normalizations?.Add(new JObject { ["path"] = path + "/tangentMode",
                    ["kind"] = "absentSourceTangentModeToEditorZero", ["actual"] = extra.Value.DeepClone(),
                    ["reason"] = "The Editor adds a zero tangent mode to an otherwise identical original curve key." });
            }

            return expectedObject.Properties().All(property => JsonNumbersEqual(actualObject[property.Name],
                property.Value, normalizations, path + "/" + property.Name));
        }
        if (expected is JArray expectedArray)
        {
            if (!(actual is JArray actualArray) || actualArray.Count != expectedArray.Count)
                return false;

            for (int index = 0; index < expectedArray.Count; index++)
                if (!JsonNumbersEqual(actualArray[index], expectedArray[index], normalizations, path + "/" + index))
                    return false;

            return true;
        }
        if (expected.Type == JTokenType.Float || expected.Type == JTokenType.Integer)
            return (actual.Type == JTokenType.Float || actual.Type == JTokenType.Integer)
                && Near((float)actual, (float)expected);

        return JToken.DeepEquals(actual, expected);
    }

    /// <summary>Requires an exact integer zero for pointer and Editor-default representation mappings.</summary>
    /// <param name="value">Actual or original serialized pointer/default field.</param>
    /// <returns>Whether the field is present and represents integer zero.</returns>
    private static bool ZeroInteger(JToken value)
    {
        return value != null && value.Type == JTokenType.Integer && (long)value == 0;
    }

    /// <summary>Recognizes only the exact additional default Inspector labels on CustomDataModule itself.</summary>
    /// <param name="property">An actual field absent from the original object.</param>
    /// <param name="path">Exact module path.</param>
    /// <returns>Whether this is an approved display label with its exact expected value.</returns>
    private static bool EditorLabel(JProperty property, string path)
    {
        if (!path.EndsWith("/CustomDataModule", StringComparison.Ordinal) || property.Value.Type != JTokenType.String)
            return false;

        if (property.Name == "colorLabel0" || property.Name == "colorLabel1")
            return (string)property.Value == "Color";

        string[] labels = { "X", "Y", "Z", "W" };
        for (int stream = 0; stream < 2; stream++)
            for (int component = 0; component < labels.Length; component++)
                if (property.Name == "vectorLabel" + stream + "_" + component)
                    return (string)property.Value == labels[component];

        return false;
    }
}
