using Oathx.Battle.Maths;
using Oathx.Pathfinder;

/// <summary>Fixed-step extraction and delivery for a noncombat worker.</summary>
public sealed class HomeWorker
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

        /// <summary>Current resource anchor in the configured circuit.</summary>
        public readonly int site;

        /// <summary>Copy a completed worker step.</summary>
        /// <param name="worker">Simulated worker.</param>
        internal Sample(HomeWorker worker)
        {
            site = worker.site;
            phase = worker.phase == Phase.Walk && worker.grove?.worker == -1 ? Phase.Waiting : worker.phase;
            previous = worker.previous;
            position = worker.position;
            unloadProgress = worker.unloadProgress;
            deliveries = worker.deliveries;
        }
    }

    /// <summary>Worker phases shared with the dedicated work controller.</summary>
    public enum Phase
    {
        /// <summary>Off duty.</summary>
        Hidden,
        /// <summary>Prepare the tool.</summary>
        StartWork,
        /// <summary>Gather the resource.</summary>
        Mining,
        /// <summary>Lift the load.</summary>
        Pickup,
        /// <summary>Return to the depot.</summary>
        Carry,
        /// <summary>Deposit the load.</summary>
        Unload,
        /// <summary>Approach the resource.</summary>
        Walk,
        /// <summary>Report to the depot before the first shift.</summary>
        Arriving,
        /// <summary>Greet the chief at the depot before leaving for work.</summary>
        Reporting,
        /// <summary>Stay visible until a harvest point becomes available.</summary>
        Waiting
    }

    /// <summary>Reserved noncombat navigation identity.</summary>
    private readonly int workerId;

    /// <summary>Start the first trip at the depot for workers stationed there.</summary>
    private readonly bool fromDepot;

    /// <summary>Optional spawn point used only on first hire.</summary>
    private F64Vector3D? entrance;

    /// <summary>Length of the first greeting, in simulation seconds.</summary>
    private int reportSeconds;

    /// <summary>Current resource site.</summary>
    private int site;

    /// <summary>Shared navigation with local avoidance.</summary>
    private readonly PathfinderService navigation;

    /// <summary>Extraction position.</summary>
    private readonly F64Vector3D[] sites;

    /// <summary>Delivery position.</summary>
    private readonly F64Vector3D depot;

    /// <summary>Time until the next work action.</summary>
    private f64 remaining;

    /// <summary>Recruitment receipt and both unlocks are committed.</summary>
    public bool recruited { get; set; }

    /// <summary>Delivery building actor from facility configuration.</summary>
    public int destinationId { get; set; }

    public HomeGrove grove { get; set; }

    /// <summary>Current logical action.</summary>
    public Phase phase { get; private set; }

    /// <summary>Previous simulation sample for interpolation.</summary>
    public F64Vector3D previous { get; private set; }

    /// <summary>Current navigation sample.</summary>
    public F64Vector3D position { get; private set; }

    /// <summary>Fraction of the unload animation completed by the logical clock.</summary>
    public f64 unloadProgress
    {
        get
        {
            return f64.One - remaining / f64.Ratio(40, 30);
        }
    }

    /// <summary>Loads handed over during this visit.</summary>
    public int deliveries { get; private set; }

    /// <summary>Bind the scene's resource circuit and delivery point.</summary>
    /// <param name="service">Shared pathfinder.</param>
    /// <param name="id">Worker navigation ID.</param>
    /// <param name="resources">Harvest points.</param>
    /// <param name="dropPoint">Delivery point.</param>
    /// <param name="startAtDepot">Leave the depot on the first trip.</param>
    public HomeWorker(PathfinderService service, int id, F64Vector3D[] resources, F64Vector3D dropPoint,
        bool startAtDepot)
    {
        navigation = service;
        workerId = id;
        sites = System.Array.ConvertAll(resources, CellCenter);
        depot = CellCenter(dropPoint);
        fromDepot = startAtDepot;
    }

    /// <summary>Start the first shift at a configured entrance or directly at the depot.</summary>
    /// <param name="start">Initial navigation position.</param>
    /// <param name="seconds">Greeting time at the depot.</param>
    public void ReportForDuty(F64Vector3D start, int seconds)
    {
        entrance = CellCenter(start);
        reportSeconds = seconds;
    }

    /// <summary>Capture a completed simulation sample.</summary>
    /// <returns>Detached state for display.</returns>
    public Sample Capture()
    {
        return new Sample(this);
    }

    /// <summary>Only arrival at the depot can complete a delivery.</summary>
    /// <param name="step">Elapsed simulation time.</param>
    /// <param name="operational">Whether the worker can work.</param>
    /// <param name="canDeliver">Whether the minimum production time has elapsed.</param>
    public void Update(f64 step, bool operational, bool canDeliver = true)
    {
        if (!operational || sites.Length == 0)
        {
            if (phase != Phase.Hidden)
                navigation.RemoveAgent(workerId);

            if (grove != null)
                grove.worker = -1;

            phase = Phase.Hidden;
        }
        else if (phase == Phase.Hidden)
        {
            var origin = entrance ?? (fromDepot ? depot : sites[site]);
            if (navigation.TryAddAgent(workerId, origin, f64.FromInt(3)))
            {
                navigation.TryGetAgentState(workerId, out var start);
                previous = position = start.position;
                if (entrance.HasValue)
                {
                    Begin(Phase.Arriving, 0);
                    Advance();
                }
                else if (fromDepot)
                    WalkToSite();
                else
                    Begin(Phase.StartWork, 20);
            }
        }
        else
        {
            previous = position;
            navigation.TryGetAgentState(workerId, out var state);
            position = state.position;
            remaining -= step;

            if (remaining <= f64.Zero && (phase != Phase.Unload || canDeliver))
                Advance();
        }
    }

    /// <summary>
    /// Match the arrival check to the cell center used by grid movement.
    /// </summary>
    private F64Vector3D CellCenter(F64Vector3D point)
    {
        if (navigation.TryWorldToCell(point, out var cell))
            return navigation.GetCellCenter(cell);

        return point;
    }

    /// <summary>Work and pickup timing follow the source clips at thirty frames per second.</summary>
    /// <param name="next">Next action.</param>
    /// <param name="frames">Action length in frames.</param>
    private void Begin(Phase next, int frames)
    {
        phase = next;
        remaining = f64.Ratio(frames, 30);
    }

    /// <summary>Retry temporarily occupied destinations without crediting an interrupted trip.</summary>
    /// <param name="target">Destination.</param>
    /// <param name="next">Travel action.</param>
    private void Travel(F64Vector3D target, Phase next)
    {
        if (navigation.TrySetDestination(workerId, target))
            Begin(next, 0);
        else
            remaining = f64.Ratio(1, 2);
    }

    /// <summary>Skip an unreachable site and retry after a delay if all routes are blocked.</summary>
    private void WalkToSite()
    {
        if (grove != null)
            grove.worker = -1;

        Begin(Phase.Walk, 0);
        for (int i = 0; i < sites.Length; i++)
        {
            if ((grove == null || grove.Available(site)) && navigation.TrySetDestination(workerId, sites[site]))
            {
                if (grove != null)
                    grove.worker = site;

                return;
            }

            site = (site + 1) % sites.Length;
        }

        remaining = f64.One;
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
                grove?.FinishWork();
                Begin(Phase.Pickup, 40);
                break;

            case Phase.Pickup:
                Travel(depot, Phase.Carry);
                break;

            case Phase.Arriving:
                if (F64Vector3D.Distance(position, depot) <= f64.Ratio(1, 10))
                {
                    entrance = null;
                    if (reportSeconds > 0)
                        Begin(Phase.Reporting, reportSeconds * 30);
                    else
                        WalkToSite();
                }
                else if (!navigation.HasDestination(workerId))
                    Travel(depot, Phase.Arriving);

                break;

            case Phase.Reporting:
                WalkToSite();
                break;

            case Phase.Carry:
            case Phase.Walk:
                if (phase == Phase.Walk && grove?.worker == -1)
                {
                    WalkToSite();
                    break;
                }

                var target = phase == Phase.Carry ? depot : sites[site];
                if (F64Vector3D.Distance(position, target) <= f64.Ratio(1, 10))
                {
                    navigation.StopAgentImmediately(workerId);
                    if (phase == Phase.Carry)
                        Begin(Phase.Unload, 40);
                    else
                        Begin(Phase.StartWork, 20);
                }
                else if (!navigation.HasDestination(workerId))
                {
                    if (phase == Phase.Walk)
                        WalkToSite();
                    else
                        Travel(target, phase);
                }

                break;

            case Phase.Unload:
                deliveries++;
                site = (site + 1) % sites.Length;
                WalkToSite();
                break;
        }
    }
}
