using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

namespace Oathx.Battle.Render
{
    /// <summary>World-owned plates and pooled damage labels below the village controls.</summary>
    internal sealed class CombatHud
    {
        /// <summary>One binding per live character, independent of a pooled model.</summary>
        private sealed class Plate
        {
            public CombatReadout sample;
            public RectTransform panel;
            public Transform model;
            public float height;

            /// <summary>Only smooth the vertical separation between adjacent plates.</summary>
            public float lift;
            public Image hp;
            public Image shield;
            public Image power;
            public Image exp;

            /// <summary>Measure the body once per appearance, excluding weapon effects.</summary>
            public Vector3 Anchor(Transform view)
            {
                if (model != view)
                {
                    model = view;
                    height = 0f;
                    foreach (var body in view.GetComponentsInChildren<SkinnedMeshRenderer>())
                        height = Mathf.Max(height, body.bounds.max.y - view.position.y);

                    height = Mathf.Clamp(height, 1.6f, 6f);
                }

                return view.position + Vector3.up * (height + .32f);
            }

            /// <summary>Bind the original Hp, Shield, Mp and Exp nodes.</summary>
            public void Bind(UIHome hud, RectTransform root)
            {
                var prefab = sample.power != BattlePower.None ? hud.heroPlate
                    : sample.boss ? hud.bossPlate : hud.monsterPlate;
                panel = Object.Instantiate(prefab, root, false);
                panel.SetAsFirstSibling();
                hp = panel.Find("Hp").GetComponent<Image>();
                shield = panel.Find("Shield").GetComponent<Image>();
                if (sample.power != BattlePower.None)
                {
                    power = panel.Find("Mp").GetComponent<Image>();
                    exp = panel.Find("Exp").GetComponent<Image>();
                }

                Refresh();
            }

            /// <summary>Shield appears behind the filled health, extending towards the right.</summary>
            public void Refresh()
            {
                float capacity = Mathf.Max(1000, sample.life + sample.shield);
                hp.fillAmount = sample.life / capacity;
                shield.fillAmount = sample.shield == 0 ? 0f : (sample.life + sample.shield) / capacity;
                if (power)
                {
                    power.color = sample.power switch
                    {
                        BattlePower.Rage => new Color32(245, 53, 35, 255),
                        BattlePower.Energy => new Color32(255, 219, 33, 255),
                        _ => new Color32(42, 139, 255, 255)
                    };
                    power.fillAmount = sample.resource * .001f;
                    exp.fillAmount = sample.experience * .001f;
                }
            }
        }

        /// <summary>Short-lived label anchored at impact, even after the victim disappears.</summary>
        private sealed class Popup
        {
            public Text label;
            public float age;
            public float lift;
            public float width;
            public float side;
            public Vector3 position;
            public bool critical;
            public bool damage;

            /// <summary>Hold the impact near the target before the number drifts away.</summary>
            public float duration => critical ? 1.04f : damage ? .74f : .8f;

            /// <summary>Use the same trajectory for layout and rendering.</summary>
            public Vector2 offset
            {
                get
                {
                    float hold = critical ? .24f : damage ? .12f : 0f;
                    float drift = Mathf.InverseLerp(hold, duration, age);
                    float burst = damage ? 14f * Mathf.SmoothStep(0f, 1f, age / .08f) : 0f;

                    return new Vector2(side, 56f + lift + burst + 88f * drift * (.5f + .5f * drift));
                }
            }

            /// <summary>Snap up, settle and leave a readable number at normal scale.</summary>
            public float scale
            {
                get
                {
                    if (!damage)
                        return 1f;

                    float peak = critical ? 1.55f : 1.22f;
                    float rise = critical ? .075f : .05f;
                    float settle = critical ? .24f : .15f;
                    if (age < rise)
                        return Mathf.SmoothStep(.85f, peak, age / rise);

                    return Mathf.SmoothStep(peak, 1f, Mathf.InverseLerp(rise, settle, age));
                }
            }
        }

        private readonly Dictionary<int, Plate> plates = new Dictionary<int, Plate>();
        private readonly List<Popup> labels = new List<Popup>();
        private RectTransform root;
        private UIHome hud;
        private Camera uiCamera;
        private int sequence;

        /// <summary>Latest interpolated frame awaiting the final camera pose.</summary>
        private DisplayWorld owner;
        private float elapsed;
        private bool pending;

