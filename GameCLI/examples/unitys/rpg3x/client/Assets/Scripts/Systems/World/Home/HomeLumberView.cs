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
    internal readonly Transform worker;

    /// <summary>Authored standing points and their parent trees.</summary>
    private readonly Transform[] anchors;

    private readonly CuttingPose mayor;
    private readonly CuttingPose partner;

    /// <summary>One reusable tool and animation graph for each participant.</summary>
    private sealed class CuttingPose
    {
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

        /// <summary>Worker's facing during a chop.</summary>
        private Transform chief;

        /// <summary>Direction from the standing point to the tree.</summary>
        private Vector3 facingTree;

        /// <summary>Attachments hidden temporarily during chopping.</summary>
        private readonly System.Collections.Generic.List<GameObject> weapons = new System.Collections.Generic.List<GameObject>();

        private readonly Transform home;

        public CuttingPose(Transform parent, GameObject tool, AnimationClip clip)
        {
            home = parent;
            strike = clip;
            axe = Object.Instantiate(tool, parent, false);
            axe.SetActive(false);
        }

        public void Begin(Transform view, Vector3 direction)
        {
            chief = view;
            facingTree = direction;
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

        public void Sample(float progress)
        {
            chief.rotation = Quaternion.LookRotation(facingTree);
            float phase = Mathf.Repeat(progress, 1f);
            swing.SetTime(phase * strike.length);
            graph.Evaluate(0f);
        }

        public void Stop()
        {
            if (graph.IsValid())
            {
                graph.Destroy();
                player.runtimeAnimatorController = equipment;
                axe.SetActive(false);
                axe.transform.SetParent(home, false);
                foreach (var item in weapons)
                {
                    if (item)
                        item.SetActive(true);
                }

                weapons.Clear();
            }
        }
    }

    public readonly HomeGroveView ground;
    private int mayorTree = -1;
    private int partnerTree = -1;
    private int workerTree = -1;

    /// <summary>Scene variants sharing a single navigation footprint.</summary>
    private readonly Transform intact;

    /// <summary>Original damaged mill.</summary>
    private readonly Transform ruined;

    /// <summary>Whether the village has restored its sawmill.</summary>
    public bool unlocked { get; private set; }

    /// <summary>Existing Minion work animations.</summary>
    private readonly Animator animator;

    /// <summary>Hand-off pose beside the mill entrance.</summary>
    private readonly Vector3 stack;

    /// <summary>Center of the carried pair when it reaches the current stack.</summary>
    private Vector3 landing;

    /// <summary>Facing directions authored at the tree anchors.</summary>
    private readonly Quaternion[] directions;

    /// <summary>One reusable bundle carried on the worker's back.</summary>
    private readonly Transform bundle;

    /// <summary>Carry position authored on the worker prefab before the first unload.</summary>
    private readonly Vector3 carryPosition;

    /// <summary>Last rendered action.</summary>
    private HomeWorker.Phase action;

    /// <summary>Worker approach positions sampled from the Home scene.</summary>
    public F64Vector3D[] timberPoints { get; }

    /// <summary>Capture Unity transforms before installing the logical world.</summary>
    /// <param name="root">Worker on the intact building.</param>
    /// <param name="trees">Ordered chopping positions facing the trees.</param>
    /// <param name="drop">Ground point beside the building.</param>
    /// <param name="tool">Axe prefab.</param>
    /// <param name="clip">Single-handed attack animation.</param>
    public HomeLumberView(Transform root, Transform[] trees, Vector3 drop, GameObject tool, AnimationClip clip,
        CampfireRules.Logging rule)
    {
        ground = new HomeGroveView(trees, rule);
        worker = root;
        intact = root.parent;
        ruined = intact.parent.Find("Ruined");
        anchors = trees;
        mayor = new CuttingPose(intact.parent, tool, clip);
        partner = new CuttingPose(intact.parent, tool, clip);
        animator = root.GetComponentInChildren<Animator>(true);
        bundle = root.Find("LogBundle");
        carryPosition = bundle.localPosition;
        stack = drop;
        SetStackTop(drop + Vector3.up * 0.14f);
        directions = trees.Select(point => point.rotation).ToArray();
        timberPoints = trees.Select(point => F64Vector3D.FromFloat(point.position.x, 0, point.position.z)).ToArray();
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

    /// <summary>Equip the mayor at the chosen tree.</summary>
    public void StartCut(Transform view, int site, Vector3 direction)
    {
        mayorTree = site;
        mayor.Begin(view, direction.sqrMagnitude > 0f ? direction : anchors[site].forward);
    }

    public void StartPartner(Transform view, int site)
    {
        partnerTree = site;
        partner.Begin(view, anchors[site].forward);
    }

    public void PartnerSwing(float progress)
    {
        partner.Sample(progress);
        ground.Swing(partnerTree, progress);
    }

    public void StopPartner()
    {
        partner.Stop();
        ground.Swing(partnerTree, 0);
        partnerTree = -1;
    }

    public void Swing(float progress)
    {
        mayor.Sample(progress);
        ground.Swing(mayorTree, progress);
    }

    public void StopCut()
    {
        mayor.Stop();
        StopPartner();
        ground.Swing(mayorTree, 0);
        mayorTree = -1;
    }

    /// <summary>Walk to a tree, swing, pick up wood and deposit it at the mill.</summary>
    /// <param name="sample">Detached fixed-step worker state.</param>
    /// <param name="interpolation">Position between completed steps.</param>
    /// <param name="deltaTime">Display time since the last frame.</param>
    /// <param name="resting">Hide the worker at night.</param>
    /// <returns>True on the first visible frame of the recruitment greeting.</returns>
    public bool Present(HomeWorker.Sample sample, float interpolation, float deltaTime, bool resting)
    {
        bool reporting = sample.phase == HomeWorker.Phase.Reporting;
        bool arrived = reporting && action != sample.phase;
        var next = resting && !reporting ? HomeWorker.Phase.Hidden : sample.phase;
        if (next == HomeWorker.Phase.Arriving)
            next = HomeWorker.Phase.Walk;

        if (action != next)
        {
            ground.Swing(workerTree, 0);
            workerTree = next == HomeWorker.Phase.Mining ? sample.site : -1;
            action = next;
            worker.gameObject.SetActive(action != HomeWorker.Phase.Hidden);
            bool carrying = action == HomeWorker.Phase.Carry || action == HomeWorker.Phase.Unload;
            bundle.gameObject.SetActive(carrying);
            bool standing = reporting || action == HomeWorker.Phase.Waiting;
            animator.speed = standing ? 0f : 1f;
            if (worker.gameObject.activeInHierarchy)
            {
                if (standing)
                    animator.Play(nameof(HomeWorker.Phase.StartWork), 0, 0f);
                else
                    animator.CrossFadeInFixedTime(action.ToString(), 0.09f, 0, 0f);
            }
        }

        if (workerTree >= 0)
            ground.Swing(workerTree, animator.GetCurrentAnimatorStateInfo(0).normalizedTime);

        if (action != HomeWorker.Phase.Hidden)
        {
            var from = new Vector3(sample.previous.X.Float, 0f, sample.previous.Z.Float);
            var to = new Vector3(sample.position.X.Float, 0f, sample.position.Z.Float);
            worker.position = Vector3.Lerp(from, to, interpolation);
            var rotation = action == HomeWorker.Phase.Unload
                ? Quaternion.LookRotation(stack - worker.position) : directions[sample.site];
            if (reporting)
                rotation = Quaternion.LookRotation(stack - worker.position);
            else if (action == HomeWorker.Phase.Carry || action == HomeWorker.Phase.Walk)
                rotation = from == to ? worker.rotation : Quaternion.LookRotation(to - from);

            worker.rotation = Quaternion.RotateTowards(worker.rotation, rotation, 540f * deltaTime);
            if (bundle.gameObject.activeSelf)
            {
                float t = action == HomeWorker.Phase.Unload
                    ? Mathf.InverseLerp(0.32f, 0.96f, sample.unloadProgress.Float) : 0f;
                bundle.position = Vector3.Lerp(worker.TransformPoint(carryPosition), landing, t)
                    + Vector3.up * (3.4f * t * (1f - t));
            }
        }

        return arrived;
    }

    /// <summary>Place the logs above the stock without tilting the worker.</summary>
    /// <param name="top">World position on the highest visible layer.</param>
    internal void SetStackTop(Vector3 top)
    {
        landing = top + Vector3.up * 0.39f;
    }
}
