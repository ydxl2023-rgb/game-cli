using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Expression;
using Oathx.Sql;

/// <summary>Read the committed village and the incoming battle snapshot in one save transaction.</summary>
internal sealed class DirectorStatistics
{
    /// <summary>Calendar date of the last committed village clock.</summary>
    internal long calendarDay { get; private set; }

    /// <summary>Calendar shared with Home.</summary>
    private readonly WorldTimeConfigure calendar;

    /// <summary>Absolute start day, including the configured season offset.</summary>
    private readonly long firstDay;

    /// <summary>Compile conditions once per local session.</summary>
    private readonly ExpressionEngine engine = new ExpressionEngine();

    /// <summary>Read-only variables exposed to the rule sheet.</summary>
    private readonly ExpressionContext context;

    /// <summary>Unlocked facilities available to query conditions.</summary>
    private readonly Dictionary<int, long> stock = new Dictionary<int, long>();
    private readonly HashSet<int> facilities = new HashSet<int>();

    /// <summary>Completed tasks available to query conditions.</summary>
    private readonly HashSet<int> completed = new HashSet<int>();

    /// <summary>Recruitment identities are stable across hero model changes.</summary>
    private readonly HashSet<int> fallenRecruits = new HashSet<int>();
    private readonly HashSet<int> deaths = new HashSet<int>();
    private readonly HashSet<int> revivals = new HashSet<int>();
    private readonly Dictionary<int, TaskParameters> rules = new Dictionary<int, TaskParameters>();

    /// <summary>Follow the same calendar phase as the displayed village.</summary>
    public bool night { get; private set; }

    /// <summary>Refresh the task bar at dawn or nightfall even without a new dispatch.</summary>
    public bool SetShift(long elapsedRaw)
    {
        var time = CalendarAt(elapsedRaw);
        calendarDay = time.totalMinutes / 1440;
        bool next = time.phase == WorldDayPhase.Night;
        bool changed = next != night;
        night = next;
        context.Set("nightfall", new ExpressionValue(changed && night));

        return changed;
    }

    /// <summary>Only an empty or explicitly idle foreground accepts a director assignment.</summary>
    public bool idle { get; private set; }

    /// <summary>Foreground before this dispatch pass.</summary>
    public TaskData current { get; private set; }

    /// <summary>Absolute village time used for cooldowns.</summary>
    public long minute { get; private set; }

    /// <summary>Village day starting at dawn.</summary>
    public long day { get; private set; }

    /// <summary>Build a session using the configured world calendar.</summary>
    /// <param name="fire">Village dawn and fuel settings.</param>
    public DirectorStatistics(CampfireRules fire)
    {
        var setting = JsonConvert.DeserializeObject<HomeWorldConfigure>(
            Config.Excel.propConstById(Config.Excel.CONST_HOME_RUNTIME).Value);
        calendar = setting.CreateCalendar();
        firstDay = fire.Day(new WorldClock(calendar).time.totalMinutes);
        foreach (var rule in Config.Excel.taskDirectorConfig.Values)
            rules[rule.TaskId] = TaskParameters.Read(rule.TaskId);

        engine.Register("IsHeroFallen", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            args => new ExpressionValue(fallenRecruits.Contains((int)(args[0].AsNumber().Raw / f64.One.Raw))),
            ExpressionValueKind.Number);
        engine.Register("HasHeroDied", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            args => new ExpressionValue(deaths.Contains((int)(args[0].AsNumber().Raw / f64.One.Raw))),
            ExpressionValueKind.Number);
        engine.Register("HasHeroRevived", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            args => new ExpressionValue(revivals.Contains((int)(args[0].AsNumber().Raw / f64.One.Raw))),
            ExpressionValueKind.Number);
        engine.Register("IsFacilityUnlocked", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            args => new ExpressionValue(facilities.Contains((int)(args[0].AsNumber().Raw / f64.One.Raw))),
            ExpressionValueKind.Number);
        engine.Register("HasCompleted", ExpressionFunctionKind.Query, ExpressionValueKind.Boolean,
            args => new ExpressionValue(completed.Contains((int)(args[0].AsNumber().Raw / f64.One.Raw))),
            ExpressionValueKind.Number);
        engine.Register("Stock", ExpressionFunctionKind.Query, ExpressionValueKind.Number, args =>
        {
            stock.TryGetValue((int)(args[0].AsNumber().Raw / f64.One.Raw), out long count);
            return new ExpressionValue(f64.FromInt((int)System.Math.Min(int.MaxValue, count)));
        }, ExpressionValueKind.Number);
        context = engine.CreateContext();
    }