        /// <summary>Occupied screen positions in the current view.</summary>
        private readonly List<Vector2> visible = new List<Vector2>();

        /// <summary>Leave a small gap between adjacent three-row plates.</summary>
        private Vector2 Place(Vector2 point)
        {
            float limit = point.y + 128f;
            for (int i = 0; i < visible.Count; i++)
            {
                var other = visible[i];
                if (Mathf.Abs(point.x - other.x) >= 101f || Mathf.Abs(point.y - other.y) >= 26f)
                    continue;

                point.y = other.y + 27f;
                if (point.y >= limit)
                    break;

                i = -1;
            }

            visible.Add(point);

            return point;
        }

        /// <summary>Scene camera assigned by the active display world.</summary>
        internal Camera camera;

        /// <summary>Hide the previous world while borrowing its camera.</summary>
        internal void SetVisible(bool visible)
        {
            if (root)
                root.gameObject.SetActive(visible);
        }

        /// <summary>Keep the last sample until the HUD has finished loading.</summary>
        internal void Apply(int id, CombatReadout sample)
        {
            if (!plates.TryGetValue(id, out var plate))
            {
                plate = new Plate();
                plates.Add(id, plate);
            }

            plate.sample = sample;
            if (plate.panel)
                plate.Refresh();
        }

        /// <summary>Release the binding when a character leaves this world.</summary>
        internal void Remove(int id)
        {
            if (plates.Remove(id, out var plate) && plate.panel)
                Object.Destroy(plate.panel.gameObject);
        }

        /// <summary>Allocate a bounded set of labels and recycle the oldest one during bursts.</summary>
        private Popup Rent()
        {
            foreach (var item in labels)
            {
                if (!item.label.gameObject.activeSelf)
                    return item;
            }

            if (labels.Count >= 48)
            {
                var oldest = labels[0];
                foreach (var item in labels)
                {
                    if (item.age > oldest.age)
                        oldest = item;
                }

                return oldest;
            }

            var label = new GameObject("CombatText", typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            label.transform.SetParent(root, false);
            label.font = hud.GetComponentInChildren<Text>(true).font;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(260f, 80f);
            label.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);
            var popup = new Popup { label = label };
            labels.Add(popup);

            return popup;
        }

        /// <summary>Use the resolved hit, never infer damage from two health samples.</summary>
        internal void Show(int id, Transform view, CombatReadout result)
        {
            if (!root || !view.gameObject.activeInHierarchy)
                return;

            var point = plates.TryGetValue(id, out var plate) ? plate.Anchor(view) : view.position + Vector3.up * 2f;
            if (!Project(point, out var origin))
                return;

            var popup = Rent();
            popup.position = point;
            popup.age = 0f;
            popup.damage = result.amount < 0;
            popup.critical = popup.damage && (result.flags & (BattleDamageFlags.Critical | BattleDamageFlags.CriticalStrike)) != 0;
            popup.side = 0f;
            var label = popup.label;
            label.gameObject.SetActive(true);
            label.transform.SetAsLastSibling();
            label.fontSize = popup.critical ? 42 : 32;
            label.color = result.amount > 0 ? new Color32(106, 255, 94, 255)
                : popup.critical ? new Color32(255, 192, 34, 255)
                : result.starvation || plate != null && plate.sample.power != BattlePower.None
                    ? new Color32(255, 102, 82, 255) : Color.white;
            label.text = result.starvation ? "饥饿 " + result.amount
                : (result.flags & BattleDamageFlags.Dodge) != 0 ? "闪避"
                : (result.flags & BattleDamageFlags.NoHit) != 0 ? "未命中"
                : result.amount > 0 ? "+" + result.amount
                : (result.flags & BattleDamageFlags.Blocked) != 0 ? "格挡 " + -result.amount
                : (-result.amount).ToString();

            // Resolve bursts once at emission so numbers never jump when an older hit fades.
            popup.width = Mathf.Max(42f, label.preferredWidth) + 8f;
            popup.lift = 0f;
            origin += popup.offset;
            int occupied = 0;
            int direction = ++sequence % 2 == 0 ? 1 : -1;
            foreach (var other in labels)
            {
                if (other == popup || !other.label.gameObject.activeSelf || !Project(other.position, out var anchor))
                    continue;

                var delta = anchor + other.offset - origin;
                float clearance = popup.critical || other.critical ? 62f : 45f;
                float width = (popup.width + other.width) * (clearance > 45f ? .7f : .58f);
                for (int slot = 0; slot < 15; slot++)
                {
                    if (Mathf.Abs(delta.y - slot / 3 * 60f) >= clearance)
                        continue;

                    if (Mathf.Abs(delta.x - Side(slot, direction)) < width)
                        occupied |= 1 << slot;
                }
            }

            for (int slot = 0; slot < 15; slot++)
            {
                if ((occupied & (1 << slot)) != 0)
                    continue;

                popup.side = Side(slot, direction);
                popup.lift = slot / 3 * 60f;
                break;
            }
        }

