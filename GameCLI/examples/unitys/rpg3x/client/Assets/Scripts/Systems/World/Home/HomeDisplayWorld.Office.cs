using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Mailbox interaction is independent of inn repairs and attendance.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Office inbox owned by the Home HUD.</summary>
    internal UIMail inbox;

    /// <summary>One reusable envelope from the HUD atlas.</summary>
    private RawImage letter;

    /// <summary>Arc samples and cumulative distances for constant travel speed.</summary>
    private readonly Vector3[] mailPath = new Vector3[6];

    /// <summary>Distance along each sampled segment.</summary>
    private readonly float[] mailDistances = new float[6];

    /// <summary>Elapsed flight time in seconds.</summary>
    private float mailTime;

    /// <summary>Only one collection request may be in flight.</summary>
    internal bool collectingMail;

    /// <summary>Whether the inbox currently owns player input.</summary>
    internal bool officeOpen
    {
        get { return inbox && inbox.gameObject.activeSelf; }
    }

    /// <summary>Proximity checked at the latest completed simulation step.</summary>
    internal bool nearOffice { get; private set; }

    /// <summary>Walkable point in front of the mailbox.</summary>
    internal Vector3 mailboxDestination { get; private set; }

    /// <summary>Pick the office entrance or the mailbox.</summary>
    /// <param name="ray">Pointer ray from the Home camera.</param>
    /// <param name="destination">Walkable arrival position.</param>
    /// <returns>Whether an office object was selected.</returns>
    internal bool TryGetOfficeDestination(Ray ray, out Vector3 destination)
    {
        return sceneBindings.TryGetOfficeDestination(ray, mailboxDestination, out destination);
    }

    /// <summary>Display the office independently of NPC production.</summary>
    internal void OpenOffice()
    {
        inbox.Show(worldTime);
    }

    /// <summary>Dismiss the inbox without changing village services.</summary>
    private void CloseOffice()
    {
        if (inbox)
            inbox.Close();

        inbox = null;
    }

    /// <summary>Keep the authored approach when free, otherwise choose a nearby cell inside pickup range.</summary>
    /// <param name="map">Current baked village grid.</param>
    private void PrepareMailbox(GridMap map)
    {
        var target = sceneBindings.mailboxDestination;
        mailboxDestination = target;
        var point = new F64Vector3D(f64.FromFloat(target.x), f64.Zero, f64.FromFloat(target.z));
        if (map.TryWorldToCell(point, out var x, out var z) && !map.IsWalkable(x, z))
        {
            float best = float.MaxValue;
            int radius = Mathf.CeilToInt(4.5f / map.cellSize.Float);
            for (int row = z - radius; row <= z + radius; row++)
            {
                for (int col = x - radius; col <= x + radius; col++)
                {
                    if (!map.IsWalkable(col, row))
                        continue;

                    var center = map.GetCenter(col, row);
                    var candidate = new Vector3(center.X.Float, target.y, center.Z.Float);
                    float distance = (candidate - target).sqrMagnitude;
                    if (distance >= best
                        || sceneBindings.MailDistanceSquared(new Vector2(candidate.x, candidate.z)) > 6.25f)
                        continue;

                    best = distance;
                    mailboxDestination = candidate;
                }
            }
        }
    }

    /// <summary>Trigger once per approach even if menus open or the chief stops beside the box.</summary>
    /// <param name="chief">Position at the completed simulation step.</param>
    /// <param name="available">Whether village interactions are enabled.</param>
    private void UpdateOfficeVisit(Vector2 chief, bool available)
    {
        nearOffice = available && sceneBindings.NearOffice(chief);
        float distance = sceneBindings.MailDistanceSquared(chief);
        if (distance > 12.25f || (inbox && !inbox.awaitingPickup))
            collectingMail = false;

        if (available && !collectingMail && distance <= 6.25f && inbox && inbox.awaitingPickup)
        {
            collectingMail = true;
            inbox.Collect();
        }
    }

    /// <summary>Animate only a confirmed pickup from the local server.</summary>
    internal void ReceiveLetters()
    {
        if (TryGetView(actorId, out var view))
            LaunchLetter(view.position);
    }

    /// <summary>Sample the Ranch cargo arc once at launch.</summary>
    /// <param name="position">Rendered chief position.</param>
    private void LaunchLetter(Vector3 position)
    {
        if (!letter)
        {
            UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud);
            letter = Object.Instantiate(hud.mailIcon, hud.transform, false);
            letter.name = "MailboxLetter";
            letter.raycastTarget = false;
            letter.transform.SetAsFirstSibling();
            letter.rectTransform.sizeDelta = new Vector2(90f, 90f);
        }

        var start = sceneBindings.mailAnchor - Vector3.up * 0.95f;
        var end = position + Vector3.up * 1.15f;
        float height = Mathf.Lerp(1.2f, 0.3f, Mathf.Abs(start.y - end.y) / 2f);
        var control = (start + end) * 0.5f + Vector3.up * (height * 2.5f);
        for (int i = 0; i < mailPath.Length; i++)
        {
            float t = i / (float)(mailPath.Length - 1);
            float u = 1f - t;
            mailPath[i] = u * u * start + 2f * u * t * control + t * t * end;
            if (i > 0)
                mailDistances[i] = mailDistances[i - 1] + Vector3.Distance(mailPath[i - 1], mailPath[i]);
        }

        mailTime = 0f;
        letter.gameObject.SetActive(true);
        AdvanceLetter(0f, position);
    }

    /// <summary>Follow the moving chief and shrink into the chest on arrival.</summary>
    /// <param name="deltaTime">Presentation frame seconds.</param>
    /// <param name="position">Interpolated chief position.</param>
    private void AdvanceLetter(float deltaTime, Vector3 position)
    {
        mailTime += deltaTime;
        float t = Mathf.Clamp01(mailTime / 0.68f);
        int last = mailPath.Length - 1;
        float distance = t * mailDistances[last];
        int segment = 1;
        while (segment < last && mailDistances[segment] < distance)
            segment++;

        float fraction = Mathf.InverseLerp(mailDistances[segment - 1], mailDistances[segment], distance);
        var point = Vector3.Lerp(mailPath[segment - 1], mailPath[segment], fraction);
        point += (position + Vector3.up * 1.15f - mailPath[last]) * Mathf.SmoothStep(0f, 1f, t);
        var screen = npcCamera.WorldToScreenPoint(point);
        var canvas = letter.canvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var parent = (RectTransform)letter.transform.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, camera, out var local);
        var rect = letter.rectTransform;
        rect.localPosition = local;
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-18f, 14f, t));
        float scale = Mathf.SmoothStep(0.4f, 1f, t / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.24f);
        rect.localScale = Vector3.one * scale;
        if (t >= 1f)
            letter.gameObject.SetActive(false);
    }
}
