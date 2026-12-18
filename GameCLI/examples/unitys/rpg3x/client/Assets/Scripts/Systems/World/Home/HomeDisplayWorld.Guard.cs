using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Batch guard trails, impact rings and challenge marks into one transient mesh.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>World-space points sampled after actor interpolation.</summary>
    private sealed class GuardFlash
    {
        /// <summary>Tracked actor identity.</summary>
        public int actor;

        /// <summary>Originating skill.</summary>
        public int skill;

        /// <summary>Elapsed fade time.</summary>
        public float age;

        /// <summary>Whether the rush is still moving.</summary>
        public bool trailing;

        /// <summary>Recent positions along the route.</summary>
        public readonly List<Vector3> path = new List<Vector3>(16);
    }

    /// <summary>Live contact and movement effects.</summary>
    private readonly List<GuardFlash> guardFlashes = new List<GuardFlash>();

    /// <summary>Shared world vertices.</summary>
    private readonly List<Vector3> guardVertices = new List<Vector3>(512);

    /// <summary>Per-vertex tints.</summary>
    private readonly List<Color32> guardColors = new List<Color32>(512);

    /// <summary>Shared triangle indices.</summary>
    private readonly List<int> guardIndices = new List<int>(768);

    /// <summary>One dynamic mesh per Home.</summary>
    private Mesh guardMesh;

    /// <summary>Unlit vertex color material.</summary>
    private Material guardMaterial;

    /// <summary>Start a short motion trail, stop emission or add a contact pulse.</summary>
    /// <param name="source">Warrior identity.</param>
    /// <param name="target">Contact identity or zero during travel.</param>
    /// <param name="skill">Skill identity or zero to end travel.</param>
    public void ShowGuardAction(int source, int target, int skill)
    {
        if (target == 0)
        {
            foreach (var flash in guardFlashes)
            {
                if (flash.actor == source && flash.trailing)
                    flash.trailing = false;
            }
        }

        if (skill != 0)
        {
            var flash = new GuardFlash { actor = target == 0 ? source : target, skill = skill, trailing = target == 0 };
            if (target == 0 && TryGetView(source, out var view))
                flash.path.Add(view.position);

            guardFlashes.Add(flash);
        }
    }

    /// <summary>Build tapered speed streaks and expanding rings without additional lights.</summary>
    /// <param name="step">Elapsed presentation time.</param>
    private void UpdateGuardFlashes(float step)
    {
        if (guardFlashes.Count == 0)
            return;

        if (guardMesh == null)
        {
            guardMesh = new Mesh { name = "Warrior impacts" };
            guardMesh.MarkDynamic();
            guardMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        guardVertices.Clear();
        guardColors.Clear();
        guardIndices.Clear();
        for (int i = guardFlashes.Count - 1; i >= 0; i--)
        {
            var flash = guardFlashes[i];
            if (!TryGetView(flash.actor, out var view) || !view.gameObject.activeInHierarchy)
            {
                guardFlashes.RemoveAt(i);

                continue;
            }

            var center = view.position;
            bool taunt = flash.skill == HomeVirtualWorld.tauntId;
            var tint = flash.skill == HomeVirtualWorld.interveneId
                ? new Color(0.22f, 0.85f, 1f) : new Color(1f, 0.61f, 0.09f);

            if (flash.trailing || flash.path.Count > 0)
            {
                if (flash.trailing)
                {
                    var path = flash.path;
                    if (path.Count > 0 && (path[path.Count - 1] - center).sqrMagnitude > 25f)
                        path.Clear();

                    if (path.Count == 0 || (path[path.Count - 1] - center).sqrMagnitude > 0.025f)
                        path.Add(center);

                    if (path.Count > 14)
                        path.RemoveAt(0);
                }
                else
                    flash.age += step;

                DrawRush(flash.path, tint, 1f - flash.age / 0.18f);
                if (flash.age >= 0.18f)
                    guardFlashes.RemoveAt(i);

                continue;
            }

            flash.age += step;
            float t = Mathf.Clamp01(flash.age / (taunt ? 0.85f : 0.36f));
            if (taunt)
            {
                tint = new Color(1f, 0.16f, 0.04f, 1f - t * t);
                var tip = center + Vector3.up * (2.2f + t * 0.45f);
                var across = new Vector3(0.36f, 0, -0.36f);
                GuardStrip(tip, tip + Vector3.up * 0.48f + across, Vector3.up * 0.19f, tint);
                GuardStrip(tip, tip + Vector3.up * 0.48f - across, Vector3.up * 0.19f, tint);
            }

            tint.a = 1f - t;
            var origin = center + Vector3.up * 0.12f;
            float radius = 0.3f + 1.85f * t * (2f - t);
            var last = Vector3.right;
            for (int j = 1; j <= 32; j++)
            {
                float angle = j * Mathf.PI / 16f;
                var next = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                GuardStrip(origin + last * radius, origin + next * radius, (next + last) * (0.15f - t * 0.12f), tint);
                if (!taunt && j % 4 == 0)
                    GuardStrip(origin + next * radius, origin + next * (radius + 0.55f) + Vector3.up * 0.5f,
                        Vector3.up * 0.16f, tint);

                last = next;
            }

            if (t >= 1f)
                guardFlashes.RemoveAt(i);
        }

        if (guardVertices.Count > 0)
        {
            guardMesh.Clear();
            guardMesh.SetVertices(guardVertices);
            guardMesh.SetColors(guardColors);
            guardMesh.SetTriangles(guardIndices, 0);
            Graphics.DrawMesh(guardMesh, Matrix4x4.identity, guardMaterial, 0, null, 0, null,
                ShadowCastingMode.Off, false);
        }
    }

    /// <summary>Trace the interpolated path around obstacles.</summary>
    /// <param name="path">Recent movement samples.</param>
    /// <param name="tint">Rush color.</param>
    /// <param name="fade">Remaining opacity.</param>
    private void DrawRush(List<Vector3> path, Color tint, float fade)
    {
        for (int i = 1; i < path.Count; i++)
        {
            var start = path[i - 1];
            var end = path[i];
            float t = (float)i / (path.Count - 1);
            var heading = (end - start).normalized;
            var side = Vector3.Cross(Vector3.up, heading) * (0.6f - t * 0.3f);
            tint.a = Mathf.Clamp01(fade * t);
            var offset = Vector3.up * (0.36f + t * 0.22f);
            GuardStrip(start + offset, end + offset, Vector3.up * (0.54f * t), tint);
            var light = Color.Lerp(tint, Color.white, 0.8f);
            light.a = tint.a;
            var core = offset + Vector3.up * (0.18f * t);
            GuardStrip(start + core, end + core, Vector3.up * (0.17f * t), light);
            GuardStrip(start + side + offset, end + side + offset, Vector3.up * (0.11f * t), light);
            GuardStrip(start - side + offset, end - side + offset, Vector3.up * (0.11f * t), light);

            var spark = start + side * (i % 2 == 0 ? 1.5f : -1.5f) + Vector3.up * (0.14f + i % 3 * 0.28f);
            GuardStrip(spark, spark - heading * 0.48f + Vector3.up * 0.16f, Vector3.up * 0.085f, tint);
        }
    }

    /// <summary>Append one unlit ribbon segment.</summary>
    /// <param name="a">Start.</param>
    /// <param name="b">End.</param>
    /// <param name="width">Width vector.</param>
    /// <param name="color">Vertex tint.</param>
    private void GuardStrip(Vector3 a, Vector3 b, Vector3 width, Color32 color)
    {
        int first = guardVertices.Count;
        guardVertices.Add(a);
        guardVertices.Add(b);
        guardVertices.Add(b + width);
        guardVertices.Add(a + width);
        for (int i = 0; i < 4; i++)
            guardColors.Add(color);

        guardIndices.Add(first);
        guardIndices.Add(first + 1);
        guardIndices.Add(first + 2);
        guardIndices.Add(first);
        guardIndices.Add(first + 2);
        guardIndices.Add(first + 3);
    }
}