    /// <summary>Sample state before replacing the previous fallen roster.</summary>
    /// <param name="session">Current save transaction.</param>
    /// <param name="world">Completed simulation checkpoint.</param>
    /// <param name="fire">Campfire settings.</param>
    /// <param name="tasks">Committed task snapshot.</param>
    public void Update(ISqlSession session, HomeWorldCheckpoint world, CampfireRules fire,
        IReadOnlyDictionary<int, TaskData> tasks)
    {
        var time = CalendarAt(world.elapsedRaw);
        minute = time.totalMinutes;
        day = fire.Day(minute);

        var row = session.Query("SELECT minute,lit,fuel FROM village_fire WHERE id=1").FirstOrDefault();
        var data = new CampfireData();
        if (row != null)
        {
            data.minute = row.GetInt64("minute");
            data.lit = row.GetInt64("lit") != 0;
            data.fuel = (int)row.GetInt64("fuel");
        }

        completed.Clear();
        foreach (var task in tasks.Values)
        {
            if (task.claimed)
                completed.Add(task.taskId);
        }

        facilities.Clear();
        foreach (var site in session.Query("SELECT facility_id FROM master_facilities"))
            facilities.Add((int)site.GetInt64("facility_id"));

        bool ready = completed.Contains(fire.igniteId)
            && world.buildings.Any(site => site.buildingId == fire.buildingId && site.hpRaw > 0 && !site.repairing);

        UpdateHistory(session, world);
        context.Set("night", new ExpressionValue(minute % 1440 >= fire.night || minute % 1440 < fire.dawn));
        context.Set("fireReady", new ExpressionValue(ready));
        context.Set("lit", new ExpressionValue(fire.Burning(data, minute)));
        Set("fuel", (fire.Remaining(data, minute) + 59) / 60);
        Set("warning", fire.warning);
        Set("day", (int)(day - firstDay + 1));
        Set("hour", time.hour);
        Set("lastDefense", world.defenseTaskId);
        context.Set("finalDay", new ExpressionValue(time.daysToSeasonEnd == 0));
        current = DirectorSystem.Current(tasks);
        if (current != null && !rules.ContainsKey(current.taskId))
            rules.Add(current.taskId, TaskParameters.Read(current.taskId));

        context.Set("waitingForNpc", new ExpressionValue(night && current == null
            && tasks.Values.Any(task => task.waitingForNpc)));
        idle = DirectorSystem.IsIdle(current);
        context.Set("idle", new ExpressionValue(idle));
        context.Set("busy", new ExpressionValue(current != null && rules[current.taskId].busy));
        stock.Clear();
        foreach (var item in session.Query("SELECT prop_id,number FROM master_resources"))
            stock.Add((int)item.GetInt64("prop_id"), item.GetInt64("number"));
        Set("season", (int)time.season + 1);
        Set("defenseEnemies", world.monsters.Count(enemy => enemy.defenseMember));
        context.Set("chiefFallen", new ExpressionValue(world.fallenHeroes.Count > fallenRecruits.Count));
        Set("mealVisits", world.meals.Values.Count(slot => fire.Day(slot) == day));
        Set("clinicPatients", world.recoveries.Count(patient => patient.surgery));
        Set("waitingPatients", world.recoveries.Count(patient => patient.surgery && patient.ticks == HeroRecovery.waiting));
        Set("deadHeroes", world.fallenHeroes.Count);
        Set("enemies", world.monsters.Count);
        Set("damagedBuildings", world.buildings.Count(site => site.hpRaw <= 0));
        var counts = session.Query("SELECT (SELECT count(*) FROM server_hero WHERE unlocked=1 AND recruit_task_id>0) heroes,"
            + "(SELECT level FROM server_hero WHERE id=(SELECT main_hero_id FROM master_player WHERE pid=1)) level,"
            + "(SELECT stage FROM village_order) customer,"
            + "COALESCE(SUM(CASE WHEN prop_id=? THEN number END),0) wood,"
            + "COALESCE(SUM(CASE WHEN prop_id=? THEN number END),0) diamonds,"
            + "COALESCE(SUM(CASE WHEN prop_id=70001 THEN number END),0) gold FROM master_resources",
            fire.resource, Config.Excel.RESOURCE_DIAMOND).Single();

        Set("heroes", counts.GetInt64("heroes"));
        Set("level", counts.GetInt64("level"));
        Set("facilities", facilities.Count);
        Set("completedTasks", completed.Count);
        Set("customerStage", counts.GetInt64("customer"));
        Set("wood", counts.GetInt64("wood"));
        Set("diamonds", counts.GetInt64("diamonds"));
        Set("gold", counts.GetInt64("gold"));
    }

