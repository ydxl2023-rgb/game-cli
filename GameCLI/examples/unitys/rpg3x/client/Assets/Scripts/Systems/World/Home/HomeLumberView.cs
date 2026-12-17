using System.Linq;
using Oathx.Battle.Maths;
using UnityEngine;

/// <summary>Draw the mill worker and the reusable log bundle from completed battle samples.</summary>
public sealed class HomeLumberView
{
    /// <summary>Worker root on the repaired mill.</summary>
    private readonly Transform worker;

    /// <summary>Existing Minion work animations.</summary>
    private readonly Animator animator;

    /// <summary>Hand-off pose beside the mill entrance.</summary>
    private readonly Quaternion facing;

    /// <summary>Facing directions authored at the tree anchors.</summary>
    private readonly Quaternion[] directions;

    /// <summary>One reusable bundle carried on the worker's back.</summary>
    private readonly Transform bundle;

    /// <summary>Last rendered action.</summary>
    private HomeWorker.Phase action;

    /// <summary>Worker approach positions sampled from the Home scene.</summary>
    public F64Vector3D[] timberPoints { get; }

    /// <summary>Delivery position supplied by the facility table.</summary>
    public F64Vector3D millPoint { get; }

    /// <summary>Capture Unity transforms before installing the logical world.</summary>
    /// <param name="root">Worker on the intact building.</param>
    /// <param name="trees">Ordered chopping positions facing the trees.</param>
    /// <param name="drop">Ground point beside the building.</param>
    public HomeLumberView(Transform root, Transform[] trees, Vector3 drop)
    {
        worker = root;
        animator = root.GetComponentInChildren<Animator>(true);
        bundle = root.Find("LogBundle");
        var direction = root.parent.position - drop;
        direction.y = 0f;
        facing = Quaternion.LookRotation(direction);
        directions = trees.Select(point => point.rotation).ToArray();
        timberPoints = trees.Select(point => F64Vector3D.FromFloat(point.position.x, 0, point.position.z)).ToArray();
        millPoint = F64Vector3D.FromFloat(drop.x, 0, drop.z);
        worker.gameObject.SetActive(false);
    }

    /// <summary>Walk to a tree, swing, pick up wood and deposit it at the mill.</summary>
    /// <param name="sample">Detached fixed-step worker state.</param>
    /// <param name="interpolation">Position between completed steps.</param>
    /// <param name="deltaTime">Display time since the last frame.</param>
    /// <param name="resting">Hide the worker at night.</param>
    public void Present(HomeWorker.Sample sample, float interpolation, float deltaTime, bool resting)
    {
        var next = resting ? HomeWorker.Phase.Hidden : sample.phase;
        if (action != next)
        {
            action = next;
            worker.gameObject.SetActive(action != HomeWorker.Phase.Hidden);
            bool carrying = action == HomeWorker.Phase.Carry || action == HomeWorker.Phase.Unload;
            bundle.gameObject.SetActive(carrying);
            if (worker.gameObject.activeInHierarchy)
                animator.CrossFadeInFixedTime(action.ToString(), 0.09f, 0, 0f);
        }

        if (action != HomeWorker.Phase.Hidden)
        {
            var from = new Vector3(sample.previous.X.Float, 0f, sample.previous.Z.Float);
            var to = new Vector3(sample.position.X.Float, 0f, sample.position.Z.Float);
            worker.position = Vector3.Lerp(from, to, interpolation);
            var rotation = action == HomeWorker.Phase.Unload ? facing : directions[sample.site];
            if (action == HomeWorker.Phase.Carry || action == HomeWorker.Phase.Walk)
                rotation = from == to ? worker.rotation : Quaternion.LookRotation(to - from);

            worker.rotation = Quaternion.RotateTowards(worker.rotation, rotation, 540f * deltaTime);
            if (bundle.gameObject.activeSelf)
            {
                float t = action == HomeWorker.Phase.Unload
                    ? Mathf.InverseLerp(0.32f, 0.96f, sample.unloadProgress.Float) : 0f;
                bundle.localPosition = Vector3.Lerp(new Vector3(0f, 1.08f, -0.55f), new Vector3(0f, 0.28f, 1.45f), t)
                    + Vector3.up * (3.4f * t * (1f - t));
            }
        }
    }
}
