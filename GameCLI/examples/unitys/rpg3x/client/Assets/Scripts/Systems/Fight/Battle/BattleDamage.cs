using System;
using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Legacy mutually composable damage outcomes.</summary>
    [Flags]
    public enum BattleDamageFlags
    {
        /// <summary>Legacy None outcome.</summary>
        None = 0,
        /// <summary>Legacy NoHit outcome.</summary>
        NoHit = 16,
        /// <summary>Legacy Dodge outcome.</summary>
        Dodge = 32,
        /// <summary>Legacy Critical outcome.</summary>
        Critical = 1,
        /// <summary>Legacy CriticalStrike outcome.</summary>
        CriticalStrike = 8,
        /// <summary>Legacy Blocked outcome.</summary>
        Blocked = 2
    }

    /// <summary>Authoritative damage outcome after applying resources.</summary>
    public struct BattleDamageResult
    {
        /// <summary>Resolved flags for the hit.</summary>
        public BattleDamageFlags flags;

        /// <summary>Resolved damage for the hit.</summary>
        public f64 damage;

        /// <summary>Resolved hpChange for the hit.</summary>
        public f64 hpChange;

        /// <summary>Resolved dead for the hit.</summary>
        public bool dead;
    }

    /// <summary>Checkpointable legacy integer generator.</summary>
    public sealed class BattleDamageRandom
    {
        /// <summary>Generator state for persistence.</summary>
        public uint state { get; private set; }

        /// <summary>Restore the exact logical random state.</summary>
        /// <param name="seed">Initial or saved state.</param>
        public BattleDamageRandom(uint seed)
        {
            state = seed;
        }

        /// <summary>Draw from an inclusive integer interval.</summary>
        /// <param name="minimum">Inclusive lower bound.</param>
        /// <param name="maximum">Inclusive upper bound.</param>
        /// <returns>Deterministic integer sample.</returns>
        public int Next(int minimum, int maximum)
        {
            if (minimum == maximum)
                return minimum;

            state = (uint)(((ulong)state * 29 + 37) % 2147483647);

            return minimum + (int)(state % (uint)(maximum - minimum + 1));
        }
    }

    /// <summary>Legacy effective damage rules evaluated entirely in fixed-point logic.</summary>
    public static class BattleDamage
    {
        /// <summary>Apply one complete legacy hit; authored multi-hit rate does not scale damage.</summary>
        /// <param name="attacker">Damage source.</param>
        /// <param name="receiver">Resource owner receiving the hit.</param>
        /// <param name="damageRate">Skill percentage bonus.</param>
        /// <param name="flatValue">Evaluated skill expression.</param>
        /// <param name="healing">Whether this skill restores health.</param>
        /// <param name="canBlock">Whether receiver equipment permits blocking.</param>
        /// <param name="random">World-owned deterministic generator.</param>
        /// <returns>Outcome and actual health change.</returns>
        public static BattleDamageResult Apply(IActor attacker, IActor receiver, f64 damageRate,
            f64 flatValue, bool healing, bool canBlock, BattleDamageRandom random, TalentHit talent = default,
            int damagePercent = 100)
        {
            var result = new BattleDamageResult();
            var hp = Read(receiver, UnitProperty.Hp);
            if (hp <= f64.Zero)
                return result;

            if (f64.FromInt(random.Next(0, 10000)) > (Read(attacker, UnitProperty.HitRate) + f64.FromInt(talent.accuracy)) * f64.FromInt(100))
            {
                result.flags = BattleDamageFlags.NoHit;

                return result;
            }
            if (f64.FromInt(random.Next(0, 10000)) < Read(receiver, UnitProperty.DodgeRate) * f64.FromInt(100))
            {
                result.flags = BattleDamageFlags.Dodge;

                return result;
            }

            var attack = Read(attacker, UnitProperty.Attack);
            var defense = Read(receiver, UnitProperty.Defense) * f64.Ratio(100 - talent.penetration, 100);
            var increased = Read(attacker, UnitProperty.IncreaseDmg);
            var mitigation = Read(receiver, UnitProperty.MitigationDmg);
            var value = f64.Ceil(f64.Max(attack - defense, attack * f64.FromInt(5) / f64.FromInt(100))
                * (f64.FromInt(100) + increased - mitigation) / f64.FromInt(100));
            if (f64.FromInt(random.Next(0, 10000)) < (Read(attacker, UnitProperty.CriticalRate) + f64.FromInt(talent.critical)) * f64.FromInt(100))
            {
                result.flags |= BattleDamageFlags.Critical;
                value *= f64.Ratio(200 + talent.criticalPower, 100);
            }
            else if (f64.FromInt(random.Next(0, 10000))
                < Read(attacker, UnitProperty.CriticalStrikeRate) * f64.FromInt(100))
            {
                result.flags |= BattleDamageFlags.CriticalStrike;
                value *= f64.Ratio(400 + talent.criticalPower, 100);
            }
            if (f64.FromInt(random.Next(0, 10000)) < (Read(receiver, UnitProperty.BlockRate) + f64.FromInt(talent.block)) * f64.FromInt(100)
                && canBlock)
            {
                result.flags |= BattleDamageFlags.Blocked;
                value = f64.Max(f64.One, f64.Floor(value * f64.FromInt(9) / f64.FromInt(10)));
            }
            if (value == f64.Zero)
                return result;

            value = f64.Floor(value * (f64.FromInt(100) + damageRate) / f64.FromInt(100)) + flatValue;
            var addition = Read(receiver, healing ? UnitProperty.Heal : UnitProperty.Damage);
            value += f64.FromInt(random.Next(f64.FloorToInt(addition / f64.FromInt(2)), f64.FloorToInt(addition)));
            if (talent.bonus != 0 || talent.extraAttack != 0)
                value = f64.Floor(value * f64.Ratio(100 + talent.bonus, 100) + attack * f64.Ratio(talent.extraAttack, 100));

            if (talent.reduction != 0)
                value = f64.Floor(value * f64.Ratio(Math.Max(0, 100 - talent.reduction), 100));

            if (talent.criticalReduction != 0 && (result.flags & (BattleDamageFlags.Critical | BattleDamageFlags.CriticalStrike)) != 0)
                value = f64.Floor(value * f64.Ratio(100 - talent.criticalReduction, 100));

            if (!healing)
            {
                if (damagePercent != 100)
                    value = f64.Floor(value * f64.Ratio(damagePercent, 100));

                Write(attacker, UnitProperty.Hatred, Read(attacker, UnitProperty.Hatred) + value);
                var shield = Read(receiver, UnitProperty.Shield) - value;
                Write(receiver, UnitProperty.Shield, f64.Max(f64.Zero, shield));
                value = shield > f64.Zero ? f64.Zero : f64.Abs(shield);
            }

            result.damage = value;
            var next = f64.Clamp(hp + (healing ? value : -value), f64.Zero, Read(receiver, UnitProperty.MaxHp));
            Write(receiver, UnitProperty.Hp, next);
            result.hpChange = next - hp;
            result.dead = next <= f64.Zero;
            if (!healing && !result.dead)
            {
                var mp = Read(receiver, UnitProperty.Mp) + f64.Floor(value * Read(receiver, UnitProperty.Damage2Mp));
                Write(receiver, UnitProperty.Mp, f64.Clamp(mp, f64.Zero, Read(receiver, UnitProperty.MaxMp)));
            }
            if (result.dead)
                Write(receiver, UnitProperty.Murderer, f64.FromInt(attacker.actorId));

            return result;
        }

        /// <summary>Read sparse properties, including non-character buildings.</summary>
        /// <param name="actor">Property owner.</param>
        /// <param name="property">Property identity.</param>
        /// <returns>Final value or zero for an absent property.</returns>
        private static f64 Read(IActor actor, UnitProperty property)
        {
            return actor.TryGetProperty((int)property, out var value) ? value.finalValue : f64.Zero;
        }

        /// <summary>Set a resource final value while preserving existing modifiers.</summary>
        /// <param name="actor">Resource owner.</param>
        /// <param name="property">Resource identity.</param>
        /// <param name="value">Desired final value.</param>
        private static void Write(IActor actor, UnitProperty property, f64 value)
        {
            if (!actor.TryGetProperty((int)property, out var current))
                actor.AddProperty((int)property, value);
            else
                actor.SetPropertyBaseValue((int)property,
                    current.baseValue + (value - current.finalValue) / current.multiplyValue);
        }
    }
}