    /// <summary>Convert the saved simulation duration using the same season offset as Home.</summary>
    /// <param name="elapsedRaw">Elapsed fixed-point seconds.</param>
    /// <returns>Absolute calendar time.</returns>
    internal WorldTime CalendarAt(long elapsedRaw)
    {
        return new WorldClock(calendar, f64.FromRaw(elapsedRaw)).time;
    }

    /// <summary>Record only observed transitions, before the checkpoint replaces the fallen list.</summary>
    private void UpdateHistory(ISqlSession session, HomeWorldCheckpoint world)
    {
        fallenRecruits.Clear();
        deaths.Clear();
        revivals.Clear();
        foreach (var row in session.Query("SELECT recruit_id,revived FROM hero_history"))
        {
            int recruit = (int)row.GetInt64("recruit_id");
            deaths.Add(recruit);
            if (row.GetInt64("revived") != 0)
                revivals.Add(recruit);
        }

        foreach (var row in session.Query("SELECT h.id,h.recruit_task_id,f.hero_id IS NOT NULL AS fallen"
            + " FROM server_hero h LEFT JOIN world_fallen f ON f.hero_id=h.id AND f.world_id=?"
            + " WHERE h.unlocked=1 AND h.recruit_task_id>0", world.worldId))
        {
            int recruit = (int)row.GetInt64("recruit_task_id");
            bool wasFallen = row.GetInt64("fallen") != 0;
            bool fallen = world.fallenHeroes.Contains((int)row.GetInt64("id"));
            if (fallen)
                fallenRecruits.Add(recruit);

            if ((fallen || wasFallen) && deaths.Add(recruit))
                session.Execute("INSERT INTO hero_history VALUES(?,0)", recruit);

            if (wasFallen && !fallen && revivals.Add(recruit))
                session.Execute("UPDATE hero_history SET revived=1 WHERE recruit_id=?", recruit);
        }
    }

    /// <summary>Evaluate a query without registering any gameplay commands.</summary>
    /// <param name="taskId">Owner of the expression parameters.</param>
    /// <param name="condition">Expression from propTaskDirector.</param>
    /// <returns>True when the task is eligible.</returns>
    public bool Matches(int taskId, string condition)
    {
        var rule = rules[taskId];
        Set("materialId", rule.materialId);
        Set("target", Config.Excel.taskConfig[taskId].Target);
        int reserve = rule.reserveTaskId > 0 && !completed.Contains(rule.reserveTaskId) ? rule.reservedQuantity : 0;
        Set("reservedStock", reserve);
        Set("senderRecruitId", rule.senderRecruitId);
        Set("completionTaskId", rule.completionTaskId);
        return engine.Evaluate(condition, context).AsBoolean();
    }

    /// <summary>Publish an integer as a fixed-point expression variable.</summary>
    /// <param name="key">Sheet variable.</param>
    /// <param name="value">Sampled count.</param>
    private void Set(string key, long value)
    {
        context.Set(key, new ExpressionValue(f64.FromInt((int)System.Math.Min(int.MaxValue, value))));
    }
}
