using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Widget;
using UnityEngine;

/// <summary>Choose open cell centers without reserving navigation obstacles.</summary>
public abstract partial class PartyVirtualWorld
{
    /// <summary>World distance represented by one navigation cell.</summary>
    internal float lootCellSize => map.cellSize.Float;

    /// <summary>Release the occupied cell when its individual flight ends.</summary>
    internal (int, int) LootCell(F64Vector3D point)
    {
        return navigation.TryWorldToCell(point, out var cell) ? (cell.x, cell.z) : (-1, -1);
    }

    /// <summary>Prefer a radial landing and turn away from blocked cells before using a nearby gap.</summary>
    internal F64Vector3D LootPoint(F64Vector3D origin, HashSet<(int, int)> occupied, int offset, float angle, float distance)
    {
        if (!navigation.TryWorldToCell(origin, out var cell))
            return origin;

        double radiusInCells = distance / map.cellSize.Float;
        for (int i = 0; i < 12; i++)
        {
            double turn = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * System.Math.PI / 6;
            int x = cell.x + (int)System.Math.Round(System.Math.Cos(angle + turn) * radiusInCells);
            int z = cell.z + (int)System.Math.Round(System.Math.Sin(angle + turn) * radiusInCells);
            if (map.Contains(x, z) && !navigation.IsBlocked(x, z) && occupied.Add((x, z)))
                return navigation.GetCellCenter(x, z);
        }

        for (int radius = 1; radius <= 12; radius++)
        {
            int side = radius * 2;
            for (int i = 0; i < side * 4; i++)
            {
                int index = (i + offset) % (side * 4);
                int edge = index / side;
                int step = index % side;
                var (dx, dz) = edge switch
                {
                    0 => (step - radius, -radius),
                    1 => (radius, step - radius),
                    2 => (radius - step, radius),
                    _ => (-radius, radius - step)
                };

                int x = cell.x + dx;
                int z = cell.z + dz;
                if (map.Contains(x, z) && !navigation.IsBlocked(x, z) && occupied.Add((x, z)))
                    return navigation.GetCellCenter(x, z);
            }
        }

        return origin;
    }
}

/// <summary>One reusable world-space icon per rolled stack.</summary>
public sealed partial class HomeDisplayWorld
{
    private const float scatterTime = 0.64f;
    private const float goldenAngle = 2.399963f;
    private ParticleSystem lootBurst;
    private const float groundTime = 3f;

    /// <summary>Restore the ordinary movement caption after the item reaches the chief.</summary>
    private string marchCaption;

    private sealed class LootIcon
    {
        public SpriteRenderer image;
        public GameObject spark;
        public Vector3 origin;
        public Vector3 landing;
        public long pickupId;
        public (int, int) cell;
        public float flight;
        public MeshRenderer shell;
        public float age;
        public float peak;
        public float tilt;
    }

    private readonly List<LootIcon> fallingLoot = new List<LootIcon>();
    private readonly Stack<LootIcon> spareLoot = new Stack<LootIcon>();
    private readonly HashSet<(int, int)> occupiedLoot = new HashSet<(int, int)>();
    private const int goldId = 70001;
    private const string goldPileIcon = "Assets/Data/Widgets/Character/Icons/loot_gold_pile.png";

    /// <summary>Monster drops use a separate range from quest pickups.</summary>
    private const int pickupCells = 6;
    private float lootRadiusSquared;
    private long lastScatter;

    private readonly List<long> arrivals = new List<long>();
    private Mesh lootShell;

    /// <summary>Notify the save loop even if no other world event occurred.</summary>
    internal int pickupRevision { get; private set; }

    /// <summary>Retry individual receipts until the server removes their ground stacks.</summary>
    internal List<long> CapturePickups()
    {
        return arrivals.Count == 0 ? null : new List<long>(arrivals);
    }

