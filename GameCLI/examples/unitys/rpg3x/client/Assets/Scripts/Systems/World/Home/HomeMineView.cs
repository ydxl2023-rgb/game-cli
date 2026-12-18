using Oathx.Battle.Maths;
using UnityEngine;

/// <summary>Scene references and interpolation for the noncombat gold worker.</summary>
public sealed class HomeMineView : MonoBehaviour
{
    /// <summary>Sealed entrance until the unlock task is committed.</summary>
    [SerializeField]
    private GameObject barricade;

    /// <summary>Apply the saved state independently of recruitment.</summary>
    public void SetOpen(bool open, bool forgeOpen)
    {
        loads[0].transform.parent.gameObject.SetActive(forgeOpen);
        barricade.SetActive(!open);
    }

    /// <summary>Pick contact anchor.</summary>
    [SerializeField]
    private Transform seam;
    /// <summary>Delivery anchor.</summary>
    [SerializeField]
    private Transform drop;
    /// <summary>Worker presentation root.</summary>
    [SerializeField]
    private Transform worker;
    /// <summary>Dedicated work controller.</summary>
    [SerializeField]
    private Animator animator;
    /// <summary>Detachable ore.</summary>
    [SerializeField]
    private GameObject cargo;
    /// <summary>Visible stock in the bin.</summary>
    [SerializeField]
    private GameObject[] loads;

    /// <summary>Pack attachment offset restored when leaving the forge.</summary>
    private Vector3 packOffset;

    /// <summary>Last observed animation phase.</summary>
    private HomeWorker.Phase action;

    /// <summary>Number of represented loads in the bin.</summary>
    private int visibleLoads;

    /// <summary>Source bone for the ore.</summary>
    private Transform pack;

    /// <summary>Compensates for the imported rig scale.</summary>
    private Vector3 packScale;

    /// <summary>Moving target for the facility nameplate.</summary>
    public Transform workerView => worker;

    /// <summary>Work position facing the mine.</summary>
    public F64Vector3D minePoint => Point(seam);

    /// <summary>Drop-off position facing the ore bin.</summary>
    public F64Vector3D forgePoint => Point(drop);

    /// <summary>Sample a ground anchor at world startup.</summary>
    private static F64Vector3D Point(Transform anchor)
    {
        return F64Vector3D.FromFloat(anchor.position.x, 0, anchor.position.z);
    }

    /// <summary>Play the work clips without driving simulation from the animator.</summary>
    /// <param name="miner">Latest simulation sample.</param>
    /// <param name="interpolation">Progress between movement samples.</param>
    /// <param name="deltaTime">Elapsed presentation time.</param>
    /// <param name="resting">Hide the worker and ore in transit during the night.</param>
    public void Present(HomeWorker.Sample miner, float interpolation, float deltaTime, bool resting)
    {
        var phase = resting ? HomeWorker.Phase.Hidden : miner.phase;
        if (action != phase)
        {
            if (cargo.transform.parent == transform)
            {
                cargo.transform.SetParent(pack, false);
                cargo.transform.localPosition = packOffset;
                cargo.transform.localRotation = Quaternion.identity;
                cargo.transform.localScale = packScale;
            }

            action = phase;
            worker.gameObject.SetActive(action != HomeWorker.Phase.Hidden);
            cargo.SetActive(action == HomeWorker.Phase.Carry || action == HomeWorker.Phase.Unload);

            if (worker.gameObject.activeSelf)
                animator.CrossFadeInFixedTime(action.ToString(), 0.09f, 0, 0);
        }

        if (worker.gameObject.activeSelf)
        {
            var from = new Vector3(miner.previous.X.Float, 0, miner.previous.Z.Float);
            var to = new Vector3(miner.position.X.Float, 0, miner.position.Z.Float);
            worker.position = Vector3.Lerp(from, to, interpolation);
            var rotation = action == HomeWorker.Phase.Unload ? drop.rotation : seam.rotation;

            if (action == HomeWorker.Phase.Carry || action == HomeWorker.Phase.Walk)
                rotation = from == to ? worker.rotation : Quaternion.LookRotation(to - from);

            worker.rotation = Quaternion.RotateTowards(worker.rotation, rotation, 540 * deltaTime);

            if (action == HomeWorker.Phase.Unload)
                Transfer(miner.unloadProgress.Float);
        }

        while (visibleLoads < miner.deliveries && visibleLoads < loads.Length)
            loads[visibleLoads++].SetActive(true);
    }

    /// <summary>Detach the load during the deposit gesture and arc it into the bin.</summary>
    private void Transfer(float progress)
    {
        if (progress > 0.38f)
        {
            var ore = cargo.transform;
            if (ore.parent != transform)
            {
                pack = ore.parent;
                packOffset = ore.localPosition;
                packScale = ore.localScale;
                ore.SetParent(transform, true);
            }

            var target = loads[visibleLoads % loads.Length].transform.position;
            var t = Mathf.InverseLerp(0.38f, 0.96f, progress);
            ore.position = Vector3.Lerp(pack.TransformPoint(packOffset), target, t)
                + Vector3.up * (3.4f * t * (1 - t));
        }
    }
}
