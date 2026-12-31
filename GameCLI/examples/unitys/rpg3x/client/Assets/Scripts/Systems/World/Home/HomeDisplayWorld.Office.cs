using Oathx.Battle.Maths;
using Oathx.Pathfinder;
using Oathx.Widget;
using UnityEngine;

/// <summary>Mailbox interaction is independent of inn repairs and attendance.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Office inbox owned by the Home HUD.</summary>
    internal UIMail inbox;

    /// <summary>Only the envelope collected at the mailbox can open the inbox on arrival.</summary>
    private ItemFlight mailboxFlight;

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
        mailboxFlight = null;
        inbox.Show(worldTime);
    }

    /// <summary>Move a facility attendant along the current delivery route.</summary>
    /// <param name="id">Sender facility.</param>
    /// <param name="point">Logical world position.</param>
    /// <param name="speed">Walk speed, or zero at the destination.</param>
    internal void MoveCourier(int id, Vector3 point, float speed)
    {
        facilityNpcs[id].MoveVisitor(point, speed);
    }

    /// <summary>Fly a confirmed envelope from its sender to the box or the chief.</summary>
    /// <param name="point">Courier position at the handoff.</param>
    /// <param name="direct">Whether the chief received the letter in person.</param>
    internal void ShowDelivery(Vector3 point, bool direct)
    {
        var start = point + Vector3.up;
        if (direct && TryGetView(actorId, out var view))
            FlyItem(start, view.position, true);
        else
            FlyItem(start, sceneBindings.mailAnchor, false);
    }

    /// <summary>Restore the authored idle facing on return.</summary>
    /// <param name="facility">Sender home.</param>
    internal void ReturnCourier(Config.Facility facility)
    {
        MoveCourier(facility.ID, new Vector3(facility.X, facility.Y, facility.Z), 0f);
        facilityNpcs[facility.ID].SetEulerAngles(new Vector3(0f, facility.Yaw, 0f));
    }

    /// <summary>Animate only a confirmed pickup from the local server.</summary>
    internal void ReceiveLetters()
    {
        collectingMail = false;
        if (TryGetView(actorId, out var view))
            mailboxFlight = LaunchItem(sceneBindings.mailAnchor - Vector3.up * 0.95f, view.position, true, 0);
    }

    /// <summary>Consume the pickup once, cancelling it if the chief leaves the box.</summary>
    /// <param name="chief">Chief position at the current simulation step.</param>
    /// <returns>Whether the envelope reached the chief at the mailbox.</returns>
    internal bool FinishMailPickup(Vector2 chief)
    {
        if (mailboxFlight == null)
            return false;

        bool nearby = sceneBindings.MailDistanceSquared(chief) <= 6.25f;
        if (nearby && mailboxFlight.active)
            return false;

        mailboxFlight = null;

        return nearby;
    }

    /// <summary>Dismiss the inbox without changing village services.</summary>
    private void CloseOffice()
    {
        if (inbox)
            inbox.Close();

        mailboxFlight = null;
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

}
