using System.Linq;
using UnityEngine;

/// <summary>Display field damage, irrigated soil and a single carried water bucket.</summary>
public sealed partial class HomeDisplayWorld
{
    internal Transform farm { get; private set; }

    private Transform bucket;
    private Transform bucketOwner;
    private Transform spine;
    private Transform[] droplets;
    private bool carryingWater;
    private BandagePose waterPose;
    private bool drawingWater;
    private bool fightingFire;
    private FireWaterJet fireJet;
    private Vector3 waterTarget;
    private float waterPhase;

    internal void ShowCrop(int index, bool intact, long soil, long minute, int duration)
    {
        var plot = farm.GetChild(index);
        var sprouts = plot.GetChild(0);
        bool growing = intact && soil > minute;
        plot.GetComponent<MeshRenderer>().enabled = intact;
        plot.Find("Damaged").gameObject.SetActive(!intact);
        plot.Find("Damp").gameObject.SetActive(intact && soil >= FarmRules.Wet);
        sprouts.gameObject.SetActive(growing);
        plot.GetChild(1).gameObject.SetActive(intact && soil > FarmRules.Wet && !growing);
        if (growing)
        {
            float height = Mathf.Lerp(1f, 0.35f, (float)(soil - minute) / duration);
            sprouts.localScale = new Vector3(1f, height, 1f);
            sprouts.localPosition = Vector3.up * (0.25f * (1f - height));
        }
    }

    /// <summary>Resolve a visible building using the scene bounds, independent of its interaction point.</summary>
    /// <param name="id">Configured site.</param>
    /// <returns>Current facility center.</returns>
    internal Vector3 FacilityCenter(int id)
    {
        return facilityBounds[id].center;
    }

    /// <summary>Center the draw control above the well using the same offset as building actions.</summary>
    internal Vector3 WellTop(int id)
    {
        var bounds = facilityBounds[id];

        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    internal void CarryWater(bool full)
    {
        if (!bucket)
        {
            bucket = farm.Find("WaterBucket");
            bucket.localScale = Vector3.one * 0.86f;
            droplets = new Transform[12];
            for (int i = 0; i < droplets.Length; i++)
                droplets[i] = farm.Find("Drop" + i);
        }

        carryingWater = full;
    }

    internal void BeginWater(bool draw, Vector3 target, bool fire = false)
    {
        fightingFire = fire;
        drawingWater = draw;
        waterTarget = target;
        waterPhase = 0;
    }

    internal void SampleWater(float elapsed, float duration)
    {
        waterPhase = elapsed / duration;
        waterPose?.Sample(elapsed, duration);
    }

    internal void EndWater()
    {
        fireJet?.Hide();
        waterPose?.Restore();
        waterPose = null;
        waterPhase = 0;
        if (droplets != null)
        {
            foreach (var drop in droplets)
                drop.gameObject.SetActive(false);
        }
    }

    /// <summary>Sample the current spine after avatar interpolation, including weapon changes.</summary>
    private void UpdateBucket()
    {
        if (!bucket)
            return;

        bool working = waterPhase > 0f;
        if ((!carryingWater && !working) || !TryGetView(actorId, out var chief) || !chief.gameObject.activeInHierarchy)
        {
            fireJet?.Hide();
            bucket.gameObject.SetActive(false);
            return;
        }

        if (chief != bucketOwner || !spine)
        {
            bucketOwner = chief;
            spine = chief.GetComponentsInChildren<Transform>(true).First(t => t.name == "spine_02");
        }

        var back = spine.position + Vector3.up * 0.24f - chief.forward * 0.47f;
        bucket.gameObject.SetActive(true);
        bucket.GetChild(0).gameObject.SetActive(!working || (drawingWater ? waterPhase > 0.52f : waterPhase < 0.8f));
        if (!working)
        {
            bucket.SetPositionAndRotation(back, chief.rotation);
            return;
        }

        var forward = Vector3.ProjectOnPlane(waterTarget - chief.position, Vector3.up).normalized;
        if (forward == Vector3.zero)
            forward = chief.forward;

        FaceSpeaker(actorId, forward);
        if (waterPose == null)
            waterPose = new BandagePose(chief, waterTarget, false);

        float reach = Mathf.SmoothStep(0, 1, waterPhase * 4);
        float tip = Mathf.SmoothStep(0, 1, Mathf.Min(waterPhase - 0.25f, 0.94f - waterPhase) * 6);
        var side = Vector3.Cross(Vector3.up, forward);
        var grip = chief.position + forward * 0.75f + side * 0.22f
            + Vector3.up * (drawingWater ? 1.18f - tip * 0.54f : 1.04f);
        var position = Vector3.Lerp(back, grip, reach) + Vector3.up * (1.12f * Mathf.Sin(reach * Mathf.PI));
        var pour = drawingWater || fightingFire ? forward : forward + side * tip;
        float tilt = drawingWater ? 26f : fightingFire ? 42f : 78f;
        var rotation = Quaternion.LookRotation(pour) * Quaternion.Euler(tip * tilt, 0, 0);
        bucket.SetPositionAndRotation(position, rotation);

        if (drawingWater)
        {
            DrawFromWell(position, rotation, forward);

            return;
        }

        if (fightingFire)
        {
            fireJet ??= new FireWaterJet(root.transform);
            fireJet.Sample(position + rotation * Vector3.up * 0.34f, waterTarget, side, waterPhase);
            return;
        }

        var mouth = position + rotation * new Vector3(0, 0.38f, 0.19f);
        var splash = waterTarget + side * 1.44f;
        for (int i = 0; i < droplets.Length; i++)
        {
            var drop = droplets[i];
            float t = Mathf.Repeat((waterPhase - 0.34f) * 3.5f + i / 12f, 1f);
            bool pouring = waterPhase > 0.33f && waterPhase < 0.88f;
            if (drop.gameObject.activeSelf != pouring)
                drop.gameObject.SetActive(pouring);
            if (!pouring)
                continue;

            var end = splash + new Vector3(0.38f * Mathf.Sin(i * 5), 0.28f, 0.38f * Mathf.Cos(i * 3));
            drop.localScale = Vector3.one * (1.22f + t * 0.32f);
            var point = Vector3.Lerp(mouth, end, t);
            point.y = Mathf.Lerp(mouth.y, end.y, t * t) + 0.25f * Mathf.Sin(t * Mathf.PI);

            drop.position = point;
        }
    }

    /// <summary>Dip the bucket into the well and lift a short splash with the filled bucket.</summary>
    private void DrawFromWell(Vector3 grip, Quaternion rotation, Vector3 forward)
    {
        float dip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 0.48f, waterPhase));
        float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.89f, waterPhase));
        var rim = waterTarget - forward * 0.22f;
        var bucketPoint = Vector3.Lerp(grip, rim - Vector3.up * 0.18f, dip * (1f - lift));
        bucket.SetPositionAndRotation(bucketPoint, Quaternion.Slerp(rotation, Quaternion.LookRotation(forward), lift));

        for (int i = 0; i < droplets.Length; i++)
        {
            var drop = droplets[i];
            float t = (waterPhase - 0.42f - i % 3 * 0.055f) / 0.32f;
            bool visible = t > 0f && t < 1f;
            if (drop.gameObject.activeSelf != visible)
                drop.gameObject.SetActive(visible);

            if (!visible)
                continue;

            float angle = i * (2f * Mathf.PI / droplets.Length);
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            drop.position = rim + radial * (0.14f + t * 0.56f) + Vector3.up * (2.6f * t * (1f - t));
            drop.localScale = Vector3.one * (1.65f * (1f - t * t));
        }
    }
}
