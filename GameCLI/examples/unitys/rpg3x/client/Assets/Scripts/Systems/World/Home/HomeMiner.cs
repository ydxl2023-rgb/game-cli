using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Fixed-step production cycle for the village gold mine.</summary>
public sealed class HomeMiner
{
    /// <summary>Detached interpolation data for the main thread.</summary>
    public readonly struct Sample
    {
        /// <summary>Visible worker activity.</summary>
        public readonly Phase phase;

        /// <summary>Previous simulation point.</summary>
        public readonly F64Vector3D previous;

        /// <summary>Latest simulation point.</summary>
        public readonly F64Vector3D position;

        /// <summary>Normalized delivery animation progress.</summary>
        public readonly f64 unloadProgress;

        /// <summary>Completed deliveries in this session.</summary>
        public readonly int deliveries;

        internal Sample(HomeMiner miner)
        {
            phase = miner.phase;
            previous = miner.previous;
            position = miner.position;
            unloadProgress = miner.unloadProgress;
            deliveries = miner.deliveries;
        }
    }

    /// <summary>Capture a completed simulation sample.</summary>
    public Sample Capture()
    {
        return new Sample(this);
    }

    /// <summary>Worker phases shared with the dedicated work controller.</summary>
    public enum Phase
    {
        Hidden,
        StartWork,
        Mining,
        Pickup,
        Carry,
        Unload,
        Walk
    }

    /// <summary>Reserved noncombat navigation identity.</summary>
    private const int workerId = -61007;

    /// <summary>Shared navigation with local avoidance.</summary>
    private readonly PathfinderService navigation;

    /// <summary>Extraction position.</summary>
    private readonly F64Vector3D mine;

    /// <summary>Delivery position.</summary>
    private readonly F64Vector3D forge;

    /// <summary>Time until the next work action.</summary>
    private f64 remaining;

    /// <summary>Recruitment receipt and both unlocks are committed.</summary>
    public bool recruited { get; set; }

    /// <summary>Delivery building actor from facility configuration.</summary>
    public int destinationId { get; set; }

    /// <summary>Current logical action.</summary>
    public Phase phase { get; private set; }

    /// <summary>Previous simulation sample for interpolation.</summary>
    public F64Vector3D previous { get; private set; }

    /// <summary>Current navigation sample.</summary>
    public F64Vector3D position { get; private set; }

    /// <summary>Fraction of the unload animation completed by the logical clock.</summary>
    public f64 unloadProgress => f64.One - remaining / f64.Ratio(40, 30);

    /// <summary>Loads handed over during this visit.</summary>
    public int deliveries { get; private set; }

    /// <summary>Bind the route defined by the two scene anchors.</summary>
    public HomeMiner(PathfinderService navigation, F64Vector3D mine, F64Vector3D forge)
    {
        this.navigation = navigation;
        this.mine = mine;
        this.forge = forge;
    }

    /// <summary>Only arrival at the forge can complete a delivery.</summary>
    public void Update(f64 step, bool operational)
    {
        if (!operational)
        {
            if (phase != Phase.Hidden)
                navigation.RemoveAgent(workerId);

            phase = Phase.Hidden;
        }
        else if (phase == Phase.Hidden)
        {
            if (navigation.TryAddAgent(workerId, mine, f64.FromInt(3)))
            {
                navigation.TryGetAgentState(workerId, out var start);
                previous = position = start.position;
                Begin(Phase.StartWork, 20);
            }
        }
        else
        {
            previous = position;
            navigation.TryGetAgentState(workerId, out var state);
            position = state.position;
            remaining -= step;

            if (remaining <= f64.Zero)
                Advance();
        }
    }

    /// <summary>Work and pickup timing follow the source clips at thirty frames per second.</summary>
    private void Begin(Phase next, int frames)
    {
        phase = next;
        remaining = f64.Ratio(frames, 30);
    }

    /// <summary>Retry temporarily occupied destinations without crediting an interrupted trip.</summary>
    private void Travel(F64Vector3D target, Phase next)
    {
        if (navigation.TrySetDestination(workerId, target))
            Begin(next, 0);
        else
            remaining = f64.Ratio(1, 2);
    }

    /// <summary>Resolve timed actions and completed navigation segments.</summary>
    private void Advance()
    {
        switch (phase)
        {
            case Phase.StartWork:
                Begin(Phase.Mining, 120);
                break;

            case Phase.Mining:
                Begin(Phase.Pickup, 40);
                break;

            case Phase.Pickup:
                Travel(forge, Phase.Carry);
                break;

            case Phase.Carry:
            case Phase.Walk:
                var target = phase == Phase.Carry ? forge : mine;
                if (F64Vector3D.Distance(position, target) <= f64.Ratio(1, 10))
                {
                    navigation.StopAgentImmediately(workerId);
                    if (phase == Phase.Carry)
                        Begin(Phase.Unload, 40);
                    else
                        Begin(Phase.StartWork, 20);
                }
                else if (!navigation.HasDestination(workerId))
                    Travel(target, phase);

                break;

            case Phase.Unload:
                deliveries++;
                Begin(Phase.Walk, 0);
                Travel(mine, Phase.Walk);
                break;
        }
    }
}
