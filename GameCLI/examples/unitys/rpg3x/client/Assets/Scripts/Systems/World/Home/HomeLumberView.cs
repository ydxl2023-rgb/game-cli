using System.Linq;
using Oathx.Battle.Maths;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Oathx.Avatar;

/// <summary>Draw the mill worker and the reusable log bundle from completed battle samples.</summary>
public sealed class HomeLumberView
{
    /// <summary>Worker root on the repaired mill.</summary>
    private readonly Transform worker;

    /// <summary>Authored standing points and their parent trees.</summary>
    private readonly Transform[] anchors;

    /// <summary>Tool and one-handed swing shared across visits to the grove.</summary>
    private readonly GameObject axe;

    /// <summary>Single strike sampled against logical work progress.</summary>
    private readonly AnimationClip strike;

    /// <summary>Animator returned to normal locomotion after harvesting.</summary>
    private Animator player;

    /// <summary>Equipment controller suspended while the tool clip owns the skeleton.</summary>
    private RuntimeAnimatorController equipment;

    /// <summary>Temporary animation output while the mayor works.</summary>
    private PlayableGraph graph;

    /// <summary>Clip used by the current work cycle.</summary>
    private AnimationClipPlayable swing;

    /// <summary>Trunk currently reacting to hits.</summary>
    private Transform trunk;

    /// <summary>Original orientation of the tree.</summary>
    private Quaternion upright;

    /// <summary>Worker's facing during a chop.</summary>
    private Transform chief;

    /// <summary>Direction from the standing point to the tree.</summary>
    private Vector3 facingTree;

    /// <summary>Attachments hidden temporarily during chopping.</summary>
    private readonly System.Collections.Generic.List<GameObject> weapons = new System.Collections.Generic.List<GameObject>();

    /// <summary>Scene variants sharing a single navigation footprint.</summary>
    private readonly Transform intact;

    /// <summary>Original damaged mill.</summary>
    private readonly Transform ruined;

    /// <summary>Whether the village has restored its sawmill.</summary>
    public bool unlocked { get; private set; }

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
    /// <param name="tool">Axe prefab.</param>
    /// <param name="clip">Single-handed attack animation.</param>
    public HomeLumberView(Transform root, Transform[] trees, Vector3 drop, GameObject tool, AnimationClip clip)
    {
        worker = root;
        intact = root.parent;
        ruined = intact.parent.Find("Ruined");
        anchors = trees;
        strike = clip;
        axe = Object.Instantiate(tool, intact.parent, false);
        axe.SetActive(false);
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

    /// <summary>Show the ruined variant until the mill is restored.</summary>
    /// <param name="open">Committed facility state.</param>
    public void SetOpen(bool open)
    {
        if (open != unlocked || !open)
        {
            unlocked = open;
            intact.gameObject.SetActive(open);
            ruined.gameObject.SetActive(!open);
        }
    }

    /// <summary>Equip only the right hand without changing the saved combat loadout.</summary>
    /// <param name="view">Currently active player model.</param>
    /// <param name="site">Standing point selected by the interaction.</param>
    public void StartCut(Transform view, int site)
    {
        chief = view;
        var anchor = anchors[site];
        trunk = anchor.parent;
        upright = trunk.rotation;
        facingTree = anchor.forward;
        var avatar = view.GetComponentInChildren<XAvatarActor>();
        var hand = avatar.GetBoneNogPoint("41");
        foreach (var grip in new[] { hand, avatar.GetBoneNogPoint("40") })
        {
            foreach (Transform item in grip)
            {
                if (item.gameObject.activeSelf)
                {
                    weapons.Add(item.gameObject);
                    item.gameObject.SetActive(false);
                }
            }
        }

        axe.transform.SetParent(hand, false);
        axe.transform.localScale = Vector3.one * 0.9f;
        axe.SetActive(true);
        player = view.GetComponentInChildren<Animator>();
        equipment = player.runtimeAnimatorController;
        player.runtimeAnimatorController = null;
        graph = PlayableGraph.Create("Village logging");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        swing = AnimationClipPlayable.Create(graph, strike);
        var output = AnimationPlayableOutput.Create(graph, "Axe", player);
        output.SetSourcePlayable(swing);
        graph.Play();
    }

    /// <summary>Sample the current strike and apply a short damped tree recoil on contact.</summary>
    /// <param name="progress">Number of elapsed swings, including the current fraction.</param>
    public void Swing(float progress)
    {
        float phase = Mathf.Repeat(progress, 1f);
        swing.SetTime(phase * strike.length);
        graph.Evaluate(0f);
        float t = Mathf.Clamp01((phase - 0.36f) / 0.64f);
        float angle = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * 5f;
        trunk.rotation = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, facingTree)) * upright;
    }

    /// <summary>Restore the tree, model and equipment on completion or interruption.</summary>
    public void StopCut()
    {
        if (graph.IsValid())
        {
            graph.Destroy();
            player.runtimeAnimatorController = equipment;
            trunk.rotation = upright;
            axe.SetActive(false);
            axe.transform.SetParent(intact.parent, false);
            foreach (var item in weapons)
            {
                if (item)
                    item.SetActive(true);
            }

            weapons.Clear();
        }
    }

    /// <summary>Walk to a tree, swing, pick up wood and deposit it at the mill.</summary>
    /// <param name="sample">Detached fixed-step worker state.</param>
    /// <param name="interpolation">Position between completed steps.</param>
    /// <param name="deltaTime">Display time since the last frame.</param>
    /// <param name="resting">Hide the worker at night.</param>
    public void Present(HomeWorker.Sample sample, float interpolation, float deltaTime, bool resting)
    {
        if (graph.IsValid())
            chief.rotation = Quaternion.LookRotation(facingTree);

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