    /// <summary>Called at a completed battle boundary, including the first frame after reconnect.</summary>
    internal void ScatterLoot(PartyVirtualWorld world, List<HomeLoot> stacks)
    {
        if (stacks == null)
            return;

        arrivals.RemoveAll(id => !stacks.Exists(stack => stack.pickupId == id));
        if (stacks.Count == 0)
            return;

        float radius = pickupCells * world.lootCellSize;
        lootRadiusSquared = radius * radius;
        long previous = lastScatter;
        foreach (var stack in stacks)
        {
            if (stack.kill <= previous)
                continue;

            bool first = stack.kill != lastScatter;
            lastScatter = stack.kill;
            var origin = new F64Vector3D(f64.FromRaw(stack.xRaw), f64.Zero, f64.FromRaw(stack.zRaw));
            if (first)
                BurstLoot(new Vector3(origin.X.Float, 0.75f, origin.Z.Float));

            int index = fallingLoot.Count;
            float angle = (stack.kill % 37) * 0.73f + index * goldenAngle;
            float distance = 1.65f + (index + stack.kill) % 4 * 0.28f;
            var point = world.LootPoint(origin, occupiedLoot, index, angle, distance);
            var icon = spareLoot.Count > 0 ? spareLoot.Pop() : CreateLootIcon();
            icon.origin = new Vector3(origin.X.Float, point.Y.Float + 0.85f, origin.Z.Float);
            icon.landing = new Vector3(point.X.Float, point.Y.Float + 0.52f, point.Z.Float);
            icon.age = 0f;
            icon.peak = 1.05f + (index + stack.kill) % 3 * 0.25f;
            icon.tilt = Mathf.Cos(angle) * 32f;
            icon.image.transform.localScale = Vector3.zero;
            icon.pickupId = stack.pickupId;
            icon.flight = 0f;
            icon.cell = world.LootCell(point);
            icon.image.transform.position = icon.origin;
            icon.image.transform.rotation = npcCamera.transform.rotation;
            icon.image.gameObject.SetActive(true);
            icon.image.sprite = null;
            fallingLoot.Add(icon);
            ShowLootShell(icon);
            SetLootImage(icon, stack.itemId);
        }
    }

    private void SetLootImage(LootIcon icon, int id)
    {
        if (id == goldId)
        {
            LoadLootSprite(icon, goldPileIcon);

            return;
        }

        var product = TownProducts.current.BagProduct(id);
        var delivery = pickupHud.Delivery(product?.id ?? id);
        if (delivery != null)
            icon.image.sprite = delivery.icon;
        else
            LoadLootSprite(icon, UICharacter.ItemIcon(Config.Excel.itemConfig[id]));
    }

    /// <summary>Ignore completed loads after the icon has been recycled.</summary>
    private static void LoadLootSprite(LootIcon icon, string path)
    {
        long pickupId = icon.pickupId;
        UIResourceManager.GetSingleton().LoadAsync<Sprite>(path, asset =>
        {
            if (icon.image && icon.pickupId == pickupId)
                icon.image.sprite = (Sprite)asset;
        });
    }

    /// <summary>Shared sparkle for ground drops and harvestable plants.</summary>
    internal Transform pickupSpark => pickupHud.Delivery(hearthRules.resource).prefab.transform.Find("PickupSpark");

    /// <summary>Reuse the timber prefab's sparkle without copying the timber mesh or collider.</summary>
    private LootIcon CreateLootIcon(Transform parent = null)
    {
        var image = new GameObject("MonsterLoot").AddComponent<SpriteRenderer>();
        image.transform.SetParent(parent ? parent : root.transform, false);
        var spark = Object.Instantiate(pickupSpark.gameObject, image.transform.parent, false);
        spark.GetComponent<ParticleSystemRenderer>().sortingOrder = 2;
        spark.SetActive(false);

        return new LootIcon { image = image, spark = spark };
    }

    /// <summary>Use a shared white glow on every ground item without tinting the sprite.</summary>
    private void ShowLootShell(LootIcon icon)
    {
        if (!lootShell)
            lootShell = CreateLootShell();

        if (!icon.shell)
        {
            var orb = new GameObject("LootOrb");
            orb.transform.SetParent(icon.image.transform.parent, false);
            orb.AddComponent<MeshFilter>().sharedMesh = lootShell;
            icon.shell = orb.AddComponent<MeshRenderer>();
            icon.shell.sharedMaterial = icon.image.sharedMaterial;
            icon.shell.sortingOrder = 1;
            icon.shell.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            icon.shell.receiveShadows = false;
        }

        icon.shell.transform.localScale = Vector3.zero;
        icon.shell.gameObject.SetActive(true);
    }

