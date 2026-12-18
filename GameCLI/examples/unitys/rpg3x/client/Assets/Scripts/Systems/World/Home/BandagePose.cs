using System.Collections.Generic;
using System.Linq;
using Oathx.Avatar;
using UnityEngine;

/// <summary>Pose the chief over the wound and alternate wrapping hands while the skill runs.</summary>
internal sealed class BandagePose
{
    /// <summary>Player model whose ordinary pose resumes after treatment.</summary>
    private readonly Animator animator;

    /// <summary>Original pose prevents accumulation across frames.</summary>
    private readonly List<(Transform bone, Quaternion local)> pose = new List<(Transform, Quaternion)>();

    /// <summary>Hand attachments hidden until both hands are free again.</summary>
    private readonly List<GameObject> weapons = new List<GameObject>();

    /// <summary>Body joints used by all weapon forms.</summary>
    private readonly Dictionary<string, Transform> bones;

    /// <summary>Horizontal direction from the chief to the wound.</summary>
    private readonly Vector3 forward;

    /// <summary>Axis for flexion and side-to-side wrapping.</summary>
    private readonly Vector3 right;

    /// <summary>Rest position before crouching.</summary>
    private readonly Vector3 hips;

    /// <summary>Visible strip between the hands.</summary>
    private readonly LineRenderer cloth;

    /// <summary>Capture the current skeleton without changing the equipped weapon form.</summary>
    internal BandagePose(Transform chief, Vector3 patient, bool showBandage = true)
    {
        animator = chief.GetComponentInChildren<Animator>();
        var avatar = chief.GetComponentInChildren<XAvatarActor>();
        foreach (string key in new[] { "40", "41" })
        {
            foreach (Transform item in avatar.GetBoneNogPoint(key))
            {
                if (item.gameObject.activeSelf)
                {
                    weapons.Add(item.gameObject);
                    item.gameObject.SetActive(false);
                }
            }
        }

        bones = animator.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name)
            .ToDictionary(group => group.Key, group => group.First());
        foreach (var key in new[] { "spine_01", "neck_01", "upperarm_l", "upperarm_r", "lowerarm_l",
            "lowerarm_r", "thigh_l", "thigh_r", "calf_l", "calf_r" })
            pose.Add((bones[key], bones[key].localRotation));

        hips = bones["pelvis"].localPosition;
        forward = Vector3.ProjectOnPlane(patient - chief.position, Vector3.up).normalized;
        if (forward == Vector3.zero)
            forward = chief.forward;

        right = Vector3.Cross(Vector3.up, forward);
        animator.enabled = false;
        if (!showBandage)
            return;

        cloth = new GameObject("BandageWrap").AddComponent<LineRenderer>();
        cloth.transform.SetParent(chief, false);
        cloth.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        cloth.startColor = cloth.endColor = new Color(1f, 0.95f, 0.75f);
        cloth.startWidth = cloth.endWidth = 0.105f;
        cloth.positionCount = 3;
    }

    /// <summary>Lower the torso and alternate the hands without affecting the logical transform.</summary>
    internal void Sample(float elapsed, float duration)
    {
        float blend = Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed, duration - elapsed) / 0.35f);
        float wave = Mathf.Sin(elapsed * Mathf.PI * 3f);
        foreach (var joint in pose)
            joint.bone.localRotation = joint.local;

        var pelvis = bones["pelvis"];
        pelvis.localPosition = hips;
        pelvis.position -= Vector3.up * (0.09f * blend);
        bones["spine_01"].rotation = Quaternion.AngleAxis((46f + 4f * wave) * blend, right)
            * bones["spine_01"].rotation;
        bones["neck_01"].rotation = Quaternion.AngleAxis(-12f * blend, right) * bones["neck_01"].rotation;
        Wrap("_l", -1f, wave, blend);
        Wrap("_r", 1f, wave, blend);
        if (!cloth)
            return;

        var leftHand = bones["hand_l"].position;
        var rightHand = bones["hand_r"].position;
        cloth.enabled = blend > 0.5f;
        cloth.SetPosition(0, leftHand);
        cloth.SetPosition(1, (leftHand + rightHand) * 0.5f - Vector3.up * 0.12f);
        cloth.SetPosition(2, rightHand);
    }

    /// <summary>Keep the knee bent and guide one forearm toward the guest.</summary>
    private void Wrap(string side, float sign, float wave, float blend)
    {
        var thigh = bones["thigh" + side];
        var calf = bones["calf" + side];
        thigh.rotation = Quaternion.AngleAxis(-28f * blend, right) * thigh.rotation;
        calf.rotation = Quaternion.AngleAxis(56f * blend, right) * calf.rotation;

        var arm = bones["upperarm" + side];
        var elbow = bones["lowerarm" + side];
        var hand = bones["hand" + side];
        float reach = sign * wave;
        var aim = Vector3.down + forward * (0.35f + reach * 0.35f) + right * (0.18f * sign);
        arm.rotation = Quaternion.Slerp(Quaternion.identity,
            Quaternion.FromToRotation(elbow.position - arm.position, aim), blend) * arm.rotation;
        aim = forward + Vector3.down * (0.8f - reach * 0.5f) - right * (0.6f * sign);
        elbow.rotation = Quaternion.Slerp(Quaternion.identity,
            Quaternion.FromToRotation(hand.position - elbow.position, aim), blend) * elbow.rotation;
    }

    /// <summary>Return transient appearance on success, interruption or scene shutdown.</summary>
    internal void Restore()
    {
        if (animator)
        {
            foreach (var joint in pose)
                joint.bone.localRotation = joint.local;

            bones["pelvis"].localPosition = hips;
            animator.enabled = true;
        }

        foreach (var weapon in weapons)
        {
            if (weapon)
                weapon.SetActive(true);
        }

        if (cloth)
        {
            Object.Destroy(cloth.sharedMaterial);
            Object.Destroy(cloth.gameObject);
        }
    }
}
