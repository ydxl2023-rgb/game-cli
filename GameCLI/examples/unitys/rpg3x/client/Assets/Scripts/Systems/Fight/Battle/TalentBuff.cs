using Oathx.Battle.Maths;

namespace Oathx.Battle
{
    /// <summary>Source-owned timed talent effect. The world resolves pulses before expiry.</summary>
    public sealed class TalentBuff : IBuff
    {
        public long instanceId { get; set; }

        public int buffId { get; set; }

        public int ownerActorId { get; set; }

        public int casterActorId { get; set; }

        public long sourceInstanceId { get; set; }

        public int stackCount { get; set; }

        public int maxStackCount { get; set; }

        public bool isPermanent { get; set; }

        public bool isDispellable { get; set; }

        public f64 remainingDuration { get; set; }

        /// <summary>Time until the next one-second pulse.</summary>
        public f64 pulse = f64.One;

        /// <summary>Signed health per pulse or retained shield capacity.</summary>
        public f64 amount;
    }

    /// <summary>Local adjustments for one hit. Never mutate a shared skill template.</summary>
    public struct TalentHit
    {
        public int accuracy;
        public int critical;
        public int criticalPower;
        public int block;
        public int penetration;
        public int bonus;
        public int reduction;
        public int criticalReduction;
        public int extraAttack;
    }
}
