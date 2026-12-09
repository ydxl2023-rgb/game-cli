"""Prepare only the missing native asset-import worker entry; keep frozen runtime and tables unchanged."""
import difflib
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
base = (HERE / "authoring-assets-base.cs").read_text(encoding="utf-8-sig")
method = r'''    /// <summary>Imports only the three reviewed source manifests while preserving existing asset identities.</summary>
    /// <param name="dryRun">Whether only source bytes and compatible existing targets are checked.</param>
    /// <returns>The exact import plan, reused GUIDs and completed native imports.</returns>
    public static object InstallAssets(bool dryRun)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var images = JArray.Parse(File.ReadAllText("../tools/next-capability-batch/b/reward-asset-imports.json"));
        var models = JObject.Parse(File.ReadAllText(
            "../tools/next-capability-batch/b/hero138-resource-request.json"));
        var effects = JObject.Parse(File.ReadAllText("../tools/next-capability-batch/b/hero138-effect-proof.json"));
        var imports = new JArray();
        foreach (var row in images)
            imports.Add(new JObject {
                ["source"] = "../" + (string)row["output"],
                ["destination"] = row["destination"],
                ["sha256"] = row["sha256"],
                ["sprite"] = true
            });

        foreach (var row in models["imports"].Concat(effects["imports"]))
            imports.Add(new JObject {
                ["source"] = "../" + (string)row["source"],
                ["destination"] = row["destination"],
                ["sha256"] = row["sha256"],
                ["sprite"] = false
            });

        string assetRoot = Path.GetFullPath("Assets") + Path.DirectorySeparatorChar;
        foreach (var row in imports)
        {
            string path = (string)row["destination"];
            if (!Path.GetFullPath(path).StartsWith(assetRoot, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Hero reward import target is outside Assets: " + path);

            VerifyHash((string)row["source"], (string)row["sha256"]);
            bool exists = File.Exists(path);
            if (exists)
                VerifyHash(path, (string)row["sha256"]);

            row["reuseExisting"] = exists;
            row["guid"] = exists ? AssetDatabase.AssetPathToGUID(path) : string.Empty;
        }

        if (dryRun)
            return new { dryRun, imports };

        foreach (var row in imports)
        {
            string path = (string)row["destination"];
            EnsureAssetFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            if (!(bool)row["reuseExisting"])
                File.Copy((string)row["source"], path, false);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            if ((bool)row["sprite"])
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                if (!AssetDatabase.LoadAssetAtPath<Sprite>(path))
                    throw new InvalidOperationException("Original reward sprite failed native import: " + path);
            }

            string guid = AssetDatabase.AssetPathToGUID(path);
            if (!string.IsNullOrEmpty((string)row["guid"]) && guid != (string)row["guid"])
                throw new InvalidOperationException("Native import changed an existing asset GUID: " + path);

            row["guid"] = guid;
        }

        AssetDatabase.SaveAssets();

        return new { dryRun, imports };
    }

'''
helper = r'''    /// <summary>Creates missing product asset folders through the native AssetDatabase.</summary>
    /// <param name="path">Reviewed project-relative folder beneath Assets.</param>
    private static void EnsureAssetFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

'''
anchor = '    /// <summary>Resolves only the exact original effect named by its source play row.</summary>'
assert base.count(anchor) == 1
after = base.replace(anchor, method + helper + anchor)
anchor = '            else if (operation == "effects-install")\n                result = InstallEffects(false);'
assert after.count(anchor) == 1
after = after.replace(anchor, anchor + '''
            else if (operation == "assets-dry-run")
                result = InstallAssets(true);
            else if (operation == "assets-install")
                result = InstallAssets(false);''')
path = "examples/unitys/miniwow/client/Assets/Editor/MiniwowHeroRewardSetup.cs"
patch = "".join(difflib.unified_diff(base.splitlines(True), after.splitlines(True),
                                     fromfile="a/" + path, tofile="b/" + path))
(HERE / "authoring-assets.patch").write_text(patch, encoding="utf-8")
(HERE / "MiniwowHeroRewardSetup.assets-candidate.cs").write_text(after, encoding="utf-8")
(HERE / "authoring-assets-manifest.json").write_text(json.dumps({"path": path,
    "baseSha256": hashlib.sha256((HERE / "authoring-assets-base.cs").read_bytes()).hexdigest(),
    "candidateSha256": hashlib.sha256(after.encode()).hexdigest(),
    "patchSha256": hashlib.sha256(patch.encode()).hexdigest()}, indent=2), encoding="utf-8")
print("Prepared authoring-assets.patch; original frozen runtime and Setup source remain unchanged.")
