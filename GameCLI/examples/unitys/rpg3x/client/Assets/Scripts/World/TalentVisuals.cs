using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oathx.Battle.Render
{
    /// <summary>One short visual accent per confirmed action.</summary>
    public enum TalentShape
    {
        Mark, Shield, Impact, Break, Sweep, Shout, Riposte, Rescue, Rage, Roar, Thunder, Stars, Cleave, Slam,
        Slash, Kick, Cross, Haste, Sprint, Flurry, Fade, Frenzy,
        Heal, Renew, Dome, Link, Cleanse, Prayer, Focus, Penance, Dawn
    }

    /// <summary>Catalog values are presentation only. Size is in world units.</summary>
    public sealed class TalentVisualDefinition
    {
        /// <summary>Optional legacy particle cue. The mesh remains the fallback for crowded fights.</summary>
        public string effect { get; set; }

        /// <summary>Particle playback budget in seconds, including the trail.</summary>
        public float seconds { get; set; }

        public TalentShape shape { get; set; }
        public string color { get; set; }
        public float duration { get; set; }
        public float size { get; set; }
        internal Color tint;
    }

    /// <summary>Build all active strokes in one transparent mesh without particle instances or lights.</summary>
    internal sealed class TalentVisuals : IDisposable
    {
        private struct Cue
        {
            public int actor;
            public TalentVisualDefinition style;
            public Vector3 forward;
            public float elapsed;
        }

        private const int capacity = 32;
        private readonly List<Cue> active = new List<Cue>(capacity);
        private readonly List<Vector3> vertices = new List<Vector3>(2048);
        private readonly List<Color32> colors = new List<Color32>(2048);
        private readonly List<int> indices = new List<int>(3072);
        private Dictionary<int, TalentVisualDefinition> styles;
        private readonly List<Vector2> uv = new List<Vector2>(2048);
        private Material material;
        private Texture2D falloff;
        private Mesh mesh;
        private Vector3 right;
        private Vector3 up;
        private Color tint;
        private Color core;

        /// <summary>Parse colors once when the world installs the presentation catalog.</summary>
        public void Configure(Dictionary<int, TalentVisualDefinition> definitions)
        {
            styles = definitions;
            foreach (var style in styles.Values)
            {
                if (!ColorUtility.TryParseHtmlString(style.color, out style.tint) || style.duration <= 0f || style.size <= 0f)
                    throw new ArgumentException("Invalid talent visual " + style.shape);
            }
        }

        /// <summary>Use the impact direction at contact. Attach sweeps to the attacker.</summary>
        public void Play(RenderCommand command, DisplayWorld world)
        {
            if (!styles.TryGetValue(command.talentId, out var style)
                || !world.TryGetView(command.actorId, out var target)
                || !world.TryGetView(command.sourceActorId, out var source))
                return;

            var delta = Vector3.ProjectOnPlane(target.position - source.position, Vector3.up);
            int actor = style.shape == TalentShape.Sweep ? command.sourceActorId : command.actorId;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].actor == actor && active[i].style == style && active[i].elapsed < 0.1f)
                    return;
            }

            if (active.Count == capacity)
                active.RemoveAt(0);

            active.Add(new Cue
            {
                actor = actor,
                style = style,
                forward = delta.sqrMagnitude > 0.001f ? delta.normalized : source.forward
            });
        }

        /// <summary>Do not carry a cue into a pooled actor's next life.</summary>
        public void Remove(int actor)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].actor == actor)
                    active.RemoveAt(i);
            }
        }

        /// <summary>Sample interpolated transforms before the combat HUD draws.</summary>
        public void Update(float delta, DisplayWorld world)
        {
            if (active.Count == 0)
                return;

            vertices.Clear();
            colors.Clear();
            uv.Clear();
            indices.Clear();
            var camera = Camera.main;
            right = camera ? camera.transform.right : Vector3.right;
            up = camera ? camera.transform.up : Vector3.up;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var cue = active[i];
                float t = cue.elapsed / cue.style.duration;
                if (t >= 1f || !world.TryGetView(cue.actor, out var view))
                {
                    active.RemoveAt(i);

                    continue;
                }

                // A spawn reveal may hide a living target for the first few frames.
                if (view.gameObject.activeInHierarchy)
                    Draw(cue, view.position, t);

                cue.elapsed += delta;
                active[i] = cue;
            }

            if (vertices.Count == 0)
                return;

            if (!mesh)
            {
                mesh = new Mesh { name = "Talent strokes" };
                mesh.MarkDynamic();
                // One shared alpha ramp softens thin strokes without a bloom pass.
                falloff = new Texture2D(32, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < falloff.width; x++)
                {
                    float d = Mathf.Abs(2f * x / (falloff.width - 1) - 1f);
                    float alpha = Mathf.Clamp01(1.35f - d * 3.1f) + 0.38f * (1f - d) * (1f - d);
                    falloff.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }

                falloff.Apply(false, true);
                material = new Material(Shader.Find("Sprites/Default")) { mainTexture = falloff };
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            Graphics.DrawMesh(mesh, Matrix4x4.identity, material, 0, camera, 0, null,
                ShadowCastingMode.Off, false);
        }

        /// <summary>Draw a thin taper with a brighter leading edge.</summary>
        private void Stroke(Vector3 a, Vector3 b, Vector3 start, Vector3 end, Color from, Color to)
        {
            int index = vertices.Count;
            start *= 2.65f;
            end *= 2.65f;
            uv.Add(Vector2.zero);
            uv.Add(Vector2.right);
            uv.Add(Vector2.right);
            uv.Add(Vector2.zero);
            vertices.Add(a - start);
            vertices.Add(a + start);
            vertices.Add(b + end);
            vertices.Add(b - end);
            colors.Add(from);
            colors.Add(from);
            colors.Add(to);
            colors.Add(to);
            indices.Add(index);
            indices.Add(index + 1);
            indices.Add(index + 2);
            indices.Add(index);
            indices.Add(index + 2);
            indices.Add(index + 3);
        }

        private void Line(Vector3 a, Vector3 b, float width)
        {
            var side = Vector3.Cross(b - a, Vector3.Cross(right, up)).normalized * width;
            Stroke(a, b, side, side, tint, core);
        }

        private void Arc(Vector3 center, Vector3 x, Vector3 y, float radius, float width,
            float start = 0f, float span = 6.2831853f, bool blade = false)
        {
            const int steps = 24;
            var prev = x * Mathf.Cos(start) + y * Mathf.Sin(start);
            float w = blade ? 0f : width;
            for (int j = 1; j <= steps; j++)
            {
                float f = (float)j / steps;
                float angle = start + span * f;
                var dir = x * Mathf.Cos(angle) + y * Mathf.Sin(angle);
                float next = blade ? width * Mathf.Sin(f * Mathf.PI) : width;
                Stroke(center + prev * radius, center + dir * radius, prev * w, dir * next, tint, blade ? core : tint);
                prev = dir;
                w = next;
            }
        }

        private void Burst(Vector3 center, float radius, float t, int count)
        {
            for (int j = 0; j < count; j++)
            {
                float angle = j * (2f * Mathf.PI / count) + 0.26f;
                var dir = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                var axis = dir * radius * (j % 2 == 0 ? 1f : 0.76f);
                var side = (up * Mathf.Cos(angle) - right * Mathf.Sin(angle)) * 0.068f * (1f - t);
                Stroke(center + axis * t, center + axis * (0.53f + t * 0.6f), side, Vector3.zero, core, tint);
            }
        }

        private void Cross(Vector3 center, float size)
        {
            Line(center - up * size, center + up * size, size * 0.22f);
            Line(center - right * size, center + right * size, size * 0.22f);
        }

        private void Shield(Vector3 center, float size)
        {
            var a = right * size;
            var b = up * size;
            for (int j = -1; j <= 1; j += 2)
            {
                var edge = center + a * j;
                Line(center + b, edge + b * 0.66f, 0.05f);
                Line(edge + b * 0.66f, edge - b * 0.32f, 0.05f);
                Line(edge - b * 0.32f, center - b, 0.05f);
            }

            Line(center + b * 0.65f, center - b * 0.6f, 0.035f);
        }

        /// <summary>Keep reaction marks near the torso and area cues close to the ground.</summary>
        private void Draw(Cue cue, Vector3 point, float t)
        {
            float ease = t * (2f - t);
            float r = cue.style.size;
            float width = 0.065f * (1f - 0.75f * t);
            var floor = point + Vector3.up * 0.12f;
            var center = point + Vector3.up * 1.05f;
            var top = point + Vector3.up * (1.98f + 0.4f * ease);
            var front = cue.forward;
            var side = Vector3.Cross(Vector3.up, front);
            tint = cue.style.tint;
            tint.a = 0.96f * (1f - t * t);
            core = Color.Lerp(tint, Color.white, 0.7f);
            core.a = tint.a;

            switch (cue.style.shape)
            {
                case TalentShape.Mark:
                    Line(top + up * r, top, 0.075f);
                    Cross(top - up * 0.16f, 0.08f);
                    break;
                case TalentShape.Shield:
                    Shield(center + right * 0.5f + up * 0.35f, r * (0.7f + 0.35f * ease));
                    break;
                case TalentShape.Slam:
                    Shield(center, r * (1f - ease * 0.5f));
                    Burst(center, 1.35f, ease, 10);
                    break;
                case TalentShape.Impact:
                    Burst(center, r, ease, 8);
                    break;
                case TalentShape.Break:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var edge = center + right * i * (0.18f + ease * r);
                        Line(edge + up * r, edge, width);
                        Line(edge, edge - up * r - right * i * 0.25f, width);
                    }
                    break;
                case TalentShape.Sweep:
                case TalentShape.Flurry:
                    float spin = cue.style.shape == TalentShape.Flurry ? t * 4f : ease - 0.5f;
                    Arc(center, front, side, r, 0.145f, spin - 1.6f, 3.2f, true);
                    if (cue.style.shape == TalentShape.Flurry)
                        Arc(center - up * 0.25f, front, side, r * 0.88f, 0.1f, spin + 1.6f, 2.85f, true);
                    break;
                case TalentShape.Shout:
                case TalentShape.Roar:
                    Arc(floor, front, side, 0.4f + r * ease, width);
                    if (cue.style.shape == TalentShape.Shout)
                        Arc(floor + Vector3.up * 0.18f, front, side, r * ease * 0.68f, width);
                    else
                        Burst(top, 0.65f, t, 5);
                    break;
                case TalentShape.Thunder:
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = i * 0.8976f;
                        var ray = front * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                        var end = floor + ray * r * (0.45f + 0.55f * ease);
                        var bend = (end + floor) * 0.5f + Vector3.Cross(ray, Vector3.up) * 0.23f;
                        Line(floor, bend, width);
                        Line(bend, end, width * 0.7f);
                    }
                    break;
                case TalentShape.Stars:
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = i * 2.0944f + 5f * t;
                        Burst(top + (side * Mathf.Sin(angle) + front * Mathf.Cos(angle)) * r, 0.23f, 0f, 4);
                    }
                    break;
                case TalentShape.Cleave:
                case TalentShape.Riposte:
                case TalentShape.Slash:
                case TalentShape.Cross:
                    float tilt = cue.style.shape == TalentShape.Cleave ? 0.15f : 0.85f;
                    if (cue.style.shape == TalentShape.Riposte)
                        tilt = -tilt;

                    var blade = (right + up * tilt).normalized * r;
                    var bladeWidth = (up - right * tilt).normalized * width * 1.8f;
                    Stroke(center - blade, center, Vector3.zero, bladeWidth, tint, core);
                    Stroke(center, center + blade, bladeWidth, Vector3.zero, core, tint);
                    if (cue.style.shape == TalentShape.Cross)
                    {
                        var other = (right - up) * r;
                        var normal = (right + up) * width;
                        Stroke(center - other, center, Vector3.zero, normal, tint, core);
                        Stroke(center, center + other, normal, Vector3.zero, core, tint);
                        Burst(center, r, t, 6);
                    }

                    if (cue.style.shape == TalentShape.Riposte)
                        Burst(center, r, ease, 5);
                    break;
                case TalentShape.Kick:
                    Burst(center, r, t, 6);
                    Line(center - right * r, center + right * r, width);
                    break;
                case TalentShape.Haste:
                case TalentShape.Fade:
                    float orbit = cue.style.shape == TalentShape.Fade ? 1f - ease : 0.65f + t * 0.35f;
                    Arc(center - up * 0.22f, front, side, r * orbit, 0.09f, t * 6f, 4.3f, true);
                    break;
                case TalentShape.Sprint:
                    for (int j = -1; j <= 1; j++)
                    {
                        var toe = floor + side * j * 0.25f + Vector3.up * 0.25f;
                        Stroke(toe - front * (r + ease), toe, Vector3.zero, Vector3.up * width, tint, core);
                    }
                    break;
                case TalentShape.Frenzy:
                case TalentShape.Rage:
                    int count = cue.style.shape == TalentShape.Rage ? 3 : 5;
                    for (int j = 0; j < count; j++)
                    {
                        var basePoint = floor + right * (j - count / 2) * 0.36f + Vector3.up * ease;
                        var lift = Vector3.up * (r + 0.32f * (j % 2));
                        Stroke(basePoint, basePoint + lift, right * width, Vector3.zero, tint, core);
                    }
                    break;
                case TalentShape.Heal:
                case TalentShape.Rescue:
                    if (cue.style.shape == TalentShape.Rescue)
                    {
                        Arc(floor, front, side, r * ease, width);
                        Burst(center, r, t, 8);
                    }
                    Cross(center + right * 0.69f + up * (0.24f + ease * 0.56f), Mathf.Min(0.4f, r));
                    break;
                case TalentShape.Renew:
                    for (int j = 0; j < 3; j++)
                    {
                        float phase = (t + j / 3f) % 1f;
                        Cross(floor + Vector3.up * (0.5f + 1.55f * phase) + right * ((j - 1) * r), 0.15f);
                    }
                    break;
                case TalentShape.Dome:
                    Arc(center, right, up, r, width);
                    Arc(center, right, Vector3.up, r, 0.035f, t * 2f, 3.14f, true);
                    Arc(center, right, Vector3.Cross(right, Vector3.up), r, 0.045f, t * 4f, 4.7f, true);
                    break;
                case TalentShape.Link:
                    Arc(floor, front, side, r, 0.07f, t * 5f, 4.2f, true);
                    Arc(floor + front * 0.52f, front, side, r, 0.07f, -t * 5f, 4.2f, true);
                    break;
                case TalentShape.Cleanse:
                    Burst(center, r, ease, 6);
                    Arc(center, right, up, r * ease, width);
                    break;
                case TalentShape.Focus:
                    Arc(top, right, up, r * (1f - t), width);
                    Burst(top, r, 0.15f, 4);
                    break;
                case TalentShape.Penance:
                    float pulse = 3f * t % 1f;
                    Cross(center + right * 0.69f + up * pulse, r * (1f - pulse));
                    break;
                case TalentShape.Prayer:
                case TalentShape.Dawn:
                    Arc(floor, front, side, r * ease, width);
                    if (cue.style.shape == TalentShape.Dawn)
                    {
                        Arc(top, right, up, 0.36f, width * 0.65f);
                        Burst(top, 1.05f, 0.38f + 0.52f * t, 8);
                    }
                    else
                        Cross(top, 0.32f);
                    break;
            }
        }

        public void Dispose()
        {
            active.Clear();
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(falloff);
        }
    }
}