        /// <summary>Start over the victim, then alternate sides on simultaneous strikes.</summary>
        private static float Side(int slot, int direction)
        {
            return slot % 3 == 0 ? 0f : direction * (slot % 3 == 1 ? 84f : -84f);
        }

        /// <summary>Convert to the HUD canvas without pinning off-screen characters to its edges.</summary>
        private bool Project(Vector3 position, out Vector2 local)
        {
            var screen = camera.WorldToScreenPoint(position);
            local = default;

            return screen.z > 0 && camera.pixelRect.Contains(screen)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCamera, out local);
        }

        /// <summary>Queue one projection after LateUpdate, even if Unity rebuilds several canvases.</summary>
        internal void Update(DisplayWorld world, float time)
        {
            if (owner == null)
            {
                owner = world;
                Canvas.preWillRenderCanvases += ProjectFrame;
            }

            elapsed += time;
            pending = true;
        }

        /// <summary>Borrow the template set while anchoring plates to the active world canvas.</summary>
        internal void Attach(UIHome templates, Transform parent)
        {
            hud = templates;
            var canvas = parent.GetComponentInParent<Canvas>();
            uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            root = new GameObject("CombatHud", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.SetAsFirstSibling();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            labels.Clear();
        }

        /// <summary>Project the rendered poses with the camera that will draw this frame.</summary>
        private void ProjectFrame()
        {
            if (!pending)
                return;

            pending = false;
            float time = elapsed;
            elapsed = 0f;

            if (!camera)
                return;

            if (!root)
            {
                if (!UISystem.GetSingleton().TryGetWidget<UIHome>(out hud))
                    return;

                Attach(hud, hud.transform);
            }

            if (!root.gameObject.activeInHierarchy)
                return;

            float blend = 1f - Mathf.Exp(-18f * time);
            visible.Clear();
            foreach (var pair in plates)
            {
                var plate = pair.Value;
                if (!plate.sample.visible || plate.sample.life == 0 || !owner.TryGetView(pair.Key, out var view)
                    || !view.gameObject.activeInHierarchy || !Project(plate.Anchor(view), out var point))
                {
                    plate.lift = 0f;
                    if (plate.panel && plate.panel.gameObject.activeSelf)
                        plate.panel.gameObject.SetActive(false);

                    continue;
                }

                if (!plate.panel)
                    plate.Bind(hud, root);

                if (!plate.panel.gameObject.activeSelf)
                    plate.panel.gameObject.SetActive(true);

                float lift = Place(point).y - point.y;
                plate.lift = Mathf.Lerp(plate.lift, lift, blend);
                point.y += plate.lift;
                plate.panel.anchoredPosition = point;
            }

            foreach (var popup in labels)
            {
                var label = popup.label;
                if (!label.gameObject.activeSelf)
                    continue;

                float t = popup.age / popup.duration;
                if (t >= 1f || !Project(popup.position, out var point))
                {
                    label.gameObject.SetActive(false);
                    continue;
                }

                label.rectTransform.anchoredPosition = point + popup.offset;
                label.rectTransform.localScale = Vector3.one * popup.scale;
                label.canvasRenderer.SetAlpha(Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.68f, 1f, t)));
                popup.age += time;
            }
        }

        /// <summary>Release this world's UI without retaining pooled actors.</summary>
        internal void Dispose()
        {
            Canvas.preWillRenderCanvases -= ProjectFrame;
            owner = null;
            pending = false;
            elapsed = 0f;

            if (root)
                Object.Destroy(root.gameObject);

            plates.Clear();
            labels.Clear();
        }
    }
}
