using System;
using System.Collections.Generic;
using Config;

/// <summary>Typed copies and comparisons for local save records. Maintain with tools/save-memory.</summary>
internal static class VillageCopy
{
    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, BlacksmithAttributes> Copy(Dictionary<int, BlacksmithAttributes> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, BlacksmithAttributes>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, BlacksmithAttributes> left,
        Dictionary<int, BlacksmithAttributes> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static BlacksmithAttributes Copy(BlacksmithAttributes source)
    {
        if (source == null)
            return null;

        var copy = new BlacksmithAttributes
        {
            modifiers = Copy(source.modifiers),
            equipment = Copy(source.equipment),
            ruleVersion = source.ruleVersion,
            heroId = source.heroId,
            level = source.level,
            star = source.star,
            skillIds = Copy(source.skillIds),
            power = source.power,
            baseAttack = source.baseAttack,
            baseHealth = source.baseHealth,
            baseArmor = source.baseArmor,
            equipmentAttack = source.equipmentAttack,
            equipmentHealth = source.equipmentHealth,
            equipmentArmor = source.equipmentArmor,
            equipmentIds = Copy(source.equipmentIds),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(BlacksmithAttributes left, BlacksmithAttributes right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.modifiers, right.modifiers)
            && Same(left.equipment, right.equipment)
            && left.ruleVersion == right.ruleVersion
            && left.heroId == right.heroId
            && left.level == right.level
            && left.star == right.star
            && Same(left.skillIds, right.skillIds)
            && left.power == right.power
            && left.baseAttack == right.baseAttack
            && left.baseHealth == right.baseHealth
            && left.baseArmor == right.baseArmor
            && left.equipmentAttack == right.equipmentAttack
            && left.equipmentHealth == right.equipmentHealth
            && left.equipmentArmor == right.equipmentArmor
            && Same(left.equipmentIds, right.equipmentIds);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static long[] Copy(long[] source)
    {
        if (source == null)
            return null;

        return (long[])source.Clone();
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(long[] left, long[] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(left[i] == right[i]))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static int[] Copy(int[] source)
    {
        if (source == null)
            return null;

        return (int[])source.Clone();
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(int[] left, int[] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(left[i] == right[i]))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static BlacksmithEquipment[] Copy(BlacksmithEquipment[] source)
    {
        if (source == null)
            return null;

        var copy = (BlacksmithEquipment[])source.Clone();
        for (int i = 0; i < source.Length; i++)
            copy[i] = Copy(source[i]);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(BlacksmithEquipment[] left, BlacksmithEquipment[] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static BlacksmithEquipment Copy(BlacksmithEquipment source)
    {
        if (source == null)
            return null;

        var copy = new BlacksmithEquipment
        {
            level = source.level,
            locked = source.locked,
            affixes = Copy(source.affixes),
            id = source.id,
            recipeId = source.recipeId,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(BlacksmithEquipment left, BlacksmithEquipment right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.level == right.level
            && left.locked == right.locked
            && Same(left.affixes, right.affixes)
            && left.id == right.id
            && left.recipeId == right.recipeId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<int> Copy(List<int> source)
    {
        if (source == null)
            return null;

        return new List<int>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<int> left, List<int> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(left[i] == right[i]))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, int> Copy(Dictionary<int, int> source)
    {
        if (source == null)
            return null;

        return new Dictionary<int, int>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, int> left, Dictionary<int, int> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightReport Copy(FightReport source)
    {
        if (source == null)
            return null;

        var copy = new FightReport
        {
            attemptId = source.attemptId,
            mode = source.mode,
            eventId = source.eventId,
            defId = source.defId,
            taxRate = source.taxRate,
            materialDrops = Copy(source.materialDrops),
            settlement = Copy(source.settlement),
            roomPath = source.roomPath,
            campaignGoal = source.campaignGoal,
            campaignRounds = source.campaignRounds,
            stageId = source.stageId,
            ruleVersion = source.ruleVersion,
            orderVersion = source.orderVersion,
            wins = source.wins,
            lanes = source.lanes,
            won = source.won,
            rewardCount = source.rewardCount,
            firstClearReward = Copy(source.firstClearReward),
            firstClearRewards = Copy(source.firstClearRewards),
            regularRewards = Copy(source.regularRewards),
            grantedRewards = Copy(source.grantedRewards),
            actions = Copy(source.actions),
            formatVersion = source.formatVersion,
            formation = Copy(source.formation),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightReport left, FightReport right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.attemptId == right.attemptId
            && left.mode == right.mode
            && left.eventId == right.eventId
            && left.defId == right.defId
            && left.taxRate == right.taxRate
            && Same(left.materialDrops, right.materialDrops)
            && Same(left.settlement, right.settlement)
            && left.roomPath == right.roomPath
            && left.campaignGoal == right.campaignGoal
            && left.campaignRounds == right.campaignRounds
            && left.stageId == right.stageId
            && left.ruleVersion == right.ruleVersion
            && left.orderVersion == right.orderVersion
            && left.wins == right.wins
            && left.lanes == right.lanes
            && left.won == right.won
            && left.rewardCount == right.rewardCount
            && Same(left.firstClearReward, right.firstClearReward)
            && Same(left.firstClearRewards, right.firstClearRewards)
            && Same(left.regularRewards, right.regularRewards)
            && Same(left.grantedRewards, right.grantedRewards)
            && Same(left.actions, right.actions)
            && left.formatVersion == right.formatVersion
            && Same(left.formation, right.formation);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightLane> Copy(List<FightLane> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightLane>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightLane> left, List<FightLane> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightLane Copy(FightLane source)
    {
        if (source == null)
            return null;

        var copy = new FightLane
        {
            id = source.id,
            number = source.number,
            displayOrder = source.displayOrder,
            actionGap = source.actionGap,
            bossActionGap = source.bossActionGap,
            hero = Copy(source.hero),
            members = Copy(source.members),
            won = source.won,
            encounters = Copy(source.encounters),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightLane left, FightLane right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.number == right.number
            && left.displayOrder == right.displayOrder
            && left.actionGap == right.actionGap
            && left.bossActionGap == right.bossActionGap
            && Same(left.hero, right.hero)
            && Same(left.members, right.members)
            && left.won == right.won
            && Same(left.encounters, right.encounters);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightEncounter> Copy(List<FightEncounter> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightEncounter>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightEncounter> left, List<FightEncounter> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightEncounter Copy(FightEncounter source)
    {
        if (source == null)
            return null;

        var copy = new FightEncounter
        {
            waveId = source.waveId,
            enemies = Copy(source.enemies),
            rounds = Copy(source.rounds),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightEncounter left, FightEncounter right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.waveId == right.waveId
            && Same(left.enemies, right.enemies)
            && Same(left.rounds, right.rounds);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightRound> Copy(List<FightRound> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightRound>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightRound> left, List<FightRound> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightRound Copy(FightRound source)
    {
        if (source == null)
            return null;

        var copy = new FightRound
        {
            number = source.number,
            actions = Copy(source.actions),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightRound left, FightRound right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.number == right.number
            && Same(left.actions, right.actions);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightAction> Copy(List<FightAction> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightAction>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightAction> left, List<FightAction> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightAction Copy(FightAction source)
    {
        if (source == null)
            return null;

        var copy = new FightAction(source.laneId, source.round, source.heroAttacked, source.damage,
            source.heroHp, source.enemyHp, source.waveId, source.slot)
        {
            projectile = FightConfigCopy.Row(source.projectile),
            selectorIds = Copy(source.selectorIds),
            skillId = source.skillId,
            kind = source.kind,
            playId = source.playId,
            playback = FightConfigCopy.Row(source.playback),
            casterId = source.casterId,
            effects = Copy(source.effects),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightAction left, FightAction right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.projectile == right.projectile
            && Same(left.selectorIds, right.selectorIds)
            && left.skillId == right.skillId
            && left.kind == right.kind
            && left.playId == right.playId
            && left.playback == right.playback
            && left.casterId == right.casterId
            && Same(left.effects, right.effects);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightEffect> Copy(List<FightEffect> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightEffect>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightEffect> left, List<FightEffect> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightEffect Copy(FightEffect source)
    {
        if (source == null)
            return null;

        var copy = new FightEffect
        {
            revival = Copy(source.revival),
            directHit = source.directHit,
            sourceId = source.sourceId,
            sourceEffectId = source.sourceEffectId,
            kind = source.kind,
            hitIndex = source.hitIndex,
            targets = Copy(source.targets),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightEffect left, FightEffect right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.revival, right.revival)
            && left.directHit == right.directHit
            && left.sourceId == right.sourceId
            && left.sourceEffectId == right.sourceEffectId
            && left.kind == right.kind
            && left.hitIndex == right.hitIndex
            && Same(left.targets, right.targets);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightTarget> Copy(List<FightTarget> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightTarget>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightTarget> left, List<FightTarget> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightTarget Copy(FightTarget source)
    {
        if (source == null)
            return null;

        var copy = new FightTarget
        {
            shieldDelta = source.shieldDelta,
            shield = source.shield,
            buffs = Copy(source.buffs),
            blocked = source.blocked,
            missed = source.missed,
            flee = source.flee,
            critical = source.critical,
            evaded = source.evaded,
            instanceId = source.instanceId,
            delta = source.delta,
            power = source.power,
            displayHeight = source.displayHeight,
            health = source.health,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightTarget left, FightTarget right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.shieldDelta == right.shieldDelta
            && left.shield == right.shield
            && Same(left.buffs, right.buffs)
            && left.blocked == right.blocked
            && left.missed == right.missed
            && left.flee == right.flee
            && left.critical == right.critical
            && left.evaded == right.evaded
            && left.instanceId == right.instanceId
            && left.delta == right.delta
            && left.power == right.power
            && left.displayHeight == right.displayHeight
            && left.health == right.health;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightBuffChange> Copy(List<FightBuffChange> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightBuffChange>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightBuffChange> left, List<FightBuffChange> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightBuffChange Copy(FightBuffChange source)
    {
        if (source == null)
            return null;

        var copy = new FightBuffChange
        {
            state = source.state,
            effectType = source.effectType,
            presentation = Copy(source.presentation),
            buffId = source.buffId,
            sourceId = source.sourceId,
            operation = source.operation,
            stacks = source.stacks,
            rounds = source.rounds,
            playId = source.playId,
            showId = source.showId,
            shield = source.shield,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightBuffChange left, FightBuffChange right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.state == right.state
            && left.effectType == right.effectType
            && Same(left.presentation, right.presentation)
            && left.buffId == right.buffId
            && left.sourceId == right.sourceId
            && left.operation == right.operation
            && left.stacks == right.stacks
            && left.rounds == right.rounds
            && left.playId == right.playId
            && left.showId == right.showId
            && left.shield == right.shield;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightBuffPresentation Copy(FightBuffPresentation source)
    {
        if (source == null)
            return null;

        var copy = new FightBuffPresentation
        {
            particle = source.particle,
            point = source.point,
            offsetX = source.offsetX,
            offsetY = source.offsetY,
            offsetZ = source.offsetZ,
            playType = source.playType,
            delay = source.delay,
            label = source.label,
            iconPath = source.iconPath,
            color = source.color,
            size = source.size,
            sort = source.sort,
            showStack = source.showStack,
            beneficial = source.beneficial,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightBuffPresentation left, FightBuffPresentation right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.particle == right.particle
            && left.point == right.point
            && left.offsetX == right.offsetX
            && left.offsetY == right.offsetY
            && left.offsetZ == right.offsetZ
            && left.playType == right.playType
            && left.delay == right.delay
            && left.label == right.label
            && left.iconPath == right.iconPath
            && left.color == right.color
            && left.size == right.size
            && left.sort == right.sort
            && left.showStack == right.showStack
            && left.beneficial == right.beneficial;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightRevivePresentation Copy(FightRevivePresentation source)
    {
        if (source == null)
            return null;

        var copy = new FightRevivePresentation
        {
            instanceId = source.instanceId,
            playback = FightConfigCopy.Row(source.playback),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightRevivePresentation left, FightRevivePresentation right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.instanceId == right.instanceId
            && left.playback == right.playback;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightParticipant[] Copy(FightParticipant[] source)
    {
        if (source == null)
            return null;

        var copy = (FightParticipant[])source.Clone();
        for (int i = 0; i < source.Length; i++)
            copy[i] = Copy(source[i]);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightParticipant[] left, FightParticipant[] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightParticipant Copy(FightParticipant source)
    {
        if (source == null)
            return null;

        var copy = new FightParticipant
        {
            speed = source.speed,
            star = source.star,
            skillIds = Copy(source.skillIds),
            rebirthPlayback = FightConfigCopy.Row(source.rebirthPlayback),
            instanceId = source.instanceId,
            ownedHeroId = source.ownedHeroId,
            slot = source.slot,
            attack = source.attack,
            armor = source.armor,
            attributes = Copy(source.attributes),
            equipmentIds = Copy(source.equipmentIds),
            modelId = source.modelId,
            gold = source.gold,
            power = source.power,
            level = source.level,
            tradeType = source.tradeType,
            displayHeight = source.displayHeight,
            isBoss = source.isBoss,
            column = source.column,
            isElite = source.isElite,
            health = source.health,
            maxHealth = source.maxHealth,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightParticipant left, FightParticipant right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.speed == right.speed
            && left.star == right.star
            && Same(left.skillIds, right.skillIds)
            && left.rebirthPlayback == right.rebirthPlayback
            && left.instanceId == right.instanceId
            && left.ownedHeroId == right.ownedHeroId
            && left.slot == right.slot
            && left.attack == right.attack
            && left.armor == right.armor
            && Same(left.attributes, right.attributes)
            && Same(left.equipmentIds, right.equipmentIds)
            && left.modelId == right.modelId
            && left.gold == right.gold
            && left.power == right.power
            && left.level == right.level
            && left.tradeType == right.tradeType
            && left.displayHeight == right.displayHeight
            && left.isBoss == right.isBoss
            && left.column == right.column
            && left.isElite == right.isElite
            && left.health == right.health
            && left.maxHealth == right.maxHealth;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightParticipant> Copy(List<FightParticipant> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightParticipant>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightParticipant> left, List<FightParticipant> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightReward> Copy(List<FightReward> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightReward>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightReward> left, List<FightReward> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightReward Copy(FightReward source)
    {
        if (source == null)
            return null;

        var copy = new FightReward
        {
            itemId = source.itemId,
            amount = source.amount,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightReward left, FightReward right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.itemId == right.itemId
            && left.amount == right.amount;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightSettlementContext Copy(FightSettlementContext source)
    {
        if (source == null)
            return null;

        var copy = new FightSettlementContext
        {
            areaId = source.areaId,
            finalBossId = source.finalBossId,
            mapNameTextId = source.mapNameTextId,
            stageNameTextId = source.stageNameTextId,
            defeatGuideId = source.defeatGuideId,
            currentAreaId = source.currentAreaId,
            area2Unlocked = source.area2Unlocked,
            firstFailed = source.firstFailed,
            eligibleFailTipIds = Copy(source.eligibleFailTipIds),
            failTips = Copy(source.failTips),
            teamResults = Copy(source.teamResults),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightSettlementContext left, FightSettlementContext right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.areaId == right.areaId
            && left.finalBossId == right.finalBossId
            && left.mapNameTextId == right.mapNameTextId
            && left.stageNameTextId == right.stageNameTextId
            && left.defeatGuideId == right.defeatGuideId
            && left.currentAreaId == right.currentAreaId
            && left.area2Unlocked == right.area2Unlocked
            && left.firstFailed == right.firstFailed
            && Same(left.eligibleFailTipIds, right.eligibleFailTipIds)
            && Same(left.failTips, right.failTips)
            && Same(left.teamResults, right.teamResults);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightTeamSettlement> Copy(List<FightTeamSettlement> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightTeamSettlement>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightTeamSettlement> left, List<FightTeamSettlement> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightTeamSettlement Copy(FightTeamSettlement source)
    {
        if (source == null)
            return null;

        var copy = new FightTeamSettlement
        {
            laneNumber = source.laneNumber,
            grossGold = source.grossGold,
            netGold = source.netGold,
            taxGold = source.taxGold,
            dropItems = Copy(source.dropItems),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightTeamSettlement left, FightTeamSettlement right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.laneNumber == right.laneNumber
            && left.grossGold == right.grossGold
            && left.netGold == right.netGold
            && left.taxGold == right.taxGold
            && Same(left.dropItems, right.dropItems);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<FightFailureTip> Copy(List<FightFailureTip> source)
    {
        if (source == null)
            return null;

        var copy = new List<FightFailureTip>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<FightFailureTip> left, List<FightFailureTip> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightFailureTip Copy(FightFailureTip source)
    {
        if (source == null)
            return null;

        var copy = new FightFailureTip
        {
            id = source.id,
            titleTextId = source.titleTextId,
            iconPath = source.iconPath,
            conditionType = source.conditionType,
            conditionValue = source.conditionValue,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightFailureTip left, FightFailureTip right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.titleTextId == right.titleTextId
            && left.iconPath == right.iconPath
            && left.conditionType == right.conditionType
            && left.conditionValue == right.conditionValue;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static FightMaterialDrops Copy(FightMaterialDrops source)
    {
        if (source == null)
            return null;

        var copy = new FightMaterialDrops
        {
            eliteItems = Copy(source.eliteItems),
            bonusItems = Copy(source.bonusItems),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(FightMaterialDrops left, FightMaterialDrops right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.eliteItems, right.eliteItems)
            && Same(left.bonusItems, right.bonusItems);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, int[]> Copy(Dictionary<int, int[]> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, int[]>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, int[]> left, Dictionary<int, int[]> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeVillageSave Copy(HomeVillageSave source)
    {
        if (source == null)
            return null;

        var copy = new HomeVillageSave
        {
            arena = Copy(source.arena),
            growth = Copy(source.growth),
            heroReceipts = Copy(source.heroReceipts),
            heroExperienceReceipts = Copy(source.heroExperienceReceipts),
            taskCalls = Copy(source.taskCalls),
            graveyard = Copy(source.graveyard),
            healthPoints = Copy(source.healthPoints),
            hospital = Copy(source.hospital),
            inn = Copy(source.inn),
            idle = Copy(source.idle),
            tax = Copy(source.tax),
            settlementLevel = source.settlementLevel,
            recruit = Copy(source.recruit),
            deployment = Copy(source.deployment),
            explore = Copy(source.explore),
            blacksmith = Copy(source.blacksmith),
            items = Copy(source.items),
            buildings = Copy(source.buildings),
            buildingUpgradeReceipts = Copy(source.buildingUpgradeReceipts),
            settlementUpgradeReceipts = Copy(source.settlementUpgradeReceipts),
            receipts = Copy(source.receipts),
            heroId = source.heroId,
            healthPercent = source.healthPercent,
            heroGold = source.heroGold,
            heroGoldById = Copy(source.heroGoldById),
            recruitmentAcknowledged = source.recruitmentAcknowledged,
            purchases = source.purchases,
            passedStages = Copy(source.passedStages),
            assemblies = Copy(source.assemblies),
            fightReceipts = Copy(source.fightReceipts),
            fixedFailureSeen = source.fixedFailureSeen,
            shopPurchases = Copy(source.shopPurchases),
            shop = Copy(source.shop),
            materialTrades = Copy(source.materialTrades),
            crafts = source.crafts,
            recovery = source.recovery,
            healingEndTicks = source.healingEndTicks,
            hospitalRevenue = source.hospitalRevenue,
            hospitalCollections = source.hospitalCollections,
            innEnergyInitialized = source.innEnergyInitialized,
            innMeals = source.innMeals,
            energyPercent = source.energyPercent,
            innRestEndTicks = source.innRestEndTicks,
            innCrafts = source.innCrafts,
            innRevenue = source.innRevenue,
            questValue = source.questValue,
            createdDay = source.createdDay,
            daily = Copy(source.daily),
            firstRechargePopupDay = source.firstRechargePopupDay,
            firstGiftStartTicks = source.firstGiftStartTicks,
            firstGiftDays = Copy(source.firstGiftDays),
            growthTrial = Copy(source.growthTrial),
            relicDraw = Copy(source.relicDraw),
            sevenDaySign = Copy(source.sevenDaySign),
            statueParts = Copy(source.statueParts),
            statueRevision = source.statueRevision,
            statueUpgrades = source.statueUpgrades,
            tower = Copy(source.tower),
            totems = Copy(source.totems),
            lastTotemId = source.lastTotemId,
            campaign = Copy(source.campaign),
            manor = Copy(source.manor),
            mysticRealm = Copy(source.mysticRealm),
            reportId = source.reportId,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeVillageSave left, HomeVillageSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.arena, right.arena)
            && Same(left.growth, right.growth)
            && Same(left.heroReceipts, right.heroReceipts)
            && Same(left.heroExperienceReceipts, right.heroExperienceReceipts)
            && Same(left.taskCalls, right.taskCalls)
            && Same(left.graveyard, right.graveyard)
            && Same(left.healthPoints, right.healthPoints)
            && Same(left.hospital, right.hospital)
            && Same(left.inn, right.inn)
            && Same(left.idle, right.idle)
            && Same(left.tax, right.tax)
            && left.settlementLevel == right.settlementLevel
            && Same(left.recruit, right.recruit)
            && Same(left.deployment, right.deployment)
            && Same(left.explore, right.explore)
            && Same(left.blacksmith, right.blacksmith)
            && Same(left.items, right.items)
            && Same(left.buildings, right.buildings)
            && Same(left.buildingUpgradeReceipts, right.buildingUpgradeReceipts)
            && Same(left.settlementUpgradeReceipts, right.settlementUpgradeReceipts)
            && Same(left.receipts, right.receipts)
            && left.heroId == right.heroId
            && left.healthPercent == right.healthPercent
            && left.heroGold == right.heroGold
            && Same(left.heroGoldById, right.heroGoldById)
            && left.recruitmentAcknowledged == right.recruitmentAcknowledged
            && left.purchases == right.purchases
            && Same(left.passedStages, right.passedStages)
            && Same(left.assemblies, right.assemblies)
            && Same(left.fightReceipts, right.fightReceipts)
            && left.fixedFailureSeen == right.fixedFailureSeen
            && Same(left.shopPurchases, right.shopPurchases)
            && Same(left.shop, right.shop)
            && Same(left.materialTrades, right.materialTrades)
            && left.crafts == right.crafts
            && left.recovery == right.recovery
            && left.healingEndTicks == right.healingEndTicks
            && left.hospitalRevenue == right.hospitalRevenue
            && left.hospitalCollections == right.hospitalCollections
            && left.innEnergyInitialized == right.innEnergyInitialized
            && left.innMeals == right.innMeals
            && left.energyPercent == right.energyPercent
            && left.innRestEndTicks == right.innRestEndTicks
            && left.innCrafts == right.innCrafts
            && left.innRevenue == right.innRevenue
            && left.questValue == right.questValue
            && left.createdDay == right.createdDay
            && Same(left.daily, right.daily)
            && left.firstRechargePopupDay == right.firstRechargePopupDay
            && left.firstGiftStartTicks == right.firstGiftStartTicks
            && Same(left.firstGiftDays, right.firstGiftDays)
            && Same(left.growthTrial, right.growthTrial)
            && Same(left.relicDraw, right.relicDraw)
            && Same(left.sevenDaySign, right.sevenDaySign)
            && Same(left.statueParts, right.statueParts)
            && left.statueRevision == right.statueRevision
            && left.statueUpgrades == right.statueUpgrades
            && Same(left.tower, right.tower)
            && Same(left.totems, right.totems)
            && left.lastTotemId == right.lastTotemId
            && Same(left.campaign, right.campaign)
            && Same(left.manor, right.manor)
            && Same(left.mysticRealm, right.mysticRealm)
            && left.reportId == right.reportId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static MysticRealmSave Copy(MysticRealmSave source)
    {
        if (source == null)
            return null;

        var copy = new MysticRealmSave
        {
            revision = source.revision,
            day = source.day,
            exploreTimes = source.exploreTimes,
            maxMainId = source.maxMainId,
            completed = Copy(source.completed),
            run = Copy(source.run),
            record = Copy(source.record),
            teams = Copy(source.teams),
            speedup = source.speedup,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(MysticRealmSave left, MysticRealmSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.revision == right.revision
            && left.day == right.day
            && left.exploreTimes == right.exploreTimes
            && left.maxMainId == right.maxMainId
            && Same(left.completed, right.completed)
            && Same(left.run, right.run)
            && Same(left.record, right.record)
            && Same(left.teams, right.teams)
            && left.speedup == right.speedup;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static int[][] Copy(int[][] source)
    {
        if (source == null)
            return null;

        var copy = (int[][])source.Clone();
        for (int i = 0; i < source.Length; i++)
            copy[i] = Copy(source[i]);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(int[][] left, int[][] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static MysticRecord Copy(MysticRecord source)
    {
        if (source == null)
            return null;

        var copy = new MysticRecord
        {
            expires = source.expires,
            ap = source.ap,
            rescues = Copy(source.rescues),
            items = Copy(source.items),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(MysticRecord left, MysticRecord right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.expires == right.expires
            && left.ap == right.ap
            && Same(left.rescues, right.rescues)
            && Same(left.items, right.items);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, long> Copy(Dictionary<int, long> source)
    {
        if (source == null)
            return null;

        return new Dictionary<int, long>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, long> left, Dictionary<int, long> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static MysticRun Copy(MysticRun source)
    {
        if (source == null)
            return null;

        var copy = new MysticRun
        {
            mainId = source.mainId,
            level = source.level,
            layoutId = source.layoutId,
            sceneId = source.sceneId,
            ap = source.ap,
            costAp = source.costAp,
            rescueAp = source.rescueAp,
            pendingRescueAp = source.pendingRescueAp,
            badgeUsed = source.badgeUsed,
            curPos = source.curPos,
            sweep = source.sweep,
            settled = source.settled,
            cells = Copy(source.cells),
            items = Copy(source.items),
            recruitIds = Copy(source.recruitIds),
            rescues = Copy(source.rescues),
            pending = Copy(source.pending),
            battleIndex = source.battleIndex,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(MysticRun left, MysticRun right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.mainId == right.mainId
            && left.level == right.level
            && left.layoutId == right.layoutId
            && left.sceneId == right.sceneId
            && left.ap == right.ap
            && left.costAp == right.costAp
            && left.rescueAp == right.rescueAp
            && left.pendingRescueAp == right.pendingRescueAp
            && left.badgeUsed == right.badgeUsed
            && left.curPos == right.curPos
            && left.sweep == right.sweep
            && left.settled == right.settled
            && Same(left.cells, right.cells)
            && Same(left.items, right.items)
            && Same(left.recruitIds, right.recruitIds)
            && Same(left.rescues, right.rescues)
            && Same(left.pending, right.pending)
            && left.battleIndex == right.battleIndex;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<MysticCell> Copy(List<MysticCell> source)
    {
        if (source == null)
            return null;

        var copy = new List<MysticCell>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<MysticCell> left, List<MysticCell> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static MysticCell Copy(MysticCell source)
    {
        if (source == null)
            return null;

        var copy = new MysticCell
        {
            nodeType = source.nodeType,
            status = source.status,
            workerId = source.workerId,
            talent = source.talent,
            choiceId = source.choiceId,
            battleId = source.battleId,
            nodeValue = source.nodeValue,
            itemId = source.itemId,
            experience = source.experience,
            outcomes = Copy(source.outcomes),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(MysticCell left, MysticCell right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.nodeType == right.nodeType
            && left.status == right.status
            && left.workerId == right.workerId
            && left.talent == right.talent
            && left.choiceId == right.choiceId
            && left.battleId == right.battleId
            && left.nodeValue == right.nodeValue
            && left.itemId == right.itemId
            && left.experience == right.experience
            && Same(left.outcomes, right.outcomes);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static MysticCell[] Copy(MysticCell[] source)
    {
        if (source == null)
            return null;

        var copy = (MysticCell[])source.Clone();
        for (int i = 0; i < source.Length; i++)
            copy[i] = Copy(source[i]);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(MysticCell[] left, MysticCell[] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorSave Copy(ManorSave source)
    {
        if (source == null)
            return null;

        var copy = new ManorSave
        {
            points = Copy(source.points),
            workers = Copy(source.workers),
            level = source.level,
            fatigue = source.fatigue,
            day = source.day,
            woodOutput = source.woodOutput,
            nextSpawn = source.nextSpawn,
            serial = source.serial,
            refreshCount = source.refreshCount,
            searchAt = source.searchAt,
            rivals = Copy(source.rivals),
            results = Copy(source.results),
            neighborIds = Copy(source.neighborIds),
            raidAt = source.raidAt,
            revision = source.revision,
            now = source.now,
            freeAt = source.freeAt,
            gathered = source.gathered,
            auraLevel = source.auraLevel,
            population = source.population,
            purchased = source.purchased,
            activeCounts = Copy(source.activeCounts),
            grants = Copy(source.grants),
            rewards = Copy(source.rewards),
            receipts = Copy(source.receipts),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorSave left, ManorSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.points, right.points)
            && Same(left.workers, right.workers)
            && left.level == right.level
            && left.fatigue == right.fatigue
            && left.day == right.day
            && left.woodOutput == right.woodOutput
            && left.nextSpawn == right.nextSpawn
            && left.serial == right.serial
            && left.refreshCount == right.refreshCount
            && left.searchAt == right.searchAt
            && Same(left.rivals, right.rivals)
            && Same(left.results, right.results)
            && Same(left.neighborIds, right.neighborIds)
            && left.raidAt == right.raidAt
            && left.revision == right.revision
            && left.now == right.now
            && left.freeAt == right.freeAt
            && left.gathered == right.gathered
            && left.auraLevel == right.auraLevel
            && left.population == right.population
            && left.purchased == right.purchased
            && Same(left.activeCounts, right.activeCounts)
            && Same(left.grants, right.grants)
            && Same(left.rewards, right.rewards)
            && Same(left.receipts, right.receipts);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<long, string> Copy(Dictionary<long, string> source)
    {
        if (source == null)
            return null;

        return new Dictionary<long, string>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<long, string> left, Dictionary<long, string> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ManorGrant> Copy(List<ManorGrant> source)
    {
        if (source == null)
            return null;

        var copy = new List<ManorGrant>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ManorGrant> left, List<ManorGrant> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorGrant Copy(ManorGrant source)
    {
        if (source == null)
            return null;

        var copy = new ManorGrant
        {
            itemId = source.itemId,
            ratio = source.ratio,
            amount = source.amount,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorGrant left, ManorGrant right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.itemId == right.itemId
            && left.ratio == right.ratio
            && left.amount == right.amount;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<long> Copy(List<long> source)
    {
        if (source == null)
            return null;

        return new List<long>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<long> left, List<long> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(left[i] == right[i]))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ManorResult> Copy(List<ManorResult> source)
    {
        if (source == null)
            return null;

        var copy = new List<ManorResult>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ManorResult> left, List<ManorResult> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorResult Copy(ManorResult source)
    {
        if (source == null)
            return null;

        var copy = new ManorResult
        {
            owner = source.owner,
            attacker = source.attacker,
            winner = source.winner,
            resourceId = source.resourceId,
            helpTarget = source.helpTarget,
            time = source.time,
            defId = source.defId,
            itemId = source.itemId,
            initial = source.initial,
            loss = source.loss,
            bonus = source.bonus,
            amount = source.amount,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorResult left, ManorResult right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.owner == right.owner
            && left.attacker == right.attacker
            && left.winner == right.winner
            && left.resourceId == right.resourceId
            && left.helpTarget == right.helpTarget
            && left.time == right.time
            && left.defId == right.defId
            && left.itemId == right.itemId
            && left.initial == right.initial
            && left.loss == right.loss
            && left.bonus == right.bonus
            && left.amount == right.amount;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ManorRival> Copy(List<ManorRival> source)
    {
        if (source == null)
            return null;

        var copy = new List<ManorRival>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ManorRival> left, List<ManorRival> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorRival Copy(ManorRival source)
    {
        if (source == null)
            return null;

        var copy = new ManorRival
        {
            points = Copy(source.points),
            workers = Copy(source.workers),
            level = source.level,
            fatigue = source.fatigue,
            day = source.day,
            woodOutput = source.woodOutput,
            nextSpawn = source.nextSpawn,
            serial = source.serial,
            refreshCount = source.refreshCount,
            uid = source.uid,
            time = source.time,
            star = source.star,
            inventory = Copy(source.inventory),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorRival left, ManorRival right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.points, right.points)
            && Same(left.workers, right.workers)
            && left.level == right.level
            && left.fatigue == right.fatigue
            && left.day == right.day
            && left.woodOutput == right.woodOutput
            && left.nextSpawn == right.nextSpawn
            && left.serial == right.serial
            && left.refreshCount == right.refreshCount
            && left.uid == right.uid
            && left.time == right.time
            && left.star == right.star
            && Same(left.inventory, right.inventory);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ManorWorkerState> Copy(List<ManorWorkerState> source)
    {
        if (source == null)
            return null;

        var copy = new List<ManorWorkerState>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ManorWorkerState> left, List<ManorWorkerState> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorWorkerState Copy(ManorWorkerState source)
    {
        if (source == null)
            return null;

        var copy = new ManorWorkerState
        {
            id = source.id,
            defId = source.defId,
            level = source.level,
            talent = source.talent,
            power = source.power,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorWorkerState left, ManorWorkerState right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.defId == right.defId
            && left.level == right.level
            && left.talent == right.talent
            && left.power == right.power;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ManorPoint> Copy(List<ManorPoint> source)
    {
        if (source == null)
            return null;

        var copy = new List<ManorPoint>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ManorPoint> left, List<ManorPoint> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorPoint Copy(ManorPoint source)
    {
        if (source == null)
            return null;

        var copy = new ManorPoint
        {
            owner = source.owner,
            attacker = source.attacker,
            protectUntil = source.protectUntil,
            helpTarget = source.helpTarget,
            attackPower = source.attackPower,
            defendPower = source.defendPower,
            cards = source.cards,
            attackHelpers = source.attackHelpers,
            defendHelpers = source.defendHelpers,
            helpProtect = source.helpProtect,
            helpers = Copy(source.helpers),
            raiders = Copy(source.raiders),
            guards = Copy(source.guards),
            invitedAt = source.invitedAt,
            initial = source.initial,
            itemId = source.itemId,
            yieldRate = source.yieldRate,
            index = source.index,
            defId = source.defId,
            id = source.id,
            endTime = source.endTime,
            startTime = source.startTime,
            position = source.position,
            speed = source.speed,
            workers = Copy(source.workers),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorPoint left, ManorPoint right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.owner == right.owner
            && left.attacker == right.attacker
            && left.protectUntil == right.protectUntil
            && left.helpTarget == right.helpTarget
            && left.attackPower == right.attackPower
            && left.defendPower == right.defendPower
            && left.cards == right.cards
            && left.attackHelpers == right.attackHelpers
            && left.defendHelpers == right.defendHelpers
            && left.helpProtect == right.helpProtect
            && Same(left.helpers, right.helpers)
            && Same(left.raiders, right.raiders)
            && Same(left.guards, right.guards)
            && left.invitedAt == right.invitedAt
            && left.initial == right.initial
            && left.itemId == right.itemId
            && left.yieldRate == right.yieldRate
            && left.index == right.index
            && left.defId == right.defId
            && left.id == right.id
            && left.endTime == right.endTime
            && left.startTime == right.startTime
            && left.position == right.position
            && left.speed == right.speed
            && Same(left.workers, right.workers);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ManorHelper> Copy(List<ManorHelper> source)
    {
        if (source == null)
            return null;

        var copy = new List<ManorHelper>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ManorHelper> left, List<ManorHelper> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ManorHelper Copy(ManorHelper source)
    {
        if (source == null)
            return null;

        var copy = new ManorHelper
        {
            uid = source.uid,
            target = source.target,
            workerId = source.workerId,
            power = source.power,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ManorHelper left, ManorHelper right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.uid == right.uid
            && left.target == right.target
            && left.workerId == right.workerId
            && left.power == right.power;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static CampaignSave Copy(CampaignSave source)
    {
        if (source == null)
            return null;

        var copy = new CampaignSave
        {
            revision = source.revision,
            team = source.team,
            heroes = Copy(source.heroes),
            deadline = source.deadline,
            pending = source.pending,
            speedup = source.speedup,
            victories = Copy(source.victories),
            claimed = Copy(source.claimed),
            records = Copy(source.records),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(CampaignSave left, CampaignSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.revision == right.revision
            && left.team == right.team
            && Same(left.heroes, right.heroes)
            && left.deadline == right.deadline
            && left.pending == right.pending
            && left.speedup == right.speedup
            && Same(left.victories, right.victories)
            && Same(left.claimed, right.claimed)
            && Same(left.records, right.records);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<CampaignRecord> Copy(List<CampaignRecord> source)
    {
        if (source == null)
            return null;

        var copy = new List<CampaignRecord>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<CampaignRecord> left, List<CampaignRecord> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static CampaignRecord Copy(CampaignRecord source)
    {
        if (source == null)
            return null;

        var copy = new CampaignRecord
        {
            id = source.id,
            stageId = source.stageId,
            won = source.won,
            kills = source.kills,
        };

        copy.RetainArchive(source);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(CampaignRecord left, CampaignRecord right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.stageId == right.stageId
            && left.won == right.won
            && left.kills == right.kills
            && left.reportId == right.reportId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HashSet<int> Copy(HashSet<int> source)
    {
        if (source == null)
            return null;

        return new HashSet<int>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HashSet<int> left, HashSet<int> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        return left.SetEquals(right);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, string> Copy(Dictionary<int, string> source)
    {
        if (source == null)
            return null;

        return new Dictionary<int, string>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, string> left, Dictionary<int, string> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<long, TotemInstance> Copy(Dictionary<long, TotemInstance> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<long, TotemInstance>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<long, TotemInstance> left,
        Dictionary<long, TotemInstance> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static TotemInstance Copy(TotemInstance source)
    {
        if (source == null)
            return null;

        var copy = new TotemInstance
        {
            id = source.id,
            defId = source.defId,
            receipt = source.receipt,
            inStatue = source.inStatue,
            attrList = Copy(source.attrList),
            heroId = source.heroId,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(TotemInstance left, TotemInstance right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.defId == right.defId
            && left.receipt == right.receipt
            && left.inStatue == right.inStatue
            && Same(left.attrList, right.attrList)
            && left.heroId == right.heroId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<StatueAffix> Copy(List<StatueAffix> source)
    {
        if (source == null)
            return null;

        var copy = new List<StatueAffix>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<StatueAffix> left, List<StatueAffix> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static StatueAffix Copy(StatueAffix source)
    {
        if (source == null)
            return null;

        var copy = new StatueAffix
        {
            defId = source.defId,
            quality = source.quality,
            value = source.value,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(StatueAffix left, StatueAffix right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.defId == right.defId
            && left.quality == right.quality
            && left.value == right.value;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static TowerSave Copy(TowerSave source)
    {
        if (source == null)
            return null;

        var copy = new TowerSave
        {
            revision = source.revision,
            clearedId = source.clearedId,
            currentId = source.currentId,
            purchased = source.purchased,
            day = source.day,
            nextRefresh = source.nextRefresh,
            team = Copy(source.team),
            speedup = source.speedup,
            pending = Copy(source.pending),
            won = source.won,
            rewards = Copy(source.rewards),
            victories = Copy(source.victories),
            activeCounts = Copy(source.activeCounts),
            sweeps = source.sweeps,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(TowerSave left, TowerSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.revision == right.revision
            && left.clearedId == right.clearedId
            && left.currentId == right.currentId
            && left.purchased == right.purchased
            && left.day == right.day
            && left.nextRefresh == right.nextRefresh
            && Same(left.team, right.team)
            && left.speedup == right.speedup
            && Same(left.pending, right.pending)
            && left.won == right.won
            && Same(left.rewards, right.rewards)
            && Same(left.victories, right.victories)
            && Same(left.activeCounts, right.activeCounts)
            && left.sweeps == right.sweeps;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static SevenDaySignSave Copy(SevenDaySignSave source)
    {
        if (source == null)
            return null;

        var copy = new SevenDaySignSave
        {
            lastLogin = source.lastLogin,
            day = source.day,
            popupDay = source.popupDay,
            receipts = Copy(source.receipts),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(SevenDaySignSave left, SevenDaySignSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.lastLogin == right.lastLogin
            && left.day == right.day
            && left.popupDay == right.popupDay
            && Same(left.receipts, right.receipts);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, SevenDaySignReward> Copy(Dictionary<int, SevenDaySignReward> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, SevenDaySignReward>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, SevenDaySignReward> left,
        Dictionary<int, SevenDaySignReward> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static SevenDaySignReward Copy(SevenDaySignReward source)
    {
        if (source == null)
            return null;

        var copy = new SevenDaySignReward
        {
            needDay = source.needDay,
            status = source.status,
            itemId = source.itemId,
            itemNum = source.itemNum,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(SevenDaySignReward left, SevenDaySignReward right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.needDay == right.needDay
            && left.status == right.status
            && left.itemId == right.itemId
            && left.itemNum == right.itemNum;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static RelicDrawSave Copy(RelicDrawSave source)
    {
        if (source == null)
            return null;

        var copy = new RelicDrawSave
        {
            deferredUnlock = source.deferredUnlock,
            skipMovie = source.skipMovie,
            progressRevision = source.progressRevision,
            lastResetUtc = source.lastResetUtc,
            revision = source.revision,
            totalDraws = source.totalDraws,
            lastDay = source.lastDay,
            freeDay = source.freeDay,
            owned = Copy(source.owned),
            pending = Copy(source.pending),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(RelicDrawSave left, RelicDrawSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.deferredUnlock == right.deferredUnlock
            && left.skipMovie == right.skipMovie
            && left.progressRevision == right.progressRevision
            && left.lastResetUtc == right.lastResetUtc
            && left.revision == right.revision
            && left.totalDraws == right.totalDraws
            && left.lastDay == right.lastDay
            && left.freeDay == right.freeDay
            && Same(left.owned, right.owned)
            && Same(left.pending, right.pending);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static RelicDrawReceipt Copy(RelicDrawReceipt source)
    {
        if (source == null)
            return null;

        var copy = new RelicDrawReceipt
        {
            poolId = source.poolId,
            cost = source.cost,
            results = Copy(source.results),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(RelicDrawReceipt left, RelicDrawReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.poolId == right.poolId
            && left.cost == right.cost
            && Same(left.results, right.results);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<RelicDrawResult> Copy(List<RelicDrawResult> source)
    {
        if (source == null)
            return null;

        var copy = new List<RelicDrawResult>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<RelicDrawResult> left, List<RelicDrawResult> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static RelicDrawResult Copy(RelicDrawResult source)
    {
        if (source == null)
            return null;

        var copy = new RelicDrawResult
        {
            relicId = source.relicId,
            itemId = source.itemId,
            amount = source.amount,
            duplicateId = source.duplicateId,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(RelicDrawResult left, RelicDrawResult right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.relicId == right.relicId
            && left.itemId == right.itemId
            && left.amount == right.amount
            && left.duplicateId == right.duplicateId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, OwnedRelic> Copy(Dictionary<int, OwnedRelic> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, OwnedRelic>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, OwnedRelic> left, Dictionary<int, OwnedRelic> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static OwnedRelic Copy(OwnedRelic source)
    {
        if (source == null)
            return null;

        var copy = new OwnedRelic
        {
            isNew = source.isNew,
            quality = source.quality,
            level = source.level,
            star = source.star,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(OwnedRelic left, OwnedRelic right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.isNew == right.isNew
            && left.quality == right.quality
            && left.level == right.level
            && left.star == right.star;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static GrowthTrialSave Copy(GrowthTrialSave source)
    {
        if (source == null)
            return null;

        var copy = new GrowthTrialSave
        {
            period = source.period,
            lastLogin = source.lastLogin,
            counts = Copy(source.counts),
            reached = Copy(source.reached),
            tasks = Copy(source.tasks),
            normal = Copy(source.normal),
            extra = Copy(source.extra),
            pendingTasks = Copy(source.pendingTasks),
            pendingBoxes = Copy(source.pendingBoxes),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(GrowthTrialSave left, GrowthTrialSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.period == right.period
            && left.lastLogin == right.lastLogin
            && Same(left.counts, right.counts)
            && Same(left.reached, right.reached)
            && Same(left.tasks, right.tasks)
            && Same(left.normal, right.normal)
            && Same(left.extra, right.extra)
            && Same(left.pendingTasks, right.pendingTasks)
            && Same(left.pendingBoxes, right.pendingBoxes);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, Dictionary<int, long>> Copy(Dictionary<int, Dictionary<int, long>> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, Dictionary<int, long>>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, Dictionary<int, long>> left,
        Dictionary<int, Dictionary<int, long>> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<ETaskConditionType, long> Copy(Dictionary<ETaskConditionType, long> source)
    {
        if (source == null)
            return null;

        return new Dictionary<ETaskConditionType, long>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<ETaskConditionType, long> left,
        Dictionary<ETaskConditionType, long> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static DailyTaskSave Copy(DailyTaskSave source)
    {
        if (source == null)
            return null;

        var copy = new DailyTaskSave
        {
            day = source.day,
            poolId = source.poolId,
            progress = Copy(source.progress),
            tasks = Copy(source.tasks),
            stages = Copy(source.stages),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(DailyTaskSave left, DailyTaskSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.day == right.day
            && left.poolId == right.poolId
            && Same(left.progress, right.progress)
            && Same(left.tasks, right.tasks)
            && Same(left.stages, right.stages);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ShopTradeReceipt> Copy(List<ShopTradeReceipt> source)
    {
        if (source == null)
            return null;

        return new List<ShopTradeReceipt>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ShopTradeReceipt> left, List<ShopTradeReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(left[i] == right[i]))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ShopLedgerSave Copy(ShopLedgerSave source)
    {
        if (source == null)
            return null;

        var copy = new ShopLedgerSave
        {
            originTicks = source.originTicks,
            quotaCycle = source.quotaCycle,
            marketTicks = source.marketTicks,
            generation = source.generation,
            dayTicks = source.dayTicks,
            marketUsage = Copy(source.marketUsage),
            goldUsage = Copy(source.goldUsage),
            receipts = Copy(source.receipts),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ShopLedgerSave left, ShopLedgerSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.originTicks == right.originTicks
            && left.quotaCycle == right.quotaCycle
            && left.marketTicks == right.marketTicks
            && left.generation == right.generation
            && left.dayTicks == right.dayTicks
            && Same(left.marketUsage, right.marketUsage)
            && Same(left.goldUsage, right.goldUsage)
            && Same(left.receipts, right.receipts);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HashSet<string> Copy(HashSet<string> source)
    {
        if (source == null)
            return null;

        return new HashSet<string>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HashSet<string> left, HashSet<string> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        return left.SetEquals(right);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, HashSet<string>> Copy(Dictionary<int, HashSet<string>> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, HashSet<string>>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, HashSet<string>> left,
        Dictionary<int, HashSet<string>> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static BlacksmithSave Copy(BlacksmithSave source)
    {
        if (source == null)
            return null;

        var copy = new BlacksmithSave
        {
            nextId = source.nextId,
            shelf = Copy(source.shelf),
            equipped = Copy(source.equipped),
            armor = Copy(source.armor),
            rings = Copy(source.rings),
            randomState = source.randomState,
            listings = Copy(source.listings),
            income = Copy(source.income),
            forged = Copy(source.forged),
            sold = Copy(source.sold),
            revenue = source.revenue,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(BlacksmithSave left, BlacksmithSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.nextId == right.nextId
            && Same(left.shelf, right.shelf)
            && Same(left.equipped, right.equipped)
            && Same(left.armor, right.armor)
            && Same(left.rings, right.rings)
            && left.randomState == right.randomState
            && Same(left.listings, right.listings)
            && Same(left.income, right.income)
            && Same(left.forged, right.forged)
            && Same(left.sold, right.sold)
            && left.revenue == right.revenue;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<EquipmentListing> Copy(List<EquipmentListing> source)
    {
        if (source == null)
            return null;

        var copy = new List<EquipmentListing>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<EquipmentListing> left, List<EquipmentListing> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static EquipmentListing Copy(EquipmentListing source)
    {
        if (source == null)
            return null;

        var copy = new EquipmentListing
        {
            item = Copy(source.item),
            seller = source.seller,
            price = source.price,
            expires = source.expires,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(EquipmentListing left, EquipmentListing right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.item, right.item)
            && left.seller == right.seller
            && left.price == right.price
            && left.expires == right.expires;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, BlacksmithEquipment> Copy(Dictionary<int, BlacksmithEquipment> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, BlacksmithEquipment>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, BlacksmithEquipment> left,
        Dictionary<int, BlacksmithEquipment> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<BlacksmithEquipment> Copy(List<BlacksmithEquipment> source)
    {
        if (source == null)
            return null;

        var copy = new List<BlacksmithEquipment>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<BlacksmithEquipment> left, List<BlacksmithEquipment> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreSave Copy(ExploreSave source)
    {
        if (source == null)
            return null;

        var copy = new ExploreSave
        {
            currentAreaId = source.currentAreaId,
            createdDayTicks = source.createdDayTicks,
            unlockedAreas = Copy(source.unlockedAreas),
            viewedAreas = Copy(source.viewedAreas),
            areaSelections = Copy(source.areaSelections),
            eventReceipts = Copy(source.eventReceipts),
            areaLevels = Copy(source.areaLevels),
            horn = Copy(source.horn),
            randomEvents = Copy(source.randomEvents),
            search = Copy(source.search),
            dispatches = Copy(source.dispatches),
            journeyId = source.journeyId,
            phase = source.phase,
            endTicks = source.endTicks,
            counts = Copy(source.counts),
            completed = Copy(source.completed),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreSave left, ExploreSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.currentAreaId == right.currentAreaId
            && left.createdDayTicks == right.createdDayTicks
            && Same(left.unlockedAreas, right.unlockedAreas)
            && Same(left.viewedAreas, right.viewedAreas)
            && Same(left.areaSelections, right.areaSelections)
            && Same(left.eventReceipts, right.eventReceipts)
            && Same(left.areaLevels, right.areaLevels)
            && Same(left.horn, right.horn)
            && Same(left.randomEvents, right.randomEvents)
            && Same(left.search, right.search)
            && Same(left.dispatches, right.dispatches)
            && left.journeyId == right.journeyId
            && left.phase == right.phase
            && left.endTicks == right.endTicks
            && Same(left.counts, right.counts)
            && Same(left.completed, right.completed);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, ExploreDispatchSave> Copy(Dictionary<int, ExploreDispatchSave> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, ExploreDispatchSave>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, ExploreDispatchSave> left,
        Dictionary<int, ExploreDispatchSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreDispatchSave Copy(ExploreDispatchSave source)
    {
        if (source == null)
            return null;

        var copy = new ExploreDispatchSave
        {
            hunting = Copy(source.hunting),
            heroId = source.heroId,
            dispatchId = source.dispatchId,
            areaId = source.areaId,
            phase = source.phase,
            stamina = source.stamina,
            staminaCapacity = source.staminaCapacity,
            eventId = source.eventId,
            eventState = source.eventState,
            pendingStamina = source.pendingStamina,
            seed = source.seed,
            sequence = source.sequence,
            startedTicks = source.startedTicks,
            endTicks = source.endTicks,
            startX = source.startX,
            startY = source.startY,
            controlX = source.controlX,
            controlY = source.controlY,
            targetX = source.targetX,
            targetY = source.targetY,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreDispatchSave left, ExploreDispatchSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.hunting == right.hunting
            && left.heroId == right.heroId
            && left.dispatchId == right.dispatchId
            && left.areaId == right.areaId
            && left.phase == right.phase
            && left.stamina == right.stamina
            && left.staminaCapacity == right.staminaCapacity
            && left.eventId == right.eventId
            && left.eventState == right.eventState
            && left.pendingStamina == right.pendingStamina
            && left.seed == right.seed
            && left.sequence == right.sequence
            && left.startedTicks == right.startedTicks
            && left.endTicks == right.endTicks
            && left.startX == right.startX
            && left.startY == right.startY
            && left.controlX == right.controlX
            && left.controlY == right.controlY
            && left.targetX == right.targetX
            && left.targetY == right.targetY;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreHuntingSave Copy(ExploreHuntingSave source)
    {
        if (source == null)
            return null;

        var copy = new ExploreHuntingSave
        {
            receiptId = source.receiptId,
            eventId = source.eventId,
            monsterId = source.monsterId,
            heroId = source.heroId,
            experienceVersion = source.experienceVersion,
            experience = source.experience,
            healthBefore = source.healthBefore,
            maxHealth = source.maxHealth,
            healthAfter = source.healthAfter,
            healthInput = source.healthInput,
            healthOutput = source.healthOutput,
            attributes = Copy(source.attributes),
            rule = FightConfigCopy.Row(source.rule),
            heroModel = FightConfigCopy.Row(source.heroModel),
            monsterModel = FightConfigCopy.Row(source.monsterModel),
            report = Copy(source.report),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreHuntingSave left, ExploreHuntingSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.receiptId == right.receiptId
            && left.eventId == right.eventId
            && left.monsterId == right.monsterId
            && left.heroId == right.heroId
            && left.experienceVersion == right.experienceVersion
            && left.experience == right.experience
            && left.healthBefore == right.healthBefore
            && left.maxHealth == right.maxHealth
            && left.healthAfter == right.healthAfter
            && left.healthInput == right.healthInput
            && left.healthOutput == right.healthOutput
            && Same(left.attributes, right.attributes)
            && left.rule == right.rule
            && left.heroModel == right.heroModel
            && left.monsterModel == right.monsterModel
            && Same(left.report, right.report);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreSearchSave Copy(ExploreSearchSave source)
    {
        if (source == null)
            return null;

        var copy = new ExploreSearchSave
        {
            firstDiscoveryChecked = source.firstDiscoveryChecked,
            lastRefreshTicks = source.lastRefreshTicks,
            nextRefreshTicks = source.nextRefreshTicks,
            purchases = Copy(source.purchases),
            retired = Copy(source.retired),
            automatic = Copy(source.automatic),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreSearchSave left, ExploreSearchSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.firstDiscoveryChecked == right.firstDiscoveryChecked
            && left.lastRefreshTicks == right.lastRefreshTicks
            && left.nextRefreshTicks == right.nextRefreshTicks
            && Same(left.purchases, right.purchases)
            && Same(left.retired, right.retired)
            && Same(left.automatic, right.automatic);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, ExploreSearchReceipt> Copy(Dictionary<int, ExploreSearchReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, ExploreSearchReceipt>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, ExploreSearchReceipt> left,
        Dictionary<int, ExploreSearchReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreSearchReceipt Copy(ExploreSearchReceipt source)
    {
        if (source == null)
            return null;

        var copy = new ExploreSearchReceipt
        {
            areaId = source.areaId,
            createdTicks = source.createdTicks,
            ticketId = source.ticketId,
            amount = source.amount,
            discoveries = Copy(source.discoveries),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreSearchReceipt left, ExploreSearchReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.areaId == right.areaId
            && left.createdTicks == right.createdTicks
            && left.ticketId == right.ticketId
            && left.amount == right.amount
            && Same(left.discoveries, right.discoveries);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ExploreRandomEventSave> Copy(List<ExploreRandomEventSave> source)
    {
        if (source == null)
            return null;

        var copy = new List<ExploreRandomEventSave>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ExploreRandomEventSave> left, List<ExploreRandomEventSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreRandomEventSave Copy(ExploreRandomEventSave source)
    {
        if (source == null)
            return null;

        var copy = new ExploreRandomEventSave
        {
            expiresTicks = source.expiresTicks,
            eventId = source.eventId,
            defId = source.defId,
            areaId = source.areaId,
            discoveryLevelId = source.discoveryLevelId,
            x = source.x,
            y = source.y,
            status = source.status,
            attemptId = source.attemptId,
            assemblies = Copy(source.assemblies),
            victories = source.victories,
            reportId = source.reportId,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreRandomEventSave left, ExploreRandomEventSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.expiresTicks == right.expiresTicks
            && left.eventId == right.eventId
            && left.defId == right.defId
            && left.areaId == right.areaId
            && left.discoveryLevelId == right.discoveryLevelId
            && left.x == right.x
            && left.y == right.y
            && left.status == right.status
            && left.attemptId == right.attemptId
            && Same(left.assemblies, right.assemblies)
            && left.victories == right.victories
            && left.reportId == right.reportId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, ExploreRandomEventSave> Copy(Dictionary<string, ExploreRandomEventSave> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, ExploreRandomEventSave>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, ExploreRandomEventSave> left,
        Dictionary<string, ExploreRandomEventSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, ExploreSearchReceipt> Copy(Dictionary<string, ExploreSearchReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, ExploreSearchReceipt>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, ExploreSearchReceipt> left,
        Dictionary<string, ExploreSearchReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ExploreHornSave Copy(ExploreHornSave source)
    {
        if (source == null)
            return null;

        var copy = new ExploreHornSave
        {
            nextRefreshTicks = source.nextRefreshTicks,
            dayKey = source.dayKey,
            purchased = source.purchased,
            purchases = Copy(source.purchases),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ExploreHornSave left, ExploreHornSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.nextRefreshTicks == right.nextRefreshTicks
            && left.dayKey == right.dayKey
            && left.purchased == right.purchased
            && Same(left.purchases, right.purchases);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static BattleDeploymentSave Copy(BattleDeploymentSave source)
    {
        if (source == null)
            return null;

        var copy = new BattleDeploymentSave
        {
            version = source.version,
            slots = Copy(source.slots),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(BattleDeploymentSave left, BattleDeploymentSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.version == right.version
            && Same(left.slots, right.slots);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<BattleDeploymentSlot> Copy(List<BattleDeploymentSlot> source)
    {
        if (source == null)
            return null;

        var copy = new List<BattleDeploymentSlot>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<BattleDeploymentSlot> left, List<BattleDeploymentSlot> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static BattleDeploymentSlot Copy(BattleDeploymentSlot source)
    {
        if (source == null)
            return null;

        var copy = new BattleDeploymentSlot
        {
            ownedHeroId = source.ownedHeroId,
            lane = source.lane,
            slot = source.slot,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(BattleDeploymentSlot left, BattleDeploymentSlot right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.ownedHeroId == right.ownedHeroId
            && left.lane == right.lane
            && left.slot == right.slot;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static RecruitSave Copy(RecruitSave source)
    {
        if (source == null)
            return null;

        var copy = new RecruitSave
        {
            pendingRewards = Copy(source.pendingRewards),
            completed = Copy(source.completed),
            heroes = Copy(source.heroes),
            health = Copy(source.health),
            pendingHorn = source.pendingHorn,
            regularCount = source.regularCount,
            pendingCall = source.pendingCall,
            callReceipts = Copy(source.callReceipts),
            pendingCallReceipt = source.pendingCallReceipt,
            pendingCallNewHero = source.pendingCallNewHero,
            pendingCallFragments = source.pendingCallFragments,
            pendingCallRuleVersion = source.pendingCallRuleVersion,
            randomState = source.randomState,
            randomInitialized = source.randomInitialized,
            callLevel = source.callLevel,
            callExp = source.callExp,
            callMultiplier = source.callMultiplier,
            callCandidates = Copy(source.callCandidates),
            callDrawn = Copy(source.callDrawn),
            callPoolSequence = source.callPoolSequence,
            callExpiresAt = source.callExpiresAt,
            callDay = source.callDay,
            callAbandonWarningDay = source.callAbandonWarningDay,
            callFreeRefreshes = source.callFreeRefreshes,
            callAutomaticRefreshes = source.callAutomaticRefreshes,
            callResults = Copy(source.callResults),
            refreshReceipts = Copy(source.refreshReceipts),
            pendingCallCandidates = Copy(source.pendingCallCandidates),
            pendingCallMultiplier = source.pendingCallMultiplier,
            pendingCallLevelBefore = source.pendingCallLevelBefore,
            pendingCallLevelAfter = source.pendingCallLevelAfter,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(RecruitSave left, RecruitSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.pendingRewards, right.pendingRewards)
            && Same(left.completed, right.completed)
            && Same(left.heroes, right.heroes)
            && Same(left.health, right.health)
            && left.pendingHorn == right.pendingHorn
            && left.regularCount == right.regularCount
            && left.pendingCall == right.pendingCall
            && Same(left.callReceipts, right.callReceipts)
            && left.pendingCallReceipt == right.pendingCallReceipt
            && left.pendingCallNewHero == right.pendingCallNewHero
            && left.pendingCallFragments == right.pendingCallFragments
            && left.pendingCallRuleVersion == right.pendingCallRuleVersion
            && left.randomState == right.randomState
            && left.randomInitialized == right.randomInitialized
            && left.callLevel == right.callLevel
            && left.callExp == right.callExp
            && left.callMultiplier == right.callMultiplier
            && Same(left.callCandidates, right.callCandidates)
            && Same(left.callDrawn, right.callDrawn)
            && left.callPoolSequence == right.callPoolSequence
            && left.callExpiresAt == right.callExpiresAt
            && left.callDay == right.callDay
            && left.callAbandonWarningDay == right.callAbandonWarningDay
            && left.callFreeRefreshes == right.callFreeRefreshes
            && left.callAutomaticRefreshes == right.callAutomaticRefreshes
            && Same(left.callResults, right.callResults)
            && Same(left.refreshReceipts, right.refreshReceipts)
            && Same(left.pendingCallCandidates, right.pendingCallCandidates)
            && left.pendingCallMultiplier == right.pendingCallMultiplier
            && left.pendingCallLevelBefore == right.pendingCallLevelBefore
            && left.pendingCallLevelAfter == right.pendingCallLevelAfter;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, RecruitRefreshReceipt> Copy(Dictionary<string, RecruitRefreshReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, RecruitRefreshReceipt>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, RecruitRefreshReceipt> left,
        Dictionary<string, RecruitRefreshReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static RecruitRefreshReceipt Copy(RecruitRefreshReceipt source)
    {
        if (source == null)
            return null;

        var copy = new RecruitRefreshReceipt
        {
            kind = source.kind,
            poolSequence = source.poolSequence,
            time = source.time,
            day = source.day,
            costItemId = source.costItemId,
            costCount = source.costCount,
            candidates = Copy(source.candidates),
            randomBefore = source.randomBefore,
            randomAfter = source.randomAfter,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(RecruitRefreshReceipt left, RecruitRefreshReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.kind == right.kind
            && left.poolSequence == right.poolSequence
            && left.time == right.time
            && left.day == right.day
            && left.costItemId == right.costItemId
            && left.costCount == right.costCount
            && Same(left.candidates, right.candidates)
            && left.randomBefore == right.randomBefore
            && left.randomAfter == right.randomAfter;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, RecruitCallReceipt> Copy(Dictionary<string, RecruitCallReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, RecruitCallReceipt>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, RecruitCallReceipt> left,
        Dictionary<string, RecruitCallReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static RecruitCallReceipt Copy(RecruitCallReceipt source)
    {
        if (source == null)
            return null;

        var copy = new RecruitCallReceipt
        {
            poolSequence = source.poolSequence,
            heroId = source.heroId,
            multiplier = source.multiplier,
            newHero = source.newHero,
            fragments = source.fragments,
            costItemId = source.costItemId,
            costCount = source.costCount,
            levelBefore = source.levelBefore,
            levelAfter = source.levelAfter,
            expAdded = source.expAdded,
            candidates = Copy(source.candidates),
            randomBefore = source.randomBefore,
            randomAfter = source.randomAfter,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(RecruitCallReceipt left, RecruitCallReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.poolSequence == right.poolSequence
            && left.heroId == right.heroId
            && left.multiplier == right.multiplier
            && left.newHero == right.newHero
            && left.fragments == right.fragments
            && left.costItemId == right.costItemId
            && left.costCount == right.costCount
            && left.levelBefore == right.levelBefore
            && left.levelAfter == right.levelAfter
            && left.expAdded == right.expAdded
            && Same(left.candidates, right.candidates)
            && left.randomBefore == right.randomBefore
            && left.randomAfter == right.randomAfter;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<HeroRewardReceipt> Copy(List<HeroRewardReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new List<HeroRewardReceipt>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<HeroRewardReceipt> left, List<HeroRewardReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HeroRewardReceipt Copy(HeroRewardReceipt source)
    {
        if (source == null)
            return null;

        var copy = new HeroRewardReceipt
        {
            taskId = source.taskId,
            itemId = source.itemId,
            heroId = source.heroId,
            newHero = source.newHero,
            fragments = source.fragments,
            callReceipt = source.callReceipt,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HeroRewardReceipt left, HeroRewardReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.taskId == right.taskId
            && left.itemId == right.itemId
            && left.heroId == right.heroId
            && left.newHero == right.newHero
            && left.fragments == right.fragments
            && left.callReceipt == right.callReceipt;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeTaxSave Copy(HomeTaxSave source)
    {
        if (source == null)
            return null;

        var copy = new HomeTaxSave
        {
            balance = source.balance,
            collections = source.collections,
            entries = Copy(source.entries),
            collectionReceipts = Copy(source.collectionReceipts),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeTaxSave left, HomeTaxSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.balance == right.balance
            && left.collections == right.collections
            && Same(left.entries, right.entries)
            && Same(left.collectionReceipts, right.collectionReceipts);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, long> Copy(Dictionary<string, long> source)
    {
        if (source == null)
            return null;

        return new Dictionary<string, long>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, long> left, Dictionary<string, long> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, HomeHeroTaxSave> Copy(Dictionary<string, HomeHeroTaxSave> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, HomeHeroTaxSave>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, HomeHeroTaxSave> left,
        Dictionary<string, HomeHeroTaxSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeHeroTaxSave Copy(HomeHeroTaxSave source)
    {
        if (source == null)
            return null;

        var copy = new HomeHeroTaxSave
        {
            receiptId = source.receiptId,
            eventId = source.eventId,
            attemptId = source.attemptId,
            heroId = source.heroId,
            lane = source.lane,
            slot = source.slot,
            gross = source.gross,
            net = source.net,
            tax = source.tax,
            materials = Copy(source.materials),
            submittedUtcTicks = source.submittedUtcTicks,
            submitted = source.submitted,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeHeroTaxSave left, HomeHeroTaxSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.receiptId == right.receiptId
            && left.eventId == right.eventId
            && left.attemptId == right.attemptId
            && left.heroId == right.heroId
            && left.lane == right.lane
            && left.slot == right.slot
            && left.gross == right.gross
            && left.net == right.net
            && left.tax == right.tax
            && Same(left.materials, right.materials)
            && left.submittedUtcTicks == right.submittedUtcTicks
            && left.submitted == right.submitted;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static IdleProductionSave Copy(IdleProductionSave source)
    {
        if (source == null)
            return null;

        var copy = new IdleProductionSave
        {
            stageId = source.stageId,
            throughMs = source.throughMs,
            elapsedMs = source.elapsedMs,
            pending = source.pending,
            remainder = source.remainder,
            receipts = Copy(source.receipts),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(IdleProductionSave left, IdleProductionSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.stageId == right.stageId
            && left.throughMs == right.throughMs
            && left.elapsedMs == right.elapsedMs
            && left.pending == right.pending
            && left.remainder == right.remainder
            && Same(left.receipts, right.receipts);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static InnSave Copy(InnSave source)
    {
        if (source == null)
            return null;

        var copy = new InnSave
        {
            visits = Copy(source.visits),
            crafts = Copy(source.crafts),
            mealReceipts = Copy(source.mealReceipts),
            collectionReceipts = Copy(source.collectionReceipts),
            automatic = source.automatic,
            workId = source.workId,
            workProductId = source.workProductId,
            workEndTicks = source.workEndTicks,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(InnSave left, InnSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.visits, right.visits)
            && Same(left.crafts, right.crafts)
            && Same(left.mealReceipts, right.mealReceipts)
            && Same(left.collectionReceipts, right.collectionReceipts)
            && left.automatic == right.automatic
            && left.workId == right.workId
            && left.workProductId == right.workProductId
            && left.workEndTicks == right.workEndTicks;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, InnVisitSave> Copy(Dictionary<int, InnVisitSave> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, InnVisitSave>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, InnVisitSave> left, Dictionary<int, InnVisitSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static InnVisitSave Copy(InnVisitSave source)
    {
        if (source == null)
            return null;

        var copy = new InnVisitSave
        {
            visitId = source.visitId,
            heroId = source.heroId,
            phase = source.phase,
            waitReason = source.waitReason,
            startTicks = source.startTicks,
            endTicks = source.endTicks,
            productId = source.productId,
            paidGold = source.paidGold,
            recoveryPercent = source.recoveryPercent,
            recoveredPower = source.recoveredPower,
            powerCapacity = source.powerCapacity,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(InnVisitSave left, InnVisitSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.visitId == right.visitId
            && left.heroId == right.heroId
            && left.phase == right.phase
            && left.waitReason == right.waitReason
            && left.startTicks == right.startTicks
            && left.endTicks == right.endTicks
            && left.productId == right.productId
            && left.paidGold == right.paidGold
            && left.recoveryPercent == right.recoveryPercent
            && left.recoveredPower == right.recoveredPower
            && left.powerCapacity == right.powerCapacity;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HospitalSave Copy(HospitalSave source)
    {
        if (source == null)
            return null;

        var copy = new HospitalSave
        {
            visits = Copy(source.visits),
            crafts = Copy(source.crafts),
            treatmentReceipts = Copy(source.treatmentReceipts),
            collectionReceipts = Copy(source.collectionReceipts),
            treatments = source.treatments,
            automatic = source.automatic,
            workId = source.workId,
            workProductId = source.workProductId,
            workEndTicks = source.workEndTicks,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HospitalSave left, HospitalSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.visits, right.visits)
            && Same(left.crafts, right.crafts)
            && Same(left.treatmentReceipts, right.treatmentReceipts)
            && Same(left.collectionReceipts, right.collectionReceipts)
            && left.treatments == right.treatments
            && left.automatic == right.automatic
            && left.workId == right.workId
            && left.workProductId == right.workProductId
            && left.workEndTicks == right.workEndTicks;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, HospitalVisitSave> Copy(Dictionary<int, HospitalVisitSave> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, HospitalVisitSave>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, HospitalVisitSave> left,
        Dictionary<int, HospitalVisitSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HospitalVisitSave Copy(HospitalVisitSave source)
    {
        if (source == null)
            return null;

        var copy = new HospitalVisitSave
        {
            visitId = source.visitId,
            heroId = source.heroId,
            phase = source.phase,
            waitReason = source.waitReason,
            startTicks = source.startTicks,
            endTicks = source.endTicks,
            productId = source.productId,
            paidGold = source.paidGold,
            recoveryPercent = source.recoveryPercent,
            recoveredHealth = source.recoveredHealth,
            recoveredHealthUnit = source.recoveredHealthUnit,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HospitalVisitSave left, HospitalVisitSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.visitId == right.visitId
            && left.heroId == right.heroId
            && left.phase == right.phase
            && left.waitReason == right.waitReason
            && left.startTicks == right.startTicks
            && left.endTicks == right.endTicks
            && left.productId == right.productId
            && left.paidGold == right.paidGold
            && left.recoveryPercent == right.recoveryPercent
            && left.recoveredHealth == right.recoveredHealth
            && left.recoveredHealthUnit == right.recoveredHealthUnit;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static GraveyardSave Copy(GraveyardSave source)
    {
        if (source == null)
            return null;

        var copy = new GraveyardSave
        {
            visits = Copy(source.visits),
            receipts = Copy(source.receipts),
            nextOrder = source.nextOrder,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(GraveyardSave left, GraveyardSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return Same(left.visits, right.visits)
            && Same(left.receipts, right.receipts)
            && left.nextOrder == right.nextOrder;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, GraveyardVisitSave> Copy(Dictionary<int, GraveyardVisitSave> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, GraveyardVisitSave>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, GraveyardVisitSave> left,
        Dictionary<int, GraveyardVisitSave> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static GraveyardVisitSave Copy(GraveyardVisitSave source)
    {
        if (source == null)
            return null;

        var copy = new GraveyardVisitSave
        {
            visitId = source.visitId,
            heroId = source.heroId,
            phase = source.phase,
            order = source.order,
            startTicks = source.startTicks,
            endTicks = source.endTicks,
            recoveryPercent = source.recoveryPercent,
            restoredHealth = source.restoredHealth,
            paidGold = source.paidGold,
            completedTicks = source.completedTicks,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(GraveyardVisitSave left, GraveyardVisitSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.visitId == right.visitId
            && left.heroId == right.heroId
            && left.phase == right.phase
            && left.order == right.order
            && left.startTicks == right.startTicks
            && left.endTicks == right.endTicks
            && left.recoveryPercent == right.recoveryPercent
            && left.restoredHealth == right.restoredHealth
            && left.paidGold == right.paidGold
            && left.completedTicks == right.completedTicks;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, HeroExperienceReceipt> Copy(Dictionary<string, HeroExperienceReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, HeroExperienceReceipt>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, HeroExperienceReceipt> left,
        Dictionary<string, HeroExperienceReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HeroExperienceReceipt Copy(HeroExperienceReceipt source)
    {
        if (source == null)
            return null;

        var copy = new HeroExperienceReceipt
        {
            heroId = source.heroId,
            amount = source.amount,
            credited = source.credited,
            previousLevel = source.previousLevel,
            level = source.level,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HeroExperienceReceipt left, HeroExperienceReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.heroId == right.heroId
            && left.amount == right.amount
            && left.credited == right.credited
            && left.previousLevel == right.previousLevel
            && left.level == right.level;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, HeroReceipt> Copy(Dictionary<string, HeroReceipt> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<string, HeroReceipt>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, HeroReceipt> left,
        Dictionary<string, HeroReceipt> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HeroReceipt Copy(HeroReceipt source)
    {
        if (source == null)
            return null;

        var copy = new HeroReceipt
        {
            star = source.star,
            dedicated = source.dedicated,
            general = source.general,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HeroReceipt left, HeroReceipt right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.star == right.star
            && left.dedicated == right.dedicated
            && left.general == right.general;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, HeroProgress> Copy(Dictionary<int, HeroProgress> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, HeroProgress>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, HeroProgress> left, Dictionary<int, HeroProgress> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HeroProgress Copy(HeroProgress source)
    {
        if (source == null)
            return null;

        var copy = new HeroProgress
        {
            star = source.star,
            level = source.level,
            exp = source.exp,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HeroProgress left, HeroProgress right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.star == right.star
            && left.level == right.level
            && left.exp == right.exp;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ArenaSave Copy(ArenaSave source)
    {
        if (source == null)
            return null;

        var copy = new ArenaSave
        {
            revision = source.revision,
            day = source.day,
            points = source.points,
            rank = source.rank,
            bestRank = source.bestRank,
            purchased = source.purchased,
            exchanged = Copy(source.exchanged),
            defense = Copy(source.defense),
            attack = Copy(source.attack),
            opponents = Copy(source.opponents),
            records = Copy(source.records),
            pending = source.pending,
            speedup = source.speedup,
            participation = source.participation,
            activeCounts = Copy(source.activeCounts),
            periods = Copy(source.periods),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ArenaSave left, ArenaSave right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.revision == right.revision
            && left.day == right.day
            && left.points == right.points
            && left.rank == right.rank
            && left.bestRank == right.bestRank
            && left.purchased == right.purchased
            && Same(left.exchanged, right.exchanged)
            && Same(left.defense, right.defense)
            && Same(left.attack, right.attack)
            && Same(left.opponents, right.opponents)
            && Same(left.records, right.records)
            && left.pending == right.pending
            && left.speedup == right.speedup
            && left.participation == right.participation
            && Same(left.activeCounts, right.activeCounts)
            && Same(left.periods, right.periods);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static List<ArenaRecord> Copy(List<ArenaRecord> source)
    {
        if (source == null)
            return null;

        var copy = new List<ArenaRecord>(source.Count);
        for (int i = 0; i < source.Count; i++)
            copy.Add(Copy(source[i]));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(List<ArenaRecord> left, List<ArenaRecord> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static ArenaRecord Copy(ArenaRecord source)
    {
        if (source == null)
            return null;

        var copy = new ArenaRecord
        {
            id = source.id,
            uid = source.uid,
            time = source.time,
            pointsBefore = source.pointsBefore,
            pointsAfter = source.pointsAfter,
            rankBefore = source.rankBefore,
            rankAfter = source.rankAfter,
            rewards = Copy(source.rewards),
            history = Copy(source.history),
        };

        copy.RetainArchive(source);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(ArenaRecord left, ArenaRecord right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.uid == right.uid
            && left.time == right.time
            && left.pointsBefore == right.pointsBefore
            && left.pointsAfter == right.pointsAfter
            && left.rankBefore == right.rankBefore
            && left.rankAfter == right.rankAfter
            && Same(left.rewards, right.rewards)
            && Same(left.history, right.history)
            && left.reportId == right.reportId;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeSnapshot Copy(HomeSnapshot source)
    {
        if (source == null)
            return null;

        var copy = new HomeSnapshot
        {
            schemaVersion = source.schemaVersion,
            sourceSha256 = source.sourceSha256,
            entries = Copy(source.entries),
            profile = Copy(source.profile),
            texts = Copy(source.texts),
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeSnapshot left, HomeSnapshot right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.schemaVersion == right.schemaVersion
            && left.sourceSha256 == right.sourceSha256
            && Same(left.entries, right.entries)
            && Same(left.profile, right.profile)
            && Same(left.texts, right.texts);
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<string, string> Copy(Dictionary<string, string> source)
    {
        if (source == null)
            return null;

        return new Dictionary<string, string>(source);
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<string, string> left, Dictionary<string, string> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(pair.Value == value))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeProfileData Copy(HomeProfileData source)
    {
        if (source == null)
            return null;

        var copy = new HomeProfileData
        {
            playerName = source.playerName,
            guildTitle = source.guildTitle,
            power = source.power,
            gold = source.gold,
            gem = source.gem,
            energy = source.energy,
            energyLimit = source.energyLimit,
            taskProgress = source.taskProgress,
            chat = source.chat,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeProfileData left, HomeProfileData right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.playerName == right.playerName
            && left.guildTitle == right.guildTitle
            && left.power == right.power
            && left.gold == right.gold
            && left.gem == right.gem
            && left.energy == right.energy
            && left.energyLimit == right.energyLimit
            && left.taskProgress == right.taskProgress
            && left.chat == right.chat;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeEntryData[] Copy(HomeEntryData[] source)
    {
        if (source == null)
            return null;

        var copy = (HomeEntryData[])source.Clone();
        for (int i = 0; i < source.Length; i++)
            copy[i] = Copy(source[i]);

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeEntryData[] left, HomeEntryData[] right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (!(Same(left[i], right[i])))
                return false;
        }

        return true;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static HomeEntryData Copy(HomeEntryData source)
    {
        if (source == null)
            return null;

        var copy = new HomeEntryData
        {
            id = source.id,
            group = source.group,
            labelId = source.labelId,
            icon = source.icon,
            visible = source.visible,
            unlocked = source.unlocked,
            route = source.route,
        };

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(HomeEntryData left, HomeEntryData right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        return left.id == right.id
            && left.group == right.group
            && left.labelId == right.labelId
            && left.icon == right.icon
            && left.visible == right.visible
            && left.unlocked == right.unlocked
            && left.route == right.route;
    }

    /// <summary>Detach mutable gameplay data while retaining frozen identities.</summary>
    /// <param name="source">Current record or collection.</param>
    /// <returns>An independently editable value, preserving absence.</returns>
    internal static Dictionary<int, Dictionary<int, int>> Copy(Dictionary<int, Dictionary<int, int>> source)
    {
        if (source == null)
            return null;

        var copy = new Dictionary<int, Dictionary<int, int>>(source.Count);
        foreach (var pair in source)
            copy.Add(pair.Key, Copy(pair.Value));

        return copy;
    }

    /// <summary>Compare saved fields without serializing or loading history.</summary>
    /// <param name="left">Committed value.</param>
    /// <param name="right">Proposed value.</param>
    /// <returns>Whether this part needs no storage update.</returns>
    internal static bool Same(Dictionary<int, Dictionary<int, int>> left,
        Dictionary<int, Dictionary<int, int>> right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left == null || right == null)
            return false;

        if (left.Count != right.Count)
            return false;

        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value)
                || !(Same(pair.Value, value)))
                return false;
        }

        return true;
    }
}