    /// <summary>One camera-facing hemisphere for all drops, with a clear center over the icon.</summary>
    private static Mesh CreateLootShell()
    {
        const int sides = 32;
        float[] radii = { 0f, 0.55f, 0.72f, 0.84f, 0.92f, 0.96f, 1f, 1.08f };
        float[] opacity = { 0.025f, 0.045f, 0.08f, 0.14f, 0.32f, 0.92f, 0.45f, 0f };
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        for (int row = 0; row < radii.Length; row++)
        {
            float radius = radii[row];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                float x = Mathf.Cos(angle) * radius;
                float y = Mathf.Sin(angle) * radius;
                float z = -Mathf.Sqrt(Mathf.Max(0f, 1f - radius * radius));
                vertices.Add(new Vector3(x, y, z));

                float shine = Mathf.Clamp01(1f - Mathf.Abs(radius - 0.72f) * 8f)
                    * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle - 2.2f)), 20f);
                colors.Add(new Color(1f, 1f, 1f, opacity[row] + shine * 0.8f));
                if (row == 0)
                    continue;

                int a = row * sides + i;
                int b = row * sides + (i + 1) % sides;
                triangles.AddRange(new[] { a, a - sides, b, b, a - sides, b - sides });
            }
        }

        var mesh = new Mesh { name = "LootShell" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);

        return mesh;
    }

    /// <summary>Share one capped particle emitter across simultaneous kills.</summary>
    private void BurstLoot(Vector3 center)
    {
        if (!lootBurst)
        {
            var emitter = new GameObject("LootBurst");
            emitter.transform.SetParent(root.transform, false);
            lootBurst = emitter.AddComponent<ParticleSystem>();
            lootBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = lootBurst.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 144;
            main.gravityModifier = 0.8f;
            var emission = lootBurst.emission;
            emission.enabled = false;
            var shape = lootBurst.shape;
            shape.enabled = false;
            var sheet = lootBurst.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 2;
            sheet.numTilesY = 3;
            sheet.frameOverTime = 0f;
            var size = lootBurst.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = pickupSpark.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            lootBurst.Play();
        }

        var sparkData = new ParticleSystem.EmitParams
        {
            position = center,
            velocity = Vector3.zero,
            startColor = new Color(1f, 0.88f, 0.48f),
            startSize = 2.1f,
            startLifetime = 0.16f
        };
        lootBurst.Emit(sparkData, 1);
        for (int i = 0; i < 18; i++)
        {
            float angle = goldenAngle * i;
            float speed = 5f + i % 5;
            sparkData.velocity = new Vector3(Mathf.Cos(angle) * speed, 0.8f + i % 5, Mathf.Sin(angle) * speed);
            sparkData.startSize = 0.48f + i % 3 * 0.17f;
            sparkData.startLifetime = 0.24f + i % 4 * 0.05f;
            lootBurst.Emit(sparkData, 1);
        }
    }

    /// <summary>Measure from the landing cell, ignoring the icon's display height.</summary>
    private static float DistanceToLoot(LootIcon icon, Vector2 position)
    {
        return (new Vector2(icon.landing.x, icon.landing.z) - position).sqrMagnitude;
    }

    /// <summary>Wait on the ground until a living chief enters the loot pickup radius.</summary>
    private void UpdateLoot(float deltaTime, Vector3 chief)
    {
        if (fallingLoot.Count == 0)
            return;

        for (int i = fallingLoot.Count - 1; i >= 0; i--)
        {
            var icon = fallingLoot[i];
            icon.age += deltaTime;
            float t = Mathf.Clamp01(icon.age / scatterTime);

            if (icon.flight > 0f)
                icon.flight += deltaTime / flightTime;
            else if (icon.age > scatterTime + groundTime && repairOrigin.HasValue
                && DistanceToLoot(icon, repairOrigin.Value) <= lootRadiusSquared)
                icon.flight = Mathf.Min(deltaTime, icon.age - scatterTime - groundTime) / flightTime;

            float flight = icon.flight;
            if (flight >= 1f)
            {
                arrivals.Add(icon.pickupId);
                pickupRevision++;
                occupiedLoot.Remove(icon.cell);
                icon.pickupId = 0;
                icon.image.gameObject.SetActive(false);
                icon.shell.gameObject.SetActive(false);

                icon.spark.SetActive(false);
                spareLoot.Push(icon);
                fallingLoot.RemoveAt(i);

                continue;
            }

            DrawLoot(icon, chief, t, flight);
        }
    }

    private void DrawLoot(LootIcon icon, Vector3 chief, float t, float flight)
    {
        var point = icon.landing;
        float pop = 1f;
        float roll = 0f;
        if (t < 1f)
        {
            float launch = Mathf.Min(t / 0.74f, 1f);
            float bounce = Mathf.Max((t - 0.74f) / 0.26f, 0f);
            float spread = launch * (1.8f - 0.9f * launch) + 0.1f * bounce;
            point = Vector3.Lerp(icon.origin, icon.landing, spread);
            point.y += 4f * icon.peak * launch * (1f - launch) + 0.84f * bounce * (1f - bounce);
            roll = icon.tilt * Mathf.Sin(launch * Mathf.PI * 2f) * (1f - launch);
            pop = Mathf.Min(1f, launch * 6f) * (1f + launch * (1f - launch));
        }

        if (flight > 0f)
        {
            float progress = flight * flight;
            point = Vector3.Lerp(icon.landing, chief + Vector3.up * 1.15f, progress)
                + Vector3.up * (4f * progress * (1f - progress));
        }

        var view = icon.image.transform;
        var rotation = npcCamera.transform.rotation;
        if (t < 1f)
            rotation *= Quaternion.Euler(0f, 0f, roll);

        view.SetPositionAndRotation(point, rotation);
        if (icon.image.sprite)
        {
            var size = icon.image.sprite.bounds.size;
            float scale = 0.62f * pop / Mathf.Max(size.x, size.y);
            view.localScale = Vector3.one * (scale * Mathf.Clamp01((1f - flight) * 5f));
        }

        var shell = icon.shell.transform;
        shell.SetPositionAndRotation(point, rotation);
        shell.localScale = Vector3.one * (0.49f * pop * Mathf.Clamp01((1f - flight) * 5f));

        bool sparkle = t >= 1f && flight == 0f;
        if (icon.spark.activeSelf != sparkle)
        {
            icon.spark.transform.position = icon.landing + Vector3.up * 0.14f - npcCamera.transform.forward * 0.12f;
            icon.spark.SetActive(sparkle);
        }
    }

    private readonly List<LootIcon> fieldLoot = new List<LootIcon>();
    private readonly HashSet<(int, int)> fieldCells = new HashSet<(int, int)>();
    internal bool collectingFieldLoot => fieldLoot.Count != 0;

    /// <summary>Scatter the rolls belonging to this guard at its last live position.</summary>
    internal void ScatterFieldLoot(LevelVirtualWorld world, Transform parent, F64Vector3D origin, int ordinal, List<HomeLoot> stacks)
    {
        foreach (var stack in stacks)
        {
            if (stack.kill != ordinal)
                continue;

            int index = fieldLoot.Count;
            var point = world.LootPoint(origin, fieldCells, index, index * goldenAngle, 1.2f);
            var icon = CreateLootIcon(parent);
            icon.origin = new Vector3(origin.X.Float, 0.85f, origin.Z.Float);
            icon.landing = new Vector3(point.X.Float, point.Y.Float + 0.52f, point.Z.Float);
            icon.cell = world.LootCell(point);
            icon.peak = 1.12f;
            icon.tilt = index % 2 == 0 ? 30f : -30f;
            ShowLootShell(icon);
            SetLootImage(icon, stack.itemId);
            fieldLoot.Add(icon);
        }
    }

    /// <summary>Collect nearby drops in combat and sweep remaining spoils before settlement.</summary>
    internal void UpdateFieldLoot(LevelWorld level, float deltaTime)
    {
        if (fieldLoot.Count == 0 || level.defeated)
            return;

        float radius = pickupCells * level.cellSize;
        var chief = level.chiefPosition;
        var position = new Vector2(chief.X.Float, chief.Z.Float);
        for (int i = fieldLoot.Count - 1; i >= 0; i--)
        {
            var icon = fieldLoot[i];
            icon.age += deltaTime;
            if (icon.flight > 0f || icon.age >= scatterTime && (level.remaining == 0
                || icon.age >= scatterTime + groundTime && DistanceToLoot(icon, position) <= radius * radius))
                icon.flight += deltaTime / flightTime;

            if (icon.flight >= 1f)
            {
                fieldCells.Remove(icon.cell);
                DestroyFieldIcon(icon);
                fieldLoot.RemoveAt(i);

                continue;
            }

            DrawLoot(icon, level.chiefView.position, Mathf.Clamp01(icon.age / scatterTime), icon.flight);
        }
    }

    private static void DestroyFieldIcon(LootIcon icon)
    {
        Object.Destroy(icon.shell.gameObject);
        Object.Destroy(icon.image.gameObject);
        Object.Destroy(icon.spark);
    }

    internal void ClearFieldLoot()
    {
        foreach (var icon in fieldLoot)
            DestroyFieldIcon(icon);

        fieldLoot.Clear();
        fieldCells.Clear();
    }

    private LootIcon cargo;
    private Mesh ingots;

    /// <summary>Only the chief can collect the objective. Keep the field live until the pickup reaches him.</summary>
    /// <param name="level">Live encounter and pickup position.</param>
    /// <param name="rule">Configured cargo name and sprite.</param>
    /// <param name="deltaTime">Render step in seconds.</param>
    /// <returns>True only after the flight has finished.</returns>
    internal bool CollectCargo(LevelWorld level, TaskParameters rule, float deltaTime)
    {
        if (cargo == null)
        {
            cargo = CreateLootIcon(((LevelDisplayWorld)level.displayWorld).fieldRoot);
            cargo.origin = level.cargoOrigin + Vector3.up * 0.85f;
            cargo.landing = level.cargoLanding + Vector3.up * 0.52f;
            cargo.peak = 1.25f;
            cargo.tilt = 32f;
            ShowLootShell(cargo);
            if (string.IsNullOrEmpty(rule.cargoIcon))
                ShowIngots(cargo);
            else
                LoadLootSprite(cargo, rule.cargoIcon);

            encounterStatus.text = CommonText.Get(Config.Excel.LEVEL_CARGO_GOAL, rule.monsterCargo);
            marchCaption = ActionLabel(marchButton).text;
            ActionLabel(marchButton).text = CommonText.Get(Config.Excel.LEVEL_CARGO_COLLECT);
            marchButton.gameObject.SetActive(true);
        }

        cargo.age += deltaTime;
        var chief = level.chiefPosition;
        var position = new Vector2(chief.X.Float, chief.Z.Float);
        float radius = pickupCells * level.cellSize;
        if (cargo.flight > 0f || cargo.age >= scatterTime + groundTime
            && DistanceToLoot(cargo, position) <= radius * radius)
            cargo.flight += deltaTime / flightTime;

        if (cargo.flight < 1f)
        {
            DrawLoot(cargo, level.chiefView.position, Mathf.Clamp01(cargo.age / scatterTime), cargo.flight);

            return false;
        }

        ClearCargo();
        ShowFieldResult(CommonText.Get(Config.Excel.LEVEL_CARGO_PICKED, rule.monsterCargo));

        return true;
    }

    /// <summary>Three silver ingots share one mesh and the existing drop material.</summary>
    private void ShowIngots(LootIcon icon)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var indices = new List<int>();
        void Face(Color32 color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            colors.AddRange(new[] { color, color, color, color });
            indices.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        foreach (var center in new[] { new Vector3(-0.31f, -0.3f), new Vector3(0.31f, -0.3f), new Vector3(0f, 0.04f) })
        {
            var a = center + new Vector3(-0.43f, 0);
            var b = center + new Vector3(-0.36f, 0.25f);
            var c = center + new Vector3(0.02f, 0.25f);
            var d = center + new Vector3(0.09f, 0);
            var edge = new Vector3(0.38f, 0.25f);
            Face(new Color32(101, 139, 182, 255), a, b, c, d);
            Face(new Color32(224, 249, 255, 255), b, b + edge, c + edge, c);
            Face(new Color32(54, 78, 116, 255), d, c, c + edge, d + edge);
        }

        ingots = new Mesh { name = "MissionIngots" };
        ingots.SetVertices(vertices);
        ingots.SetColors(colors);
        ingots.SetTriangles(indices, 0);
        var model = new GameObject("Ingots");
        model.transform.SetParent(icon.shell.transform, false);
        model.AddComponent<MeshFilter>().sharedMesh = ingots;
        model.AddComponent<MeshRenderer>().sharedMaterial = icon.image.sharedMaterial;
    }

    internal void ClearCargo()
    {
        if (cargo == null)
            return;

        if (marchButton)
        {
            marchButton.gameObject.SetActive(false);
            ActionLabel(marchButton).text = marchCaption;
        }

        DestroyFieldIcon(cargo);
        Object.Destroy(ingots);
        cargo = null;
    }

    /// <summary>The scene root owns both the icons and the particle instances.</summary>
    private void ReleaseLoot()
    {
        lootBurst = null;
        spareLoot.Clear();
        fallingLoot.Clear();
        occupiedLoot.Clear();
        arrivals.Clear();
        pickupRevision = 0;
        if (lootShell)
            Object.Destroy(lootShell);

        lootShell = null;
        lastScatter = 0;
    }
}
