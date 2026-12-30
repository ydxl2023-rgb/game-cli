using System;
using System.Globalization;
using System.Linq;
using Oathx.Sql;

/// <summary>
/// Owns local account and hero storage, schema creation and relational data access.
/// </summary>
public sealed partial class DataBaseService : IDisposable
{
    /// <summary>
    /// Lazily opened connection owned by this service.
    /// </summary>
    private ISqlDatabase database;

    /// <summary>Herbs already collected during the current outing.</summary>
    private readonly System.Collections.Generic.HashSet<int> harvestedCells = new System.Collections.Generic.HashSet<int>();

    /// <summary>Current local expedition identity.</summary>
    private string harvestVisit;
    private (string visit, int task) collectedCargo;

    /// <summary>Equipment condition cap for a newly revived guard.</summary>
    private int reviveDurability;

    /// <summary>Stable seed shared with the client through login.</summary>
    private long profileCreated;

    /// <summary>Configured recruitment and output for this session.</summary>
    private (int id, TaskParameters job) lumber;

    /// <summary>Clinic inventory and price shared by the current village.</summary>
    private TaskParameters clinicSupply;

    /// <summary>Repeatable request owned by the kitchen.</summary>
    private int mealTaskId;

    /// <summary>Meal inventory and the outstanding supply reservation.</summary>
    private TaskParameters mealSupply;

    /// <summary>
    /// Persistent database location.
    /// </summary>
    private readonly string databasePath;

    /// <summary>
    /// Whether the service has been released.
    /// </summary>
    private bool disposed;

    /// <summary>
    /// Configure storage without opening it or creating gameplay data.
    /// </summary>
    /// <param name="path">Persistent SQLite file location.</param>
    public DataBaseService(string path)
    {
        databasePath = path;
    }

    /// <summary>
    /// Close the owned connection and reject further storage access.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        database?.Dispose();
        database = null;
    }

    /// <summary>
    /// Create or update login metadata for the only authorized local profile.
    /// </summary>
    /// <param name="accountId">Random application account GUID in the N format.</param>
    /// <param name="serverId">Latest selected server; it does not partition local progression.</param>
    /// <param name="createMaster">Server initializer invoked only for a missing hero within the transaction.</param>
    /// <returns>Independent committed profile metadata.</returns>
    public LocalAccountData Login(string accountId, int serverId, Func<MasterData> createMaster)
    {
        if (!Guid.TryParseExact(accountId, "N", out var identity))
            throw new ArgumentException("The local account identifier must use GUID N format.", nameof(accountId));

        if (serverId <= 0)
            throw new ArgumentOutOfRangeException(nameof(serverId));

        lumber = TaskParameters.Worker("LumberMill");
        hearth = CampfireRules.Load();
        var roles = TaskParameters.Bindings();
        clinicSupply = TaskParameters.Definition(roles["ClinicSupply"]);
        reviveDurability = Newtonsoft.Json.JsonConvert.DeserializeObject<HomeWorldConfigure>(
            Config.Excel.propConstById(Config.Excel.CONST_HOME_RUNTIME).Value).reviveDurabilityPercent;
        products = TownProducts.Read();
        ValidateDrops(products);
        mealTaskId = roles["HeroMeals"];
        mealSupply = TaskParameters.Definition(mealTaskId);
        statistics = new DirectorStatistics(hearth);
        EnsureStorage(createMaster);

        var normalized = identity.ToString("N");

        return database.Transaction(session =>
        {
            var rows = session.Query("SELECT account_id,tmcreate FROM local_account WHERE pid=1");
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long created;
            if (rows.Count == 0)
            {
                created = now;
                session.Execute("INSERT INTO local_account(pid,account_id,tmcreate,login_at,server_id)"
                    + " VALUES(1,?,?,?,?)", normalized, created, now, serverId);
            }
            else
            {
                var row = rows[0];
                if (!StringComparer.Ordinal.Equals(row.GetString("account_id"), normalized))
                    throw new InvalidOperationException("This database belongs to a different local account.");

                created = row.GetInt64("tmcreate");
                session.Execute("UPDATE local_account SET login_at=?,server_id=? WHERE pid=1", now, serverId);
            }

            profileCreated = created;
            var clock = session.Query("SELECT elapsed_raw FROM world_clock ORDER BY world_id LIMIT 1").FirstOrDefault();
            statistics.SetShift(clock?.GetInt64("elapsed_raw") ?? 0);
            if ((long)session.Scalar("SELECT count(*) FROM master_player") == 0)
                InsertMaster(session, createMaster());

            var skills = Config.Excel.propConstById(Config.Excel.CONST_INITIAL_HERO_SKILLS).Value;
            foreach (int skillId in Newtonsoft.Json.JsonConvert.DeserializeObject<int[]>(skills))
            {
                session.Execute("INSERT OR IGNORE INTO hero_ranks(hero_id,kind,id,level)"
                    + " SELECT main_hero_id,0,?,1 FROM master_player WHERE pid=1", skillId);
            }

            // Remove legacy pending objectives moved behind a calendar gate.
            foreach (var rule in Config.Excel.taskDirectorConfig.Values.Where(entry => entry.Mode == "Day"))
            {
                var story = TaskParameters.Definition(rule.TaskId);
                if (story.customerId > 0 && session.Execute("DELETE FROM master_tasks WHERE task_id=? AND claimed=0"
                    + " AND NOT EXISTS(SELECT 1 FROM village_mail WHERE id=?)", rule.TaskId, story.letterId) > 0)
                {
                    session.Execute("DELETE FROM task_dispatch WHERE rule_id=? AND NOT EXISTS"
                        + " (SELECT 1 FROM village_order WHERE letter=? AND stage=?)",
                        rule.ID, story.letterId, (int)CustomerStage.Arriving);
                }

                session.Execute("DELETE FROM master_tasks WHERE task_id=? AND claimed=0 AND NOT EXISTS"
                    + " (SELECT 1 FROM task_dispatch WHERE rule_id=?)", rule.TaskId, rule.ID);
            }

            var scheduled = Config.Excel.taskDirectorConfig.Values.SelectMany(rule =>
                (TaskParameters.Read(rule.TaskId).followUps ?? Array.Empty<int>()).Prepend(rule.TaskId)).ToHashSet();

            foreach (var chapter in Config.Excel.taskChapterConfig.Values)
            {
                foreach (var taskId in chapter.TaskIDs)
                {
                    if (!scheduled.Contains(taskId))
                        session.Execute("INSERT OR IGNORE INTO master_tasks VALUES(?,0,0)", taskId);
                }
            }

            foreach (var link in TaskParameters.LinkedRequests())
            {
                session.Execute("DELETE FROM master_tasks WHERE task_id=? AND claimed=0 AND NOT EXISTS"
                    + " (SELECT 1 FROM master_tasks WHERE task_id=?)", link.request.completionTaskId, link.id);
            }

            foreach (var id in Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs))
            {
                int skipIf = TaskParameters.Read(id).skipIf;
                if (skipIf == 0)
                    continue;

                var gate = Config.Excel.taskConfig[id];
                session.Execute("UPDATE master_tasks SET progress=?,claimed=1 WHERE task_id=? AND EXISTS"
                    + "(SELECT 1 FROM master_tasks WHERE task_id=? AND claimed=1)", gate.Target, gate.ID, skipIf);
            }

            foreach (var facility in Config.Excel.facilityConfig.Values)
            {
                if (facility.UnlockTask == 0)
                {
                    session.Execute("INSERT OR IGNORE INTO master_facilities VALUES(?)", facility.ID);
                }
                else
                {
                    // A former default facility must complete its newly configured unlock task.
                    session.Execute("DELETE FROM master_facilities WHERE facility_id=? AND NOT EXISTS"
                        + "(SELECT 1 FROM master_tasks WHERE task_id=? AND claimed=1)",
                        facility.ID, facility.UnlockTask);
                }
            }

            foreach (var task in Config.Excel.taskConfig.Values.Where(value => value.Condition == "ExtinguishFire"))
            {
                int facilityId = TaskParameters.Read(task.ID).facilityId;
                session.Execute("UPDATE master_tasks SET progress=?,claimed=1 WHERE task_id=? AND EXISTS"
                    + "(SELECT 1 FROM master_facilities WHERE facility_id=?)", task.Target, task.ID, facilityId);
            }

            CompleteSowing(session, CurrentTask(ReadTasks(session)));
            CollectProduction(session, 0);

            RepackBag(session);
            long minute = statistics.CalendarAt(clock?.GetInt64("elapsed_raw") ?? 0).totalMinutes;
            StartPayroll(session, minute);

            return new LocalAccountData {
                pid = 1,
                tmcreate = created,
                loginAt = now,
                data = Read(session)
            };
        });
    }

    /// <summary>Atomically store clock, event receipts and surviving monsters.</summary>
    /// <param name="checkpoint">Complete state after a logical tick.</param>
    /// <returns>Committed production and battle settlement.</returns>
    public SaveWorldResponse SaveWorld(HomeWorldCheckpoint checkpoint)
    {
        if (checkpoint.worldId <= 0 || checkpoint.elapsedRaw < 0)
            throw new ArgumentOutOfRangeException(nameof(checkpoint));

        return database.Transaction(session =>
        {
            SettleTrees(session, checkpoint);
            var clock = session.Query("SELECT elapsed_raw,lumber_work_raw FROM world_clock WHERE world_id=?",
                checkpoint.worldId).FirstOrDefault();
            long day = statistics.CalendarAt(checkpoint.elapsedRaw).totalMinutes / 1440;
            if (clock == null || day > statistics.CalendarAt(clock.GetInt64("elapsed_raw")).totalMinutes / 1440)
                AccruePayroll(session, day);

            var balance = SettleLumber(session, checkpoint, clock, out bool delivered);
            var rewards = SettleKills(session, checkpoint);
            var clinic = SellMedicine(session, checkpoint);
            if (clinic != null)
                RecordTrade(session, day, products.clinic, clinic.patients.Count, clinic.fees.Values.Sum());

            var receipt = new SaveWorldResponse();
            SettlePortions(session, checkpoint, receipt.stock);
            var revival = SettleDeaths(session, checkpoint, receipt.stock);
            var food = ServeMeals(session, checkpoint, receipt, out var diners, out bool soldOut);
            bool served = food != null && RecordMeal(session, diners);
            TaskResource mealIncome = null;
            if (food != null)
            {
                int currency = mealSupply.currencyId;
                RecordTrade(session, day, products.inn, diners.Count, (long)mealSupply.mealFee * diners.Count);
                mealIncome = new TaskResource
                {
                    id = currency,
                    number = AddResource(session, currency, (long)mealSupply.mealFee * diners.Count)
                };
            }

            var schedule = DispatchTasks(session, checkpoint, receipt: receipt, soldOut: soldOut);
            if (schedule == null && (served || delivered || rewards?.lootBalances.Count > 0))
                schedule = ReadTasks(session);

            if (schedule != null)
                CompleteStockTasks(session, schedule.ToDictionary(task => task.taskId), receipt.stock);

            foreach (var patient in checkpoint.recoveries)
            {
                var items = session.Query("SELECT guid FROM hero_items WHERE hero_id=? AND durability>?"
                    + " AND NOT EXISTS(SELECT 1 FROM world_recovery WHERE world_id=? AND hero_id=?)",
                    patient.heroId, reviveDurability, checkpoint.worldId, patient.heroId);
                foreach (var item in items)
                {
                    var guid = item.GetString("guid");
                    session.Execute("UPDATE hero_items SET durability=? WHERE guid=?", reviveDurability, guid);
                    receipt.durability[guid] = reviveDurability;
                }
            }

            session.Execute("DELETE FROM world_recovery WHERE world_id=?", checkpoint.worldId);
            foreach (var care in checkpoint.recoveries)
            {
                session.Execute("INSERT INTO world_recovery VALUES(?,?,?,?,?,?,?)", checkpoint.worldId,
                    care.heroId, care.surgery ? 1 : 0, care.ticks, care.xRaw, care.zRaw, care.hpRaw);
            }

            session.Execute("DELETE FROM world_fallen WHERE world_id=?", checkpoint.worldId);
            foreach (int id in checkpoint.fallenHeroes)
                session.Execute("INSERT INTO world_fallen VALUES(?,?)", checkpoint.worldId, id);

            session.Execute("DELETE FROM world_events WHERE world_id=?", checkpoint.worldId);
            session.Execute("DELETE FROM world_monsters WHERE world_id=?", checkpoint.worldId);
            session.Execute("INSERT OR REPLACE INTO world_clock"
                + "(world_id,elapsed_raw,spawn_random_state,damage_random_state,lumber_work_raw,kill_count,"
                + "defense_task,next_siege_minute,nutrition,harvest_minutes,ground_loot)"
                + " VALUES(?,?,?,?,?,?,?,?,?,?,?)",
                checkpoint.worldId, checkpoint.elapsedRaw, (long)checkpoint.spawnRandomState,
                (long)checkpoint.damageRandomState, checkpoint.lumberWorkRaw, checkpoint.killCount, checkpoint.defenseTaskId, checkpoint.nextSiegeMinute,
                Newtonsoft.Json.JsonConvert.SerializeObject(checkpoint.nutrition),
                Newtonsoft.Json.JsonConvert.SerializeObject(checkpoint.harvestMinutes),
                Newtonsoft.Json.JsonConvert.SerializeObject(checkpoint.groundLoot));
            foreach (var value in checkpoint.events)
                session.Execute("INSERT INTO world_events VALUES(?,?,?,?)", checkpoint.worldId,
                    value.eventId, value.lastMinute, value.completed);

            foreach (var value in checkpoint.buildings)
                session.Execute("INSERT INTO world_buildings(world_id,building_id,hp_raw) VALUES(?,?,?)"
                    + " ON CONFLICT(world_id,building_id) DO UPDATE SET hp_raw=excluded.hp_raw,"
                    + "repairing=CASE WHEN excluded.hp_raw>0 THEN 0 ELSE repairing END",
                    checkpoint.worldId, value.buildingId, value.hpRaw);

            foreach (var value in checkpoint.monsters)
                session.Execute("INSERT INTO world_monsters VALUES(?,?,?,?,?,?,?,?,?,?,?,?)", checkpoint.worldId,
                    value.actorId, value.characterId, value.campId, value.xRaw, value.yRaw, value.zRaw, value.hpRaw,
                    value.hasEnteredVillage, value.defenseMember, value.targetBuildingId, value.nightRaider);

            if (checkpoint.statistics != null)
            {
                session.Execute("INSERT INTO player_statistics VALUES(?,?,?) ON CONFLICT(world_id)"
                    + " DO UPDATE SET elapsed_raw=excluded.elapsed_raw,summary=excluded.summary"
                    + " WHERE excluded.elapsed_raw>=player_statistics.elapsed_raw", checkpoint.worldId, checkpoint.elapsedRaw,
                    Newtonsoft.Json.JsonConvert.SerializeObject(checkpoint.statistics));
            }

            return new SaveWorldResponse
            {
                worldId = checkpoint.worldId,
                checkpoint = checkpoint,
                revival = revival,
                clinic = clinic,
                durability = receipt.durability,
                servings = receipt.servings,
                stock = receipt.stock,
                food = food,
                mealIncome = mealIncome,
                diners = diners,
                scheduledTasks = schedule,
                customerStarted = receipt.customerStarted,
                kitchenRequest = receipt.kitchenRequest,
                accounts = ReadAccounts(session, day),
                balance = balance,
                rewards = rewards
            };
        });
    }

    /// <summary>Charge once per arrival, including a repeated checkpoint awaiting its first reply.</summary>
    private ClinicSale SellMedicine(ISqlSession session, HomeWorldCheckpoint checkpoint)
    {
        var offer = clinicSupply;
        ClinicSale result = null;
        foreach (var patient in checkpoint.recoveries)
        {
            if (!patient.surgery || patient.ticks != HeroRecovery.waiting)
                continue;

            long previous = (long)session.Scalar("SELECT COALESCE(MAX(ticks),0) FROM world_recovery WHERE world_id=? AND hero_id=?",
                checkpoint.worldId, patient.heroId);

            if (previous > HeroRecovery.waiting)
            {
                patient.ticks = (int)previous;
                continue;
            }

            var dose = products.medicines.OrderByDescending(item => item.hp)
                .FirstOrDefault(item => ProductBalance(session, item.id) > 0);
            if (dose == null)
                break;

            patient.ticks++;
            result ??= new ClinicSale();
            result.patients.Add(patient.heroId);
            long fee = ChargeMedicine(session, patient.heroId, offer.medicineFee);
            result.fees[patient.heroId] = fee;
            result.servings[patient.heroId] = dose.id;
            result.medicine = ServeProduct(session, dose, result.stock);
            result.income = new TaskResource
            {
                id = offer.currencyId,
                number = AddResource(session, offer.currencyId, fee)
            };
        }

        return result;
    }

    /// <summary>Pay only newly completed periods in the same transaction as their checkpoint.</summary>
    /// <param name="session">Active save transaction.</param>
    /// <param name="checkpoint">Completed simulation step.</param>
    /// <param name="row">Previous committed village clock.</param>
    /// <param name="delivered">True if any timber arrived.</param>
    /// <returns>Absolute balance after delivery, or null during partial work.</returns>
    private TaskResource SettleLumber(ISqlSession session, HomeWorldCheckpoint checkpoint,
        SqlRow row, out bool delivered)
    {
        delivered = false;
        long previous = row?.GetInt64("lumber_work_raw") ?? 0;
        long elapsed = row?.GetInt64("elapsed_raw") ?? 0;

        if (checkpoint.lumberWorkRaw < previous || checkpoint.lumberWorkRaw - previous > checkpoint.elapsedRaw - elapsed)
            throw new InvalidOperationException("Invalid mill work interval.");

        if (checkpoint.lumberWorkRaw == previous)
            return null;

        if ((long)session.Scalar("SELECT count(*) FROM master_tasks WHERE task_id=? AND claimed=1", lumber.id) == 0)
            throw new InvalidOperationException("Lumberjack has not been recruited.");

        long period = Oathx.Battle.Maths.f64.FromInt(lumber.job.productionSeconds).Raw;
        long deliveries = checkpoint.lumberWorkRaw / period - previous / period;

        if (deliveries == 0)
            return null;

        var output = lumber.job.output;
        long quantity = checked(deliveries * output.number);
        long balance = AddResource(session, output.id, quantity);
        delivered = RecordWorkerDelivery(session, lumber.job.facilityId, output.id, quantity);

        return new TaskResource { id = output.id, number = balance };
    }

    /// <summary>Credit only newly deposited output, including during a temporary interruption.</summary>
    private bool RecordWorkerDelivery(ISqlSession session, int facility, int material, long quantity)
    {
        var tasks = ReadTasks(session).ToDictionary(task => task.taskId);
        bool changed = false;

        foreach (var task in tasks.Values)
        {
            if (task.claimed || task.failed)
                continue;

            var config = Config.Excel.taskConfig[task.taskId];
            if (config.Condition != "WorkerDelivery" || task.progress >= config.Target)
                continue;

            var order = TaskParameters.Definition(task.taskId);
            if (order.facilityId != facility || order.materialId != material || !DirectorSystem.IsOpen(order, tasks))
                continue;

            long progress = Math.Min(config.Target, task.progress + quantity);
            session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", progress, task.taskId);
            if (progress == config.Target && config.AutoReceive != 0)
                ReceiveTaskReward(session, task.taskId);

            changed = true;
        }

        return changed;
    }

    /// <summary>Learn a skill once while preserving any existing rank.</summary>
    /// <param name="heroId">Persistent unlocked hero identity.</param>
    /// <param name="skillId">Skill in the hero learning catalog.</param>
    /// <returns>Committed rank, or null when learning is not allowed.</returns>
    public SkillResponse StudySkill(int heroId, int skillId)
    {
        return database.Transaction(session =>
        {
            var rows = session.Query("SELECT config,unlocked FROM server_hero WHERE id=?", heroId);
            if (rows.Count == 0 || rows[0].GetInt64("unlocked") == 0)
                return null;

            var character = Config.Excel.characterConfig[Int(rows[0], "config")];
            if (TalentRules.SingleTree(character.ID) || !character.SkillList.Contains(skillId)
                || !Config.Excel.skillConfig.TryGetValue(skillId, out var skill)
                || !Config.Excel.skillAttrConfig.ContainsKey(skill.Attr * 100 + 1))
                return null;

            var ranks = session.Query("SELECT level FROM hero_ranks WHERE hero_id=? AND kind=0 AND id=?",
                heroId, skillId);
            var level = ranks.Count == 0 ? 1 : Int(ranks[0], "level");
            if (ranks.Count == 0)
            {
                session.Execute("INSERT INTO hero_ranks VALUES(?,0,?,1)", heroId, skillId);
                session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
            }

            return new SkillResponse
            {
                heroId = heroId,
                skillId = skillId,
                level = level,
                revision = (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1")
            };
        });
    }

    /// <summary>Complete the current scripted task using its configured target.</summary>
    /// <param name="taskId">Scripted task identity.</param>
    /// <returns>Committed snapshot, or null for a non-scripted task.</returns>
    /// <param name="minute">Completed village minute.</param>
    public TaskResponse FinishTaskTalk(int taskId, long minute = 0)
    {
        if (!Config.Excel.taskConfig.TryGetValue(taskId, out var config))
            return null;

        if (config.Condition == "LearnSkill")
        {
            int skillId = TaskParameters.Read(taskId).skillId;
            bool learned = database.Transaction(session =>
                (long)session.Scalar("SELECT count(*) FROM hero_ranks WHERE kind=0 AND id=? AND level>0", skillId) > 0);
            if (!learned)
                return null;
        }
        else if (config.Condition == "CollectMail")
        {
            var id = TaskParameters.Read(taskId).letterId;
            if (database.Transaction(session =>
                (long)session.Scalar("SELECT count(*) FROM village_mail WHERE id=? AND stage>0", id)) == 0)
                return null;
        }
        else if (config.Condition == "DefendVillage")
        {
            bool won = database.Transaction(session => (long)session.Scalar(
                "SELECT count(*) FROM world_clock c WHERE defense_task=? AND NOT EXISTS"
                + " (SELECT 1 FROM world_monsters m WHERE m.world_id=c.world_id AND defense_member=1)", taskId) > 0);
            if (!won)
                return null;
        }
        else if (config.Condition == "WaitForPeriod")
        {
            if (minute < 0 || !TaskParameters.Read(taskId).IncludesHour((int)(minute / 60 % 24)))
                return null;
        }
        else if (config.Condition != "FinishTalk")
            return null;

        return AdvanceTask(taskId, config.Target);
    }

    /// <summary>Commit progress validated by a server gameplay operation; this is not a client RPC.</summary>
    /// <param name="taskId">Task evaluated by the server gameplay handler.</param>
    /// <param name="progress">Absolute condition progress, not a retry-sensitive increment.</param>
    /// <returns>Committed snapshot, or null when the task cannot advance.</returns>
    public TaskResponse AdvanceTask(int taskId, long progress)
    {
        return database.Transaction(session =>
        {
            var tasks = ReadTasks(session);
            var task = tasks.FirstOrDefault(value => value.taskId == taskId);
            if (task == null || progress < 0)
                return null;

            if (task.claimed)
                return ReadTaskResponse(session);

            if (CurrentTask(tasks) != taskId)
                return null;

            var config = Config.Excel.taskConfig[taskId];
            var rule = TaskParameters.Definition(taskId);
            if (rule.buildFor > 0 || rule.unlockFacilities.Count > 0)
                return null;

            var next = Math.Min(progress, config.Target);
            if (next <= task.progress)
                return ReadTaskResponse(session);

            session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", next, taskId);
            if (next == config.Target && config.AutoReceive != 0)
            {
                ReceiveTaskReward(session, taskId);
                int current = CurrentTask(ReadTasks(session));
                if (current != 0 && TaskParameters.Definition(current).countStock)
                    CountStoredWood(session, current);
                else
                    CompleteSowing(session, current);
            }

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

            return ReadTaskResponse(session);
        });
    }

    /// <summary>Receive a pending reward exactly once in the same transaction as task advancement.</summary>
    /// <param name="taskId">Task to receive.</param>
    /// <returns>Committed snapshot, or null when the reward is not available.</returns>
    public TaskResponse ReceiveTask(int taskId)
    {
        return database.Transaction(session =>
        {
            var tasks = ReadTasks(session);
            var task = tasks.FirstOrDefault(value => value.taskId == taskId);
            if (task == null)
                return null;

            if (task.claimed)
                return ReadTaskResponse(session);

            if (CurrentTask(tasks) != taskId || task.progress < Config.Excel.taskConfig[taskId].Target)
                return null;

            ReceiveTaskReward(session, taskId);
            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

            return ReadTaskResponse(session);
        });
    }

    /// <summary>Commit a nearby facility interaction and consume its configured costs once.</summary>
    /// <param name="request">Authenticated interaction with a logical position.</param>
    /// <returns>Committed snapshot, or null when conditions fail.</returns>
    public TaskResponse InteractTask(ReqTaskInteract request)
    {
        if (request.operation == TaskOperation.LevelClear || request.operation == TaskOperation.LevelGather
            || request.operation == TaskOperation.LevelCargo)
            return ResolveExpedition(request);

        if (request.operation == TaskOperation.Repair)
            return Rebuild(request);

        if (request.operation == TaskOperation.Sow || request.operation == TaskOperation.Harvest
            || request.operation == TaskOperation.DrawWater || request.operation == TaskOperation.WaterPlot)
            return TendPlot(request);

        if (request.operation == TaskOperation.BuyIngredient || request.operation == TaskOperation.MakeProduct
            || request.operation == TaskOperation.BuyProduct)
            return TradeProduct(request);

        if (request.operation == TaskOperation.Collect)
        {
            if (request.facilityId <= 0)
                return null;

            return database.Transaction(session =>
            {
                CollectProduction(session, request.facilityId);

                return ReadOrderResponse(session, request);
            });
        }

        bool repeat = request.operation != TaskOperation.Objective;
        if (!Config.Excel.taskConfig.TryGetValue(request.taskId, out var config))
            return null;

        var parameters = TaskParameters.Read(request.taskId);
        if (parameters.buildFor > 0)
            return null;

        bool hire = request.operation == TaskOperation.HireHero;
        if (hire != parameters.freeHire || hire && config.Condition != "ReceiveFreeHero")
            return null;

        if (!parameters.facilityAction && !parameters.activity
            && config.Condition != "ExtinguishFire" && config.Condition != "Expedition"
            && config.Condition != "TreatGuest" && config.Condition != "AdmitGuest")
            return null;

        if (config.Condition == "ExtinguishFire" && parameters.useBucket)
        {
            var rules = FarmRules.Read();
            if (request.skillId != 0 || request.durationRaw < Oathx.Battle.Maths.f64.FromFloat(rules.pourSeconds).Raw)
                return null;

            parameters.costs.Add(new TaskResource { id = rules.waterId, number = 1 });
        }
        else if (config.Condition == "ExtinguishFire")
        {
            if (request.skillId != parameters.skillId)
                return null;

            var effect = HomeEnvironmentSkill.Read(request.skillId);
            if (effect == null || effect.kind != HomeEnvironmentEffect.Extinguish
                || Oathx.Battle.Maths.f64.FromRaw(request.durationRaw)
                    < Oathx.Battle.Maths.f64.FromFloat(effect.duration))
                return null;
        }
        if ((!repeat || request.operation == TaskOperation.GatherHerb)
            && (parameters.activity || config.Condition == "TreatGuest")
            && request.durationRaw < Oathx.Battle.Maths.f64.FromInt(parameters.clearSeconds + parameters.duration).Raw)
            return null;

        if (parameters.facilityId != request.facilityId
            || !Config.Excel.facilityConfig.TryGetValue(request.facilityId, out var facility))
            return null;

        bool admission = config.Condition == "AdmitGuest" || config.Condition == "TreatGuest";
        var visit = config.Condition == "AdmitGuest" ? TaskParameters.Read(parameters.careTaskId) : parameters;
        bool atDoor = admission && (config.Condition == "AdmitGuest" || !visit.walkOut);
        float targetX = atDoor ? visit.entranceX ?? facility.X : facility.X;
        float targetZ = atDoor ? visit.entranceZ ?? facility.Z : facility.Z;
        if (parameters.joinAtRescue && config.Condition == "ReceiveFreeHero")
        {
            var stand = TaskParameters.Read(parameters.rescueTaskId);
            targetX = stand.standX;
            targetZ = stand.standZ;
            parameters.standRadius = stand.standRadius;
        }

        if (parameters.visitorTaskId != 0 && config.Condition == "ReceiveFreeHero")
        {
            targetX = parameters.standX;
            targetZ = parameters.standZ;
        }

        if (parameters.useItemId > 0)
        {
            if (request.itemId != parameters.useItemId || !ItemUtility.TryGetSkill(request.itemId, out var skill)
                || skill != request.skillId)
                return null;

            var effect = HomeEnvironmentSkill.Read(skill);
            if (effect == null || effect.kind != HomeEnvironmentEffect.FirstAid
                || request.durationRaw < Oathx.Battle.Maths.f64.FromFloat(effect.duration).Raw)
                return null;

            targetX = parameters.standX;
            targetZ = parameters.standZ;
            parameters.costs.Add(new TaskResource { id = request.itemId, number = 1 });
        }

        bool herb = config.Condition == "GatherHerb";
        int flowerSlot = -1;
        if (herb)
        {
            parameters.PreparePickups(profileCreated, request.taskId);
            var point = parameters.NearestPickup(Oathx.Battle.Maths.f64.FromRaw(request.xRaw).Float,
                Oathx.Battle.Maths.f64.FromRaw(request.zRaw).Float);
            flowerSlot = System.Array.IndexOf(parameters.pickupPoints, point);
            targetX = point.x;
            targetZ = point.z;
        }

        var x = Oathx.Battle.Maths.f64.FromRaw(request.xRaw) - Oathx.Battle.Maths.f64.FromFloat(targetX);
        var z = Oathx.Battle.Maths.f64.FromRaw(request.zRaw) - Oathx.Battle.Maths.f64.FromFloat(targetZ);
        var radius = Oathx.Battle.Maths.f64.FromFloat(parameters.standRadius > 0 ? parameters.standRadius
            : herb ? parameters.pickupRadius : atDoor ? 0.75f : facility.Radius);
        // Chapter travel starts on the map. Validate the station, supplies and party in ValidateExpedition.
        bool outside = config.Condition != "Expedition" && x * x + z * z > radius * radius;
        if (outside && parameters.trigger != "HeroDeath")
            return null;

        return database.Transaction(session =>
        {
            if (outside && (long)session.Scalar("SELECT count(*) FROM world_fallen"
                + " WHERE hero_id=(SELECT main_hero_id FROM master_player WHERE pid=1)") == 0)
                return null;

            var tasks = ReadTasks(session);
            var task = tasks.FirstOrDefault(value => value.taskId == request.taskId);
            if (!hire && task == null)
                return null;

            int required = DirectorSystem.RequiredBuilding(parameters, hearth);
            if (required != 0 && (long)session.Scalar(
                "SELECT COUNT(*) FROM world_buildings WHERE building_id=? AND hp_raw<=0", required) != 0)
                return null;

            if (request.operation == TaskOperation.GatherHerb)
            {
                if (!herb || (!task.claimed && CurrentTask(tasks) == request.taskId)
                    || request.revision != (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1"))
                    return null;

                var flower = config.Rewards[0];
                if (session.Execute("INSERT OR IGNORE INTO harvested_flowers VALUES(?,?)", flower.Id, flowerSlot) == 0)
                    return null;

                AddResource(session, flower.Id, flower.Num);
                session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

                return ReadOrderResponse(session, request);
            }

            if (hire)
            {
                if (parameters.openAfter != 0 && !tasks.Any(t => t.taskId == parameters.openAfter && t.claimed))
                    return null;

                if ((long)session.Scalar("SELECT count(*) FROM server_hero WHERE recruit_task_id=?", request.taskId) != 0
                    || request.revision != (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1"))
                    return ReadTaskResponse(session, request.taskId);
            }
            else if (repeat)
            {
                bool purchase = request.operation == TaskOperation.Purchase && config.Condition == "PurchaseItem";
                bool produce = request.operation == TaskOperation.Produce && config.Condition == "ProduceItem"
                    && parameters.duration > 0;
                if (!task.claimed || (!purchase && !produce) || config.Rewards.Count != 1 || config.Rewards[0].Num <= 0)
                    return null;

                if (request.revision != (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1"))
                    return ReadOrderResponse(session, request);
            }
            else
            {
                if (task.claimed || task.progress >= config.Target)
                    return ReadTaskResponse(session, parameters.recruitTaskId);
                if (CurrentTask(tasks) != request.taskId)
                    return null;
            }

            if (config.Condition == "ExtinguishFire" && !parameters.useBucket
                && (long)session.Scalar("SELECT count(*) FROM hero_ranks WHERE kind=0 AND id=? AND level>0",
                    request.skillId) == 0)
                return null;

            if (admission)
            {
                if (visit.facilityId != request.facilityId || !tasks.Any(t => t.taskId == visit.rescueTaskId && t.claimed)
                    || (long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=?",
                        parameters.facilityId) == 0)
                    return null;
            }

            if (config.Condition == "Expedition")
            {
                if (!ValidateExpedition(session, request, parameters))
                    return null;

                if (!string.IsNullOrEmpty(parameters.monsterCargo)
                    && (collectedCargo != (request.expeditionId, request.taskId)
                        || request.collectedMaterialId != parameters.materialId))
                    return null;
            }

            if (parameters.unlockFacilities.Count > 0 && !HasConstructionReceipts(session, parameters))
                return null;

            if (config.Condition == "RepairFacility")
                parameters.costs.Add(new TaskResource
                {
                    id = hearth.resource,
                    number = parameters.repairWood > 0 ? parameters.repairWood : hearth.repairWood
                });

            var costs = parameters.costs.GroupBy(value => value.id)
                .Select(group => new TaskResource
                {
                    id = group.Key,
                    number = group.Sum(value => value.number)
                }).ToArray();
            foreach (var cost in costs)
            {
                var rows = session.Query("SELECT number FROM master_resources WHERE prop_id=?", cost.id);
                long reserve = repeat ? TaskParameters.GetReserve(tasks, cost.id) : 0;
                if (cost.number < 0 || rows.Count == 0 || rows[0].GetInt64("number") - reserve < cost.number)
                    return null;
            }

            if (config.Condition == "TreatGuest")
                session.Execute("UPDATE server_hero SET injured=0 WHERE recruit_task_id=?", parameters.recruitTaskId);

            if (parameters.activity
                && !ApplyActivity(session, request.taskId, config.Condition, parameters))
                return null;

            foreach (var cost in costs)
                session.Execute("UPDATE master_resources SET number=number-? WHERE prop_id=?", cost.number, cost.id);

            if (hire)
            {
                session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

                return ReadTaskResponse(session, request.taskId);
            }

            if (repeat)
            {
                var output = config.Rewards[0];
                if (request.operation == TaskOperation.Purchase)
                    AddResource(session, output.Id, output.Num);
                else
                    QueueProduction(session, request.taskId, parameters.duration, output);

                session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

                return ReadOrderResponse(session, request);
            }

            if (herb)
            {
                int resource = config.Rewards[0].Id;
                if ((long)session.Scalar("SELECT COUNT(*) FROM harvested_flowers WHERE resource=?", resource)
                    >= parameters.pickupPoints.Length)
                    session.Execute("DELETE FROM harvested_flowers WHERE resource=?", resource);

                if (session.Execute("INSERT OR IGNORE INTO harvested_flowers VALUES(?,?)", resource, flowerSlot) == 0)
                    return null;
            }

            long delivered = 0;
            session.Execute("UPDATE master_tasks SET progress=? WHERE task_id=?", config.Target, request.taskId);
            if (config.AutoReceive != 0)
            {
                ReceiveTaskReward(session, request.taskId);
                if (parameters.deliveryProductId != 0)
                {
                    delivered = 1;
                    var product = products.products[parameters.deliveryProductId];
                    if (product.Matches(costs))
                        delivered += DeliverProducts(session, parameters.facilityId, product, ReadTasks(session));
                }

                // Dispatch newly opened requests before returning the next chapter objective.
                if (Config.Excel.taskDirectorConfig.Values.Any(rule =>
                    TaskParameters.Definition(rule.TaskId).openAfter == request.taskId)
                    && ReadWorld(session) is HomeWorldCheckpoint checkpoint)
                    DispatchTasks(session, checkpoint);
            }

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

            if (config.Condition == "ReceiveFreeHero")
            {
                long elapsed = (long)session.Scalar("SELECT COALESCE(MAX(elapsed_raw),0) FROM world_clock");
                StartPayroll(session, statistics.CalendarAt(elapsed).totalMinutes);
            }

            var result = ReadTaskResponse(session, parameters.recruitTaskId);
            result.deliveredPortions = delivered;
            if (config.Condition == "Expedition")
                result.taskId = request.taskId;

            return result;
        });
    }

    /// <summary>Convert the retired rescue dialogue receipt without replaying treatment or paying rewards again.</summary>
    private static void RestoreRescueContract(ISqlSession session)
    {
        const int formerDialogue = 59051;
        int contract = TaskParameters.Definition(formerDialogue).skipIf;
        var rule = TaskParameters.Definition(contract);
        if ((long)session.Scalar("SELECT COUNT(*) FROM master_tasks WHERE task_id=? AND claimed=1", formerDialogue) > 0
            && (long)session.Scalar("SELECT COUNT(*) FROM server_hero WHERE recruit_task_id=?", contract) == 0
            && ApplyActivity(session, contract, Config.Excel.taskConfig[contract].Condition, rule))
        {
            session.Execute("INSERT OR REPLACE INTO master_tasks VALUES(?,?,1)", contract, Config.Excel.taskConfig[contract].Target);
        }

        session.Execute("DELETE FROM master_tasks WHERE task_id=?", formerDialogue);
        session.Execute("DELETE FROM master_tasks WHERE task_id=62004 AND claimed=0"
            + " AND NOT EXISTS(SELECT 1 FROM master_tasks WHERE task_id=62027)");
    }

    /// <summary>Keep equipment, identity and XP. Retired branch ranks are archived and refunded.</summary>
    private static void UpgradeSpecialists(ISqlSession session)
    {
        session.Execute("CREATE TABLE specialist_ranks_v47 AS SELECT * FROM hero_ranks WHERE 0");
        foreach (var role in TalentRules.Contracts.Values.Where(value => value.freeHire))
        {
            session.Execute("DELETE FROM master_tasks WHERE task_id=? AND claimed=0", role.recruitTaskId);
            var rows = session.Query("SELECT * FROM server_hero WHERE recruit_task_id=? AND config<>?",
                role.recruitTaskId, role.heroConfigId);
            foreach (var row in rows)
            {
                var old = ReadHero(session, row);
                var next = LocalServer.CreateHero(old.heroId, role.heroConfigId, old.level);
                session.Execute("INSERT INTO specialist_ranks_v47 SELECT * FROM hero_ranks WHERE hero_id=?", old.heroId);
                session.Execute("DELETE FROM hero_ranks WHERE hero_id=?", old.heroId);
                session.Execute("UPDATE server_hero SET config=? WHERE id=?", role.heroConfigId, old.heroId);
                foreach (var rank in next.talents)
                {
                    int points = old.talents.TryGetValue(rank.Key, out int level) ? level : 0;
                    session.Execute("INSERT INTO hero_ranks VALUES(?,1,?,?)", old.heroId, rank.Key, points);
                }

                foreach (var skill in next.skills)
                    session.Execute("INSERT INTO hero_ranks VALUES(?,0,?,?)", old.heroId, skill.Key,
                        old.skills.TryGetValue(skill.Key, out int level) ? level : skill.Value);
            }
        }
    }

    /// <summary>Keep exploration independent of task receipts and reject skipped rooms.</summary>
    private TaskResponse ResolveExpedition(ReqTaskInteract request)
    {
        if (!Config.Excel.taskConfig.TryGetValue(request.taskId, out var config) || config.Condition != "Expedition")
            return null;

        var rule = TaskParameters.Definition(request.taskId);
        var route = LevelRoute.Load(rule.levelChapter);
        if (request.facilityId != rule.facilityId || request.routeSeed != route.terrain.seed
            || request.levelNumber < 1 || request.levelNumber > route.stages.Count)
            return null;

        return database.Transaction(session =>
        {
            var tasks = ReadTasks(session);
            var mission = tasks.FirstOrDefault(task => task.taskId == request.taskId);
            bool claimed = mission?.claimed == true;
            bool exploring = !claimed && (mission == null || CurrentTask(tasks) != request.taskId);
            if (exploring && (!rule.cargoFromBoss || route.BossContract(request.levelNumber) != request.taskId))
                return null;

            bool building = rule.buildFor > 0 && !claimed;
            if (building && request.levelNumber > rule.levelNumber)
                return null;

            var stage = route.stages[request.levelNumber - 1];
            if (!ValidateExpedition(session, request, rule, stage))
                return null;

            int chapter = rule.levelChapter;
            int reached = (int)(long)session.Scalar("SELECT COALESCE(MAX(cur_level),1) FROM master_chapters "
                + "WHERE chapter_id=? AND route_seed=?", chapter, request.routeSeed);
            if (reached == 1)
            {
                int legacy = tasks.Where(task => task.claimed && Config.Excel.taskConfig[task.taskId].Condition == "Expedition")
                    .Select(task => TaskParameters.Definition(task.taskId))
                    .Where(entry => entry.levelChapter == chapter && entry.type != TaskType.Commission)
                    .Select(entry => entry.levelNumber + 1).DefaultIfEmpty(1).Max();
                reached = Math.Max(reached, legacy);
            }

            if (request.levelNumber > reached && (exploring || request.levelNumber != rule.levelNumber))
                return null;

            if (request.operation == TaskOperation.LevelGather)
                return CollectPlant(session, request, route);

            if (string.IsNullOrEmpty(request.expeditionId))
                return null;

            bool target = request.levelNumber == rule.levelNumber;
            if (request.operation == TaskOperation.LevelCargo)
            {
                if (!building || !target)
                    return null;

                if (mission == null)
                    session.Execute("INSERT INTO master_tasks VALUES(?,0,0)", request.taskId);

                return SaveLevelCargo(session, request);
            }

            bool needsCargo = target && !claimed && !string.IsNullOrEmpty(rule.monsterCargo);
            if (needsCargo && (rule.materialId <= 0 || request.collectedMaterialId != rule.materialId))
                return null;

            if (target && rule.buildFor > 0 && request.collectedMaterialId != 0 && claimed)
                return null;

            bool recovering = false;
            if (building && target)
            {
                var cargo = session.Query("SELECT replacement FROM construction_cargo"
                    + " WHERE task_id=? AND visit=? AND seed=?", request.taskId, request.expeditionId, request.routeSeed);
                if (cargo.Count == 0 || !needsCargo)
                    return null;

                recovering = Int(cargo[0], "replacement") != 0;
            }

            int next = Math.Max(reached, request.levelNumber + 1);
            session.Execute("INSERT OR IGNORE INTO master_chapters(chapter_id,cur_layer,max_layer,cur_level) VALUES(?,1,1,1)", chapter);
            session.Execute("UPDATE master_chapters SET cur_level=?,route_seed=? WHERE chapter_id=?", next, request.routeSeed, chapter);

            var result = new TaskResponse();
            if (stage.encounter != null)
                GrantLevelDrops(session, request, stage, result, recovering);

            if (building && target)
                CompleteConstructionSortie(session, request.taskId, rule, recovering, result);
            else if (needsCargo)
                collectedCargo = (request.expeditionId, request.taskId);

            result.operation = TaskOperation.LevelClear;
            result.chapter = new ChapterData { chapterId = chapter, curLevel = next, routeSeed = request.routeSeed };

            return result;
        });
    }

    /// <summary>Only the baked plant determines the inventory key and yield.</summary>
    /// <param name="session">Current transaction.</param>
    /// <param name="request">Party position and selected cell.</param>
    /// <param name="route">Published chapter.</param>
    /// <returns>New absolute balance or null when the spot cannot be picked.</returns>
    private TaskResponse CollectPlant(ISqlSession session, ReqTaskInteract request, LevelRoute route)
    {
        int cell = request.plotId;
        if (string.IsNullOrEmpty(request.expeditionId) || !route.harvests.TryGetValue(cell, out int resource)
            || resource <= 0 || !TownProducts.current.materials.Any(item => item.id == resource))
            return null;

        float dx = Oathx.Battle.Maths.f64.FromRaw(request.xRaw).Float - (cell % 256 * .5f + .25f);
        float dz = Oathx.Battle.Maths.f64.FromRaw(request.zRaw).Float - (cell / 256 * .5f + .25f);
        float radius = TownProducts.current.forage.radius;
        if (dx * dx + dz * dz > radius * radius)
            return null;

        if (harvestVisit != request.expeditionId)
        {
            harvestVisit = request.expeditionId;
            harvestedCells.Clear();
        }

        if (harvestedCells.Contains(cell))
            return null;

        var result = new TaskResponse { operation = TaskOperation.LevelGather };
        result.resources.Add(resource, AddResource(session, resource, 1));
        harvestedCells.Add(cell);

        return result;
    }

    /// <summary>Check the completed expedition against the configured wave, roster and supply receipt.</summary>
    /// <param name="session">Active settlement transaction.</param>
    /// <param name="request">Returning party and combat outcome.</param>
    /// <param name="parameters">Requirements from the current task.</param>
    /// <returns>Whether the party qualifies for the objective.</returns>
    private static bool ValidateExpedition(ISqlSession session, ReqTaskInteract request, TaskParameters parameters,
        LevelMap map = null)
    {
        map ??= LevelMap.Load(parameters.levelChapter, parameters.levelNumber);
        if (request.operation != TaskOperation.LevelGather
            && (request.defeatedCount <= 0 || request.defeatedCount != map.EnemyCount()))
            return false;

        var party = request.heroIds;
        if (parameters.partySize <= 0 || party == null || party.Length < parameters.minimumParty
            || party.Length > parameters.partySize
            || party.Distinct().Count() != party.Length)
            return false;

        if ((long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=?", request.facilityId) == 0
            || (long)session.Scalar("SELECT count(*) FROM master_tasks WHERE task_id=? AND claimed=1",
                parameters.supplyTaskId) == 0)
            return false;

        var eligible = session.Query("SELECT h.id FROM server_hero h "
            + "JOIN master_tasks t ON t.task_id=h.recruit_task_id AND t.claimed=1 "
            + "WHERE h.unlocked=1 AND h.injured=0 AND h.recruit_task_id>0 "
            + "AND NOT EXISTS(SELECT 1 FROM world_fallen f WHERE f.hero_id=h.id) "
            + "AND h.id<>(SELECT main_hero_id FROM master_player WHERE pid=1)")
            .Select(row => Int(row, "id")).ToHashSet();

        return party.All(eligible.Contains);
    }

    /// <summary>Apply a validated activity within the cost and reward transaction.</summary>
    /// <param name="session">Active task transaction.</param>
    /// <param name="taskId">Task being completed.</param>
    /// <param name="condition">Configured interaction kind.</param>
    /// <param name="parameters">Configured facility and hero requirements.</param>
    /// <returns>Whether all required activity changes were applied.</returns>
    private static bool ApplyActivity(ISqlSession session, int taskId, string condition, TaskParameters parameters)
    {
        if (parameters.requiredFacilityId > 0 && (long)session.Scalar(
            "SELECT count(*) FROM master_facilities WHERE facility_id=?", parameters.requiredFacilityId) == 0)
            return false;

        if (condition == "StockOrder")
            return session.Execute("UPDATE village_order SET stage=?,units=? WHERE stage=? AND letter=?",
                (int)CustomerStage.Stocked, parameters.costs.Sum(item => item.id == parameters.resource ? item.number : 0),
                (int)CustomerStage.Waiting, parameters.orderLetterId) == 1;

        if (condition == "UnlockFacility")
            return parameters.unlockFacilities.Contains(parameters.facilityId)
                && Config.Excel.facilityConfig[parameters.facilityId].UnlockTask == taskId;

        if (condition == "RescueHero" || condition == "GatherHerb")
            return true;

        if (condition == "ReceiveFreeHero")
        {
            bool rescued = parameters.rescueTaskId > 0;
            long available = rescued
                ? (long)session.Scalar("SELECT count(*) FROM master_tasks WHERE task_id=? AND claimed=1",
                    parameters.rescueTaskId)
                : (long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=?",
                    parameters.facilityId);
            if (parameters.recruitTaskId != taskId || available == 0)
                return false;

            bool healed = parameters.careTaskId > 0 && (long)session.Scalar(
                "SELECT count(*) FROM master_tasks WHERE task_id=? AND claimed=1", parameters.careTaskId) > 0;
            if (parameters.careTaskId > 0 && !parameters.joinAtRescue && !healed)
                return false;

            int injured = rescued && !healed ? 1 : 0;
            if (session.Execute("UPDATE server_hero SET injured=? WHERE recruit_task_id=?", injured, taskId) == 0)
            {
                int id = checked((int)(long)session.Scalar("SELECT max(id) FROM server_hero") + 1);
                var hero = LocalServer.CreateHero(id, parameters.heroConfigId, 1);
                hero.unlocked = true;
                InsertHero(session, hero);
                session.Execute("UPDATE server_hero SET recruit_task_id=?,injured=? WHERE id=?", taskId, injured, id);
            }

            return true;
        }

        if ((long)session.Scalar("SELECT count(*) FROM master_facilities WHERE facility_id=?",
            parameters.facilityId) == 0)
            return false;

        if (condition == "TreatHero")
        {
            return session.Execute("UPDATE server_hero SET injured=0 WHERE recruit_task_id=? AND injured=1",
                parameters.recruitTaskId) == 1;
        }

        return condition == "BrewMedicine" || condition == "PurchaseItem" || condition == "ProduceItem"
            || condition == "CallGryphon" || condition == "RecruitWorker";
    }

    /// <summary>Store prepaid orders and their output independently of future recipe changes.</summary>
    /// <param name="session">Migration transaction.</param>
    private static void CreateProductionSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE production_orders(id INTEGER PRIMARY KEY, facility_id INTEGER NOT NULL,"
            + "task_id INTEGER NOT NULL, finish_at INTEGER NOT NULL, output_id INTEGER NOT NULL,"
            + "quantity INTEGER NOT NULL)");
    }

    /// <summary>Append work behind the last order at the same facility.</summary>
    /// <param name="session">Active trade transaction.</param>
    /// <param name="taskId">Validated recipe and facility.</param>
    /// <param name="seconds">Duration of one order.</param>
    /// <param name="output">Committed yield.</param>
    private static void QueueProduction(ISqlSession session, int taskId, int seconds,
        Config.TaskRewards output)
    {
        int facilityId = TaskParameters.Definition(taskId).facilityId;
        long start = ProductionStart(session, facilityId);
        session.Execute("INSERT INTO production_orders(facility_id,task_id,finish_at,output_id,quantity)"
            + " VALUES(?,?,?,?,?)",
            facilityId, taskId, start + seconds * 1000L, output.Id, output.Num);
    }

    /// <summary>Deliver due outputs and remove their receipts in one transaction.</summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="facilityId">Facility to settle, or zero for every facility on login.</param>
    private void CollectProduction(ISqlSession session, int facilityId)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var rows = session.Query("SELECT * FROM production_orders WHERE finish_at<=? AND (?=0 OR facility_id=?)",
            now, facilityId, facilityId);
        foreach (var row in rows)
        {
            int output = Int(row, "output_id");
            long remaining = row.GetInt64("quantity");
            long order = row.GetInt64("id");
            if (Int(row, "task_id") < 0 && remaining > 1)
            {
                long period = products.products[output].seconds * 1000L;
                long due = 1 + (now - row.GetInt64("finish_at")) / period;
                if (due < remaining)
                {
                    AddResource(session, output, due);
                    session.Execute("UPDATE production_orders SET quantity=quantity-?,finish_at=finish_at+? WHERE id=?",
                        due, due * period, order);

                    continue;
                }
            }

            AddResource(session, output, remaining);
            session.Execute("DELETE FROM production_orders WHERE id=?", order);
        }

        if (rows.Count == 0)
            return;

        session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
        if (Config.Excel.taskDirectorConfig.Values.Any(rule =>
            Config.Excel.taskConfig[rule.TaskId].Condition == "UseFood"
            && rows.Any(row => Int(row, "output_id") == TaskParameters.Definition(rule.TaskId).materialId)
            && (long)session.Scalar("SELECT COUNT(*) FROM master_tasks WHERE task_id=?", rule.TaskId) == 0)
            && ReadWorld(session) is HomeWorldCheckpoint checkpoint)
            DispatchTasks(session, checkpoint, supplyOnly: true);
    }

    /// <summary>Supply old saves that accepted a letter before its consumable was added.</summary>
    private void SupplyPendingItems(ISqlSession session)
    {
        // Migration 23 runs before the director and task history tables exist.
        var tasks = session.Query("SELECT task_id,claimed FROM master_tasks")
            .Select(row => (taskId: Int(row, "task_id"), claimed: row.GetInt64("claimed") != 0))
            .Where(value => Config.Excel.taskConfig.ContainsKey(value.taskId)).ToArray();

        foreach (var task in tasks.Where(value => !value.claimed))
        {
            int itemId = TaskParameters.Read(task.taskId).useItemId;
            if (itemId == 0)
                continue;

            bool received = tasks.Any(value => value.claimed
                && Config.Excel.taskConfig[value.taskId].Rewards.Any(reward => reward.Id == itemId));
            if (received)
                session.Execute("INSERT OR IGNORE INTO master_resources VALUES(?,1)", itemId);
        }
    }

    /// <summary>Credit a resource without replacing other balances.</summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="id">Resource identity.</param>
    /// <param name="quantity">Credited quantity.</param>
    /// <returns>New balance.</returns>
    private static long AddResource(ISqlSession session, int id, long quantity)
    {
        var rows = session.Query("SELECT number FROM master_resources WHERE prop_id=?", id);
        long previous = rows.Count == 0 ? 0 : rows[0].GetInt64("number");
        long balance = checked(previous + quantity);
        session.Execute("INSERT OR REPLACE INTO master_resources VALUES(?,?)", id, balance);

        return balance;
    }

    /// <summary>Read all outstanding orders by delivery time.</summary>
    /// <param name="session">Active transaction.</param>
    /// <returns>Pending orders for the player snapshot.</returns>
    private static System.Collections.Generic.List<ProductionData> ReadProduction(ISqlSession session)
    {
        return session.Query("SELECT * FROM production_orders ORDER BY finish_at,id").Select(row => new ProductionData
        {
            taskId = Int(row, "task_id"),
            facilityId = Int(row, "facility_id"),
            finishAt = row.GetInt64("finish_at")
        }).ToList();
    }

    /// <summary>Reserve a destroyed building and consume its wood in the same transaction.</summary>
    /// <param name="request">Selected building and player revision.</param>
    /// <returns>Committed balance, or null if the repair is unavailable.</returns>
    private TaskResponse Rebuild(ReqTaskInteract request)
    {
        if (!Config.Excel.buildingConfig.TryGetValue(request.buildingId, out var building))
            return null;

        return database.Transaction(session =>
        {
            long wood = (long)session.Scalar("SELECT COALESCE(SUM(number),0) FROM master_resources WHERE prop_id=?",
                hearth.resource);
            if (wood < hearth.repairWood
                || request.revision != (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1"))
                return null;

            var site = Config.Excel.facilityConfig.Values.FirstOrDefault(value => value.BuildingId == request.buildingId);
            if (site != null && !ReadFacilities(session).Contains(site.ID))
                return null;

            if (session.Execute("UPDATE world_buildings SET repairing=1 WHERE world_id=? AND building_id=?"
                + " AND hp_raw=0 AND repairing=0", building.WorldId, request.buildingId) != 1)
                return null;

            AddResource(session, hearth.resource, -hearth.repairWood);
            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");

            return ReadOrderResponse(session, request);
        });
    }

    /// <summary>Return changed balances and queues without advancing the active objective.</summary>
    /// <param name="session">Trade transaction.</param>
    /// <param name="request">Order identity.</param>
    /// <returns>Updated player state and facility notification.</returns>
    private TaskResponse ReadOrderResponse(ISqlSession session, ReqTaskInteract request)
    {
        var response = ReadTaskResponse(session);
        response.operation = request.operation;
        response.buildingId = request.buildingId;
        response.taskId = request.taskId;
        response.facilityId = request.facilityId;

        return response;
    }

    /// <summary>Keep recruitment receipts unique without changing any existing hero identity.</summary>
    /// <param name="session">Active migration transaction.</param>
    private static void UpgradeRecruitment(ISqlSession session)
    {
        session.Execute("ALTER TABLE server_hero ADD COLUMN recruit_task_id INTEGER NOT NULL DEFAULT 0");
        session.Execute("ALTER TABLE server_hero ADD COLUMN injured INTEGER NOT NULL DEFAULT 0");
        session.Execute("CREATE UNIQUE INDEX hero_recruit_task ON server_hero(recruit_task_id)"
            + " WHERE recruit_task_id>0");
    }

    /// <summary>Store permanent unlocks separately from building damage snapshots.</summary>
    /// <param name="session">Migration transaction.</param>
    private static void CreateFacilitySchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE master_facilities(facility_id INTEGER PRIMARY KEY)");
    }

    /// <summary>Read committed unlock identities.</summary>
    /// <param name="session">Current transaction.</param>
    /// <returns>Detached facility identities.</returns>
    private static System.Collections.Generic.List<int> ReadFacilities(ISqlSession session)
    {
        return session.Query("SELECT facility_id FROM master_facilities ORDER BY facility_id")
            .Select(row => Int(row, "facility_id")).ToList();
    }

    /// <summary>Add persistent building health without modifying existing world records.</summary>
    /// <param name="session">Migration transaction.</param>
    private static void CreateBuildingSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE world_buildings(world_id INTEGER NOT NULL,building_id INTEGER NOT NULL,"
            + "hp_raw INTEGER NOT NULL CHECK(hp_raw>=0),PRIMARY KEY(world_id,building_id))");
    }

    /// <summary>Preserve earlier worlds while adding the damage random stream.</summary>
    /// <param name="session">Migration transaction.</param>
    private static void UpgradeDamageRandom(ISqlSession session)
    {
        session.Execute("ALTER TABLE world_clock ADD COLUMN damage_random_state INTEGER NOT NULL DEFAULT 0");
    }

    /// <summary>Keep legacy checkpoints while adding the spawn random sequence state.</summary>
    /// <param name="session">Active migration transaction.</param>
    private static void UpgradeWorldRandom(ISqlSession session)
    {
        session.Execute("ALTER TABLE world_clock ADD COLUMN spawn_random_state INTEGER NOT NULL DEFAULT 0");
    }

    /// <summary>Create relational Home checkpoint storage without resetting player data.</summary>
    /// <param name="session">Migration transaction.</param>
    private static void CreateWorldSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE world_clock(world_id INTEGER PRIMARY KEY,elapsed_raw INTEGER NOT NULL)");
        session.Execute("CREATE TABLE world_events(world_id INTEGER NOT NULL,event_id INTEGER NOT NULL,"
            + "last_minute INTEGER NOT NULL,completed INTEGER NOT NULL,PRIMARY KEY(world_id,event_id))");
        session.Execute("CREATE TABLE world_monsters(world_id INTEGER NOT NULL,actor_id INTEGER NOT NULL,"
            + "character_id INTEGER NOT NULL,camp_id INTEGER NOT NULL,x_raw INTEGER NOT NULL,"
            + "y_raw INTEGER NOT NULL,z_raw INTEGER NOT NULL,hp_raw INTEGER NOT NULL,PRIMARY KEY(world_id,actor_id))");
    }

    /// <summary>Preserve whether an invader has completed its village approach.</summary>
    /// <param name="session">Atomic schema migration transaction.</param>
    private static void UpgradeMonsterArrival(ISqlSession session)
    {
        session.Execute("ALTER TABLE world_monsters ADD COLUMN entered_village INTEGER NOT NULL DEFAULT 0");
    }

    /// <summary>Read the current Home checkpoint with its event receipts and monsters.</summary>
    /// <param name="session">Consistent login transaction.</param>
    /// <returns>Saved Home state, or null for a new profile.</returns>
    private static HomeWorldCheckpoint ReadWorld(ISqlSession session)
    {
        var rows = session.Query("SELECT * FROM world_clock ORDER BY world_id LIMIT 1");
        if (rows.Count == 0)
            return null;

        var row = rows[0];

        var statistics = session.Query("SELECT summary FROM player_statistics WHERE world_id=?", Int(row, "world_id"));
        var result = new HomeWorldCheckpoint
        {
            statistics = statistics.Count == 0 ? null
                : Newtonsoft.Json.JsonConvert.DeserializeObject<PlayerStatistics>(statistics[0].GetString("summary")),
            worldId = Int(row, "world_id"),
            elapsedRaw = row.GetInt64("elapsed_raw"),
            lumberWorkRaw = row.GetInt64("lumber_work_raw"),
            killCount = row.GetInt64("kill_count"),
            groundLoot = ReadLoot(row.GetString("ground_loot")),
            defenseTaskId = Int(row, "defense_task"),
            harvestMinutes = Newtonsoft.Json.JsonConvert.DeserializeObject<long[]>(row.GetString("harvest_minutes")),
            nutrition = Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<int, HeroNutrition>>(
                row.GetString("nutrition")),
            nextSiegeMinute = row.GetInt64("next_siege_minute"),
            damageRandomState = checked((uint)row.GetInt64("damage_random_state")),
            spawnRandomState = checked((uint)row.GetInt64("spawn_random_state"))
        };

        result.deaths = ReadDeaths(session, result.worldId);
        foreach (var meal in session.Query("SELECT * FROM world_meals WHERE world_id=?", result.worldId))
            result.meals.Add(Int(meal, "hero_id"), meal.GetInt64("slot"));

        foreach (var care in session.Query("SELECT * FROM world_recovery WHERE world_id=?", result.worldId))
        {
            result.recoveries.Add(new HeroRecovery
            {
                heroId = Int(care, "hero_id"),
                surgery = Int(care, "surgery") != 0,
                ticks = Int(care, "ticks"),
                xRaw = care.GetInt64("x_raw"),
                zRaw = care.GetInt64("z_raw"),
                hpRaw = care.GetInt64("hp_raw")
            });
        }

        foreach (var member in session.Query("SELECT hero_id FROM world_fallen WHERE world_id=? ORDER BY hero_id",
            result.worldId))
            result.fallenHeroes.Add(Int(member, "hero_id"));

        foreach (var value in session.Query("SELECT * FROM world_events WHERE world_id=? ORDER BY event_id",
            result.worldId))
        {
            result.events.Add(new WorldEventCheckpoint
            {
                eventId = Int(value, "event_id"),
                lastMinute = value.GetInt64("last_minute"),
                completed = value.GetInt64("completed") != 0
            });
        }

        foreach (var value in session.Query("SELECT * FROM world_buildings WHERE world_id=? ORDER BY building_id",
            result.worldId))
        {
            result.buildings.Add(new WorldBuildingCheckpoint
            {
                buildingId = Int(value, "building_id"),
                repairing = Int(value, "repairing") != 0,
                hpRaw = value.GetInt64("hp_raw")
            });
        }

        foreach (var value in session.Query("SELECT * FROM world_monsters WHERE world_id=? ORDER BY actor_id",
            result.worldId))
        {
            result.monsters.Add(new WorldMonsterCheckpoint
            {
                actorId = Int(value, "actor_id"),
                characterId = Int(value, "character_id"),
                campId = Int(value, "camp_id"),
                xRaw = value.GetInt64("x_raw"),
                yRaw = value.GetInt64("y_raw"),
                zRaw = value.GetInt64("z_raw"),
                hpRaw = value.GetInt64("hp_raw"),
                targetBuildingId = Int(value, "target_building_id"),
                nightRaider = value.GetInt64("night_raider") != 0,
                defenseMember = value.GetInt64("defense_member") != 0,
                hasEnteredVillage = value.GetInt64("entered_village") != 0
            });
        }

        return result;
    }

    /// <summary>Create task storage without resetting existing player data.</summary>
    /// <param name="session">Schema migration transaction.</param>
    private static void CreateTaskSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE master_tasks(task_id INTEGER PRIMARY KEY,"
            + "progress INTEGER NOT NULL CHECK(progress>=0),claimed INTEGER NOT NULL CHECK(claimed IN(0,1)))");
    }

    /// <summary>Read detached task progress.</summary>
    /// <param name="session">Current transaction.</param>
    /// <returns>Stored task records.</returns>
    private System.Collections.Generic.List<TaskData> ReadTasks(ISqlSession session)
    {
        var tasks = session.Query("SELECT t.*,r.failed IS 0 AS interrupted,COALESCE(r.failed,0) AS failed "
            + ",COALESCE(c.visit,'') AS visit,COALESCE(c.seed,0) AS seed,COALESCE(c.replacement,0) AS replacement,"
            + "COALESCE(c.x_raw,0) AS x_raw,COALESCE(c.z_raw,0) AS z_raw FROM master_tasks t "
            + "LEFT JOIN task_run r ON r.task_id=t.task_id LEFT JOIN construction_cargo c ON c.task_id=t.task_id "
            + "ORDER BY t.task_id").Select(row => new TaskData
        {
            taskId = Int(row, "task_id"),
            cargoOnly = row.GetInt64("replacement") != 0,
            cargoVisit = row.GetString("visit"),
            cargoSeed = Int(row, "seed"),
            cargoXRaw = row.GetInt64("x_raw"),
            cargoZRaw = row.GetInt64("z_raw"),
            progress = row.GetInt64("progress"),
            interrupted = row.GetInt64("interrupted") != 0,
            failed = row.GetInt64("failed") != 0,
            claimed = row.GetInt64("claimed") != 0
        }).ToList();

        // A fallen speaker cannot start the next conversation until the party revives them.
        foreach (var task in tasks)
        {
            if (task.claimed || task.failed || !Config.Excel.taskConfig.TryGetValue(task.taskId, out var dialogue)
                || dialogue.Condition != "FinishTalk" || task.progress >= dialogue.Target)
                continue;

            int speaker = TaskParameters.Definition(task.taskId).senderRecruitId;
            if (speaker > 0)
                task.waitingForNpc = (long)session.Scalar("SELECT COUNT(*) FROM world_fallen f"
                    + " JOIN server_hero h ON h.id=f.hero_id WHERE h.recruit_task_id=?", speaker) > 0;
        }

        if (statistics.night)
        {
            foreach (var task in tasks)
            {
                if (task.claimed || task.failed || !Config.Excel.taskConfig.TryGetValue(task.taskId, out var config)
                    || task.progress >= config.Target)
                    continue;

                var step = TaskParameters.Definition(task.taskId);
                if (!step.requiresNpc || !Config.Excel.facilityConfig.TryGetValue(step.facilityId, out var facility)
                    || facility.NpcCharacterId == 0 || DirectorSystem.WorksAtNight(facility))
                    continue;

                task.waitingForNpc = config.Condition != "CollectMail"
                    || (long)session.Scalar("SELECT count(*) FROM village_mail WHERE id=?", step.letterId) == 0;
            }
        }

        return tasks;
    }

    /// <summary>Include patch state only when sending the village task list to the client.</summary>
    private System.Collections.Generic.List<TaskData> ReadPlayerTasks(ISqlSession session)
    {
        var tasks = ReadTasks(session);
        var progress = tasks.ToDictionary(value => value.taskId);
        var current = CompleteStockTasks(session, progress);

        if (current != null && Config.Excel.taskConfig[current.taskId].Condition == "GatherHerb")
        {
            int resource = Config.Excel.taskConfig[current.taskId].Rewards[0].Id;
            current.harvestedSlots = session.Query("SELECT slot FROM harvested_flowers WHERE resource=?", resource)
                .Select(row => Int(row, "slot")).ToArray();
        }

        return tasks;
    }

    /// <summary>Resolve the first unclaimed configured task.</summary>
    /// <param name="tasks">Current progress records.</param>
    /// <returns>Task identity, or zero after all configured chapters finish.</returns>
    private static int CurrentTask(System.Collections.Generic.List<TaskData> tasks)
    {
        return DirectorSystem.Current(tasks.ToDictionary(value => value.taskId))?.taskId ?? 0;
    }

    /// <summary>Commit configured resource rewards and the receipt together.</summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="taskId">Validated task identity.</param>
    private static void ReceiveTaskReward(ISqlSession session, int taskId)
    {
        var config = Config.Excel.taskConfig[taskId];
        var recipe = TaskParameters.Definition(taskId);
        foreach (var reward in config.Rewards)
        {
            if (config.Condition == "ProduceItem" && recipe.productionSeconds > 0)
                QueueProduction(session, taskId, recipe.productionSeconds, reward);
            else
                AddResource(session, reward.Id, reward.Num);
        }

        if (TaskParameters.Definition(taskId).facilityAction)
        {
            foreach (var id in TaskParameters.Read(taskId).unlockFacilities)
            {
                long added = session.Execute("INSERT OR IGNORE INTO master_facilities VALUES(?)", id);
                var facility = Config.Excel.facilityConfig[id];
                if (added == 0 || !Config.Excel.buildingConfig.TryGetValue(facility.BuildingId, out var building))
                    continue;

                if (facility.Function != "LifeSpring")
                {
                    session.Execute("UPDATE world_buildings SET hp_raw=?,repairing=0 WHERE world_id=? AND building_id=?",
                        Oathx.Battle.Maths.f64.FromFloat(building.MaxHp).Raw, building.WorldId, building.ID);

                    continue;
                }

                session.Execute("INSERT INTO world_buildings(world_id,building_id,hp_raw,repairing) VALUES(?,?,0,1)"
                    + " ON CONFLICT(world_id,building_id) DO UPDATE SET hp_raw=0,repairing=1",
                    building.WorldId, building.ID);
            }
        }

        if (Config.Excel.taskConfig[taskId].Condition == "CollectMail")
        {
            var letter = TaskParameters.Read(taskId);
            if (letter.mailType == VillageMailType.Approval)
                session.Execute("UPDATE village_mail SET stage=3 WHERE id=? AND stage=1", letter.letterId);
        }

        session.Execute("UPDATE master_tasks SET claimed=1 WHERE task_id=?", taskId);
    }

    /// <summary>Read task progress and balances from one committed-operation transaction.</summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="recruitTaskId">Recruitment receipt to refresh, or zero for ordinary tasks.</param>
    /// <returns>Detached task and resource snapshot.</returns>
    private TaskResponse ReadTaskResponse(ISqlSession session, int recruitTaskId = 0)
    {
        var response = new TaskResponse
        {
            revision = (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1"),
            production = ReadProduction(session),
            unlockedFacilities = ReadFacilities(session),
            tasks = ReadPlayerTasks(session)
        };

        if (recruitTaskId > 0)
        {
            var rows = session.Query("SELECT * FROM server_hero WHERE recruit_task_id=?", recruitTaskId);
            if (rows.Count != 0)
                response.hero = ReadHero(session, rows[0]);
        }

        foreach (var row in session.Query("SELECT * FROM master_resources ORDER BY prop_id"))
            response.resources.Add(Int(row, "prop_id"), row.GetInt64("number"));

        return response;
    }

    /// <summary>
    /// Open and migrate storage lazily, releasing failed initialization for a later retry.
    /// </summary>
    /// <param name="createMaster">Defaults used to complete a migrated roster.</param>
    private void EnsureStorage(Func<MasterData> createMaster)
    {
        if (disposed)
            throw new ObjectDisposedException(nameof(DataBaseService));
        if (database != null)
            return;

        database = SqlDatabase.Open(databasePath);
        try
        {
            const int directorSchemaVersion = 25;
            const int businessSchemaVersion = 26;
            const int farmSchemaVersion = 27;
            const int revivalSchemaVersion = 28;
            const int historySchemaVersion = 29;
            const int groveSchemaVersion = 30;
            const int siegeSchemaVersion = 31;
            const int mealSchemaVersion = 32;
            const int professionSchemaVersion = 33;
            const int taskRunSchemaVersion = 34;
            const int schemaVersion = 54;

            if (database.schemaVersion > schemaVersion)
                throw new InvalidOperationException($"Local save version {database.schemaVersion} exceeds supported version {schemaVersion}.");

            database.Migrate(1, CreateSchema);
            database.Migrate(2, CreateAccountSchema);
            database.Migrate(3, session => UpgradeMaster(session, createMaster));
            database.Migrate(4, CreateTaskSchema);
            database.Migrate(5, CreateWorldSchema);
            database.Migrate(6, UpgradeWorldRandom);
            database.Migrate(7, CreateBuildingSchema);
            database.Migrate(8, UpgradeDamageRandom);
            database.Migrate(9, CreateFacilitySchema);
            database.Migrate(10, UpgradeMonsterArrival);
            database.Migrate(11, UpgradeRecruitment);
            database.Migrate(12, CreateProductionSchema);
            database.Migrate(13, CreateBagSchema);
            database.Migrate(14, UpgradeTalentTrees);
            database.Migrate(15, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN lumber_work_raw INTEGER NOT NULL DEFAULT 0");
            });
            database.Migrate(16, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN kill_count INTEGER NOT NULL DEFAULT 0");
            });
            database.Migrate(17, CreateMail);
            database.Migrate(18, CreateCampfire);
            database.Migrate(19, session =>
            {
                session.Execute("ALTER TABLE world_buildings ADD COLUMN repairing INTEGER NOT NULL DEFAULT 0");
            });
            database.Migrate(20, session =>
            {
                session.Execute("CREATE TABLE world_fallen(world_id INTEGER NOT NULL,hero_id INTEGER NOT NULL,"
                    + "PRIMARY KEY(world_id,hero_id))");

                // Older saves retained recruits but could not record village deaths.
                session.Execute("INSERT OR IGNORE INTO master_tasks SELECT ?,0,0 WHERE EXISTS"
                    + "(SELECT 1 FROM server_hero WHERE recruit_task_id>0 AND unlocked=1)", TaskParameters.Bindings()["SpiritGuide"]);
            });
            database.Migrate(21, session =>
            {
                session.Execute("CREATE TABLE world_recovery(world_id INTEGER NOT NULL,hero_id INTEGER NOT NULL,"
                    + "surgery INTEGER NOT NULL,ticks INTEGER NOT NULL,x_raw INTEGER NOT NULL,z_raw INTEGER NOT NULL,"
                    + "hp_raw INTEGER NOT NULL,PRIMARY KEY(world_id,hero_id))");
            });
            database.Migrate(22, CreateOrders);
            database.Migrate(23, SupplyPendingItems);
            database.Migrate(24, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN defense_task INTEGER NOT NULL DEFAULT 0");
                session.Execute("ALTER TABLE world_monsters ADD COLUMN defense_member INTEGER NOT NULL DEFAULT 0");
            });

            database.Migrate(directorSchemaVersion, session =>
            {
                session.Execute("CREATE TABLE task_dispatch(rule_id INTEGER PRIMARY KEY,day INTEGER NOT NULL,"
                    + "minute INTEGER NOT NULL,amount INTEGER NOT NULL)");
            });

            database.Migrate(businessSchemaVersion, session =>
            {
                session.Execute("CREATE TABLE town_shop(facility_id INTEGER PRIMARY KEY,next_visit INTEGER NOT NULL)");
            });

            database.Migrate(farmSchemaVersion, session =>
            {
                session.Execute("CREATE TABLE town_crop(plot_id INTEGER PRIMARY KEY,ready_minute INTEGER NOT NULL)");
            });

            database.Migrate(revivalSchemaVersion, RemovePrematureRequest);
            database.Migrate(historySchemaVersion, session =>
            {
                session.Execute("CREATE TABLE hero_history(recruit_id INTEGER PRIMARY KEY,revived INTEGER NOT NULL)");
            });

            database.Migrate(groveSchemaVersion, session =>
            {
                session.Execute("CREATE TABLE timber_tree(id INTEGER PRIMARY KEY,cuts INTEGER NOT NULL,"
                    + "worker INTEGER NOT NULL,picked INTEGER NOT NULL)");
            });
            database.Migrate(siegeSchemaVersion, session =>
            {
                session.Execute("ALTER TABLE world_monsters ADD COLUMN target_building_id INTEGER NOT NULL DEFAULT 0");
            });
            database.Migrate(mealSchemaVersion, session =>
            {
                session.Execute("CREATE TABLE world_meals(world_id INTEGER NOT NULL,hero_id INTEGER NOT NULL,"
                    + "slot INTEGER NOT NULL,PRIMARY KEY(world_id,hero_id))");
            });
            database.Migrate(professionSchemaVersion, UpgradeProfessions);
            database.Migrate(taskRunSchemaVersion, session =>
            {
                session.Execute("CREATE TABLE task_run(task_id INTEGER PRIMARY KEY,failed INTEGER NOT NULL)");
                session.Execute("CREATE TRIGGER reset_task_run AFTER INSERT ON master_tasks BEGIN "
                    + "DELETE FROM task_run WHERE task_id=NEW.task_id; END");
            });
            database.Migrate(35, session => UpgradeTree(session, Config.Excel.CHAR_WARRIOR, "hero_ranks_v34"));
            database.Migrate(36, session => UpgradeTree(session, Config.Excel.CHAR_ROBBERS, "hero_ranks_v35"));
            database.Migrate(37, session => UpgradeTree(session, Config.Excel.CHAR_PASTOR, "hero_ranks_v36"));
            database.Migrate(38, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN next_siege_minute INTEGER NOT NULL DEFAULT 0");
                session.Execute("ALTER TABLE world_monsters ADD COLUMN night_raider INTEGER NOT NULL DEFAULT 0");
            });
            database.Migrate(39, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN nutrition TEXT NOT NULL DEFAULT '{}'");
            });

            database.Migrate(40, session =>
            {
                session.Execute("ALTER TABLE hero_items ADD COLUMN durability INTEGER NOT NULL DEFAULT 100");
                session.Execute("UPDATE hero_items SET durability=? WHERE hero_id IN"
                    + " (SELECT hero_id FROM world_recovery)", reviveDurability);
            });

            database.Migrate(41, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN harvest_minutes TEXT NOT NULL DEFAULT '[]'");
            });

            database.Migrate(42, session =>
            {
                session.Execute("ALTER TABLE world_clock ADD COLUMN ground_loot TEXT NOT NULL DEFAULT '[]'");
            });

            database.Migrate(43, session =>
            {
                session.Execute("CREATE TABLE harvested_flowers(resource INTEGER,slot INTEGER,PRIMARY KEY(resource,slot))");
            });
            database.Migrate(44, session =>
            {
                session.Execute("CREATE TABLE player_statistics(world_id INTEGER PRIMARY KEY, elapsed_raw INTEGER NOT NULL, summary TEXT NOT NULL)");
            });
            database.Migrate(45, session =>
            {
                session.Execute("ALTER TABLE master_chapters ADD COLUMN route_seed INTEGER NOT NULL DEFAULT 0");
            });
            database.Migrate(46, session =>
            {
                session.Execute("CREATE TABLE hero_wallet(hero_id INTEGER PRIMARY KEY,coins INTEGER NOT NULL CHECK(coins>=0))");
            });
            database.Migrate(47, CreateDeathHistory);
            database.Migrate(48, UpgradeSpecialists);
            database.Migrate(49, RestoreRescueContract);

            database.Migrate(50, session =>
            {
                session.Execute("CREATE TABLE task_pending(task_id INTEGER PRIMARY KEY)");
            });

            database.Migrate(51, session =>
            {
                session.Execute("CREATE TABLE town_accounts(day INTEGER,site INTEGER,units INTEGER NOT NULL,"
                    + "income INTEGER NOT NULL,expenses INTEGER NOT NULL,PRIMARY KEY(day,site))");
            });

            database.Migrate(52, UpgradeConstruction);

            database.Migrate(53, session =>
            {
                session.Execute("ALTER TABLE village_order ADD COLUMN mill_gold INTEGER NOT NULL DEFAULT 0");
            });

            database.Migrate(schemaVersion, session =>
            {
                session.Execute("CREATE TABLE hero_payroll(hero_id INTEGER PRIMARY KEY,day INTEGER NOT NULL,"
                    + "due INTEGER NOT NULL CHECK(due>=0))");
            });
        }
        catch
        {
            database.Dispose();
            database = null;
            throw;
        }
    }

    /// <summary>
    /// Create the single-profile login table within the migration transaction.
    /// </summary>
    /// <param name="session">Active schema migration transaction.</param>
    private static void CreateAccountSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE local_account(pid INTEGER PRIMARY KEY CHECK(pid=1),"
            + "account_id TEXT NOT NULL UNIQUE,tmcreate INTEGER NOT NULL,login_at INTEGER NOT NULL,"
            + "server_id INTEGER NOT NULL CHECK(server_id>0))");
    }

    /// <summary>
    /// Create the normalized single-profile schema.
    /// </summary>
    /// <param name="session">Migration transaction.</param>
    private static void CreateSchema(ISqlSession session)
    {
        session.Execute("CREATE TABLE server_hero(slot INTEGER PRIMARY KEY CHECK(slot=1),"
            + "id INTEGER NOT NULL,config INTEGER NOT NULL,level INTEGER NOT NULL,experience INTEGER NOT NULL,"
            + "unlocked INTEGER NOT NULL,revision INTEGER NOT NULL,"
            + "imported INTEGER NOT NULL,recovered INTEGER NOT NULL)");
        session.Execute("CREATE TABLE hero_ranks(kind INTEGER NOT NULL,id INTEGER NOT NULL,level INTEGER NOT NULL,"
            + "PRIMARY KEY(kind,id))");
        session.Execute("CREATE TABLE hero_items(guid TEXT PRIMARY KEY,part INTEGER NOT NULL UNIQUE,"
            + "config INTEGER NOT NULL,number INTEGER NOT NULL,level INTEGER NOT NULL,quality INTEGER NOT NULL,"
            + "apparel INTEGER NOT NULL,reward_id INTEGER,reward_number INTEGER)");
        CreateItemTables(session);
    }

    /// <summary>
    /// Create ordered item child tables shared by both storage versions.
    /// </summary>
    /// <param name="session">Schema migration transaction.</param>
    private static void CreateItemTables(ISqlSession session)
    {
        session.Execute("CREATE TABLE item_attributes(guid TEXT REFERENCES hero_items(guid),grp INTEGER NOT NULL,"
            + "ordinal INTEGER NOT NULL,attr INTEGER NOT NULL,operation INTEGER NOT NULL,value TEXT NOT NULL,"
            + "entry INTEGER,effect INTEGER,PRIMARY KEY(guid,grp,ordinal))");
        session.Execute("CREATE TABLE item_sockets(guid TEXT REFERENCES hero_items(guid),ordinal INTEGER NOT NULL,"
            + "type INTEGER NOT NULL,value INTEGER NOT NULL,PRIMARY KEY(guid,ordinal))");
        session.Execute("CREATE TABLE item_skills(guid TEXT REFERENCES hero_items(guid),ordinal INTEGER NOT NULL,"
            + "entry INTEGER NOT NULL,effect INTEGER NOT NULL,skill INTEGER NOT NULL,PRIMARY KEY(guid,ordinal))");
        session.Execute("CREATE TABLE item_extensions(guid TEXT REFERENCES hero_items(guid),name TEXT NOT NULL,"
            + "value TEXT NOT NULL,PRIMARY KEY(guid,name))");
    }

    /// <summary>
    /// Upgrade the single hero schema while preserving identities and every item child row.
    /// </summary>
    /// <param name="session">Atomic schema migration transaction.</param>
    /// <param name="createMaster">Defaults for missing locked roster entries and chapters.</param>
    private static void UpgradeMaster(ISqlSession session, Func<MasterData> createMaster)
    {
        var children = new[] { "item_attributes", "item_sockets", "item_skills", "item_extensions" };
        foreach (var table in children)
            session.Execute("ALTER TABLE " + table + " RENAME TO legacy_" + table);

        session.Execute("ALTER TABLE hero_items RENAME TO legacy_items");
        session.Execute("ALTER TABLE hero_ranks RENAME TO legacy_ranks");
        session.Execute("ALTER TABLE server_hero RENAME TO legacy_hero");
        session.Execute("CREATE TABLE master_player(pid INTEGER PRIMARY KEY,vip INTEGER NOT NULL,"
            + "main_hero_id INTEGER NOT NULL,revision INTEGER NOT NULL,imported INTEGER NOT NULL,"
            + "recovered INTEGER NOT NULL)");
        session.Execute("CREATE TABLE master_resources(prop_id INTEGER PRIMARY KEY,number INTEGER NOT NULL)");
        session.Execute("CREATE TABLE master_chapters(chapter_id INTEGER PRIMARY KEY,cur_layer INTEGER NOT NULL,"
            + "max_layer INTEGER NOT NULL,cur_level INTEGER NOT NULL)");
        session.Execute("CREATE TABLE server_hero(id INTEGER PRIMARY KEY,config INTEGER NOT NULL,"
            + "level INTEGER NOT NULL,experience INTEGER NOT NULL,unlocked INTEGER NOT NULL)");
        session.Execute("CREATE TABLE hero_ranks(hero_id INTEGER NOT NULL REFERENCES server_hero(id),"
            + "kind INTEGER NOT NULL,id INTEGER NOT NULL,level INTEGER NOT NULL,PRIMARY KEY(hero_id,kind,id))");
        session.Execute("CREATE TABLE hero_items(guid TEXT PRIMARY KEY,"
            + "hero_id INTEGER NOT NULL REFERENCES server_hero(id),part INTEGER NOT NULL,"
            + "config INTEGER NOT NULL,number INTEGER NOT NULL,level INTEGER NOT NULL,quality INTEGER NOT NULL,"
            + "apparel INTEGER NOT NULL,reward_id INTEGER,reward_number INTEGER,UNIQUE(hero_id,part))");
        CreateItemTables(session);
        session.Execute("INSERT INTO master_player SELECT 1,0,id,revision,imported,recovered FROM legacy_hero");
        session.Execute("INSERT INTO server_hero SELECT id,config,level,experience,unlocked FROM legacy_hero");
        session.Execute("INSERT INTO hero_ranks SELECT hero.id,ranks.kind,ranks.id,ranks.level "
            + "FROM legacy_ranks ranks CROSS JOIN legacy_hero hero");
        session.Execute("INSERT INTO hero_items SELECT item.guid,hero.id,item.part,item.config,item.number,"
            + "item.level,item.quality,item.apparel,item.reward_id,item.reward_number "
            + "FROM legacy_items item CROSS JOIN legacy_hero hero");
        foreach (var table in children)
        {
            session.Execute("INSERT INTO " + table + " SELECT * FROM legacy_" + table);
            session.Execute("DROP TABLE legacy_" + table);
        }

        session.Execute("DROP TABLE legacy_items");
        session.Execute("DROP TABLE legacy_ranks");
        session.Execute("DROP TABLE legacy_hero");
        var existing = session.Query("SELECT id,config FROM server_hero");
        if (existing.Count > 0)
        {
            var defaults = createMaster();
            var identity = existing.Max(row => Int(row, "id"));
            var configurations = existing.Select(row => Int(row, "config")).ToHashSet();
            foreach (var hero in defaults.heros)
            {
                if (configurations.Contains(hero.configurationId))
                    continue;

                hero.heroId = checked(++identity);
                hero.unlocked = false;
                InsertHero(session, hero);
            }

            InsertChapters(session, defaults);
        }
    }

    /// <summary>
    /// Insert the initial player root and all owned progression collections.
    /// </summary>
    /// <param name="session">Login transaction.</param>
    /// <param name="data">Initial complete player data.</param>
    private static void InsertMaster(ISqlSession session, MasterData data)
    {
        session.Execute("INSERT INTO master_player VALUES(?,?,?,?,?,?)", data.pid, data.vip,
            data.mainHeroId, data.revision, data.importedLegacy, data.recoveredFromBackup);
        foreach (var hero in data.heros)
            InsertHero(session, hero);

        foreach (var resource in data.resources)
            session.Execute("INSERT INTO master_resources VALUES(?,?)", resource.Key, resource.Value);

        foreach (var item in data.bag.items)
            InsertItem(session, item, null, 0);

        InsertChapters(session, data);
    }

    /// <summary>
    /// Store the original chapter progression fields.
    /// </summary>
    /// <param name="session">Initialization transaction.</param>
    /// <param name="data">Player chapter defaults.</param>
    private static void InsertChapters(ISqlSession session, MasterData data)
    {
        foreach (var chapter in data.chapters.Values)
            session.Execute("INSERT INTO master_chapters(chapter_id,cur_layer,max_layer,cur_level) VALUES(?,?,?,?)", chapter.chapterId,
                chapter.curLayer, chapter.maxLayer, chapter.curLevel);
    }

    /// <summary>
    /// Remove the former chief-only ice rain grant and align recruits with their hiring templates.
    /// </summary>
    private static void UpgradeProfessions(ISqlSession session)
    {
        session.Execute("DELETE FROM hero_ranks WHERE hero_id IN (SELECT main_hero_id FROM master_player)"
            + " AND kind=0 AND id=16001");

        foreach (var row in session.Query("SELECT * FROM server_hero WHERE recruit_task_id>0"))
        {
            int recruit = Int(row, "recruit_task_id");
            if (!Config.Excel.taskConfig.ContainsKey(recruit))
                continue;

            int template = TaskParameters.Definition(recruit).heroConfigId;
            if (template == 0 || template == Int(row, "config"))
                continue;

            var old = ReadHero(session, row);
            var next = LocalServer.CreateHero(old.heroId, template, old.level);
            foreach (var item in old.equipment.Values)
            {
                if (EquipmentSystem.IsDefault(old, item))
                    DeleteItem(session, item.guid);
                else
                    ReturnItem(session, item);
            }

            session.Execute("UPDATE server_hero SET config=? WHERE id=?", template, old.heroId);
            session.Execute("DELETE FROM hero_ranks WHERE hero_id=?", old.heroId);
            InsertLoadout(session, next);
        }
    }

    /// <summary>
    /// Insert the complete initial graph in the caller transaction.
    /// </summary>
    /// <param name="session">Active transaction.</param>
    /// <param name="hero">Validated progression.</param>
    private static void InsertHero(ISqlSession session, HeroData hero)
    {
        session.Execute("INSERT INTO server_hero(id,config,level,experience,unlocked) VALUES(?,?,?,?,?)",
            hero.heroId, hero.configurationId, hero.level, hero.experience, hero.unlocked);
        InsertLoadout(session, hero);
    }

    /// <summary>Store the class skills, talent slots and equipment without replacing the hero identity.</summary>
    private static void InsertLoadout(ISqlSession session, HeroData hero)
    {
        foreach (var pair in hero.skills)
            session.Execute("INSERT INTO hero_ranks VALUES(?,0,?,?)", hero.heroId, pair.Key, pair.Value);
        foreach (var pair in hero.talents)
            session.Execute("INSERT INTO hero_ranks VALUES(?,1,?,?)", hero.heroId, pair.Key, pair.Value);
        foreach (var pair in hero.equipment)
            InsertItem(session, pair.Value, hero.heroId, pair.Key);
    }

    /// <summary>Store a typed instance in a hero slot or in the shared inventory.</summary>
    private static void InsertItem(ISqlSession session, ItemData item, int? heroId, int part)
    {
        session.Execute("INSERT INTO hero_items(guid,hero_id,part,config,number,level,quality,"
            + "apparel,reward_id,reward_number) VALUES(?,?,?,?,?,?,?,?,?,?)", item.guid, heroId, part,
            item.propId, item.number, item.level, item.quality, item.apparel,
            item.resolvePrice?.resourceId, item.resolvePrice?.number);
        if (item.durability < 100)
            session.Execute("UPDATE hero_items SET durability=? WHERE guid=?", item.durability, item.guid);

        var groups = new[] { item.coreAttrs, item.mainAttrs, item.viceAttrs, item.backAttrs };
        for (var group = 0; group < groups.Length; group++)
        {
            for (var index = 0; index < groups[group].Length; index++)
            {
                var value = groups[group][index];
                session.Execute("INSERT INTO item_attributes VALUES(?,?,?,?,?,?,?,?)", item.guid, group, index,
                    value.attrId, (int)value.type, value.value.ToString(CultureInfo.InvariantCulture),
                    value.entryId, value.effectType);
            }
        }
        for (var index = 0; index < item.slotAttrs.Length; index++)
        {
            var value = item.slotAttrs[index];
            session.Execute("INSERT INTO item_sockets VALUES(?,?,?,?)", item.guid, index, value.type, value.value);
        }
        for (var index = 0; index < item.skillAttrs.Length; index++)
        {
            var value = item.skillAttrs[index];
            session.Execute("INSERT INTO item_skills VALUES(?,?,?,?,?)",
                item.guid, index, value.entryId, value.effectType, value.skillId);
        }
        foreach (var field in item.legacyFields)
            session.Execute("INSERT INTO item_extensions VALUES(?,?,?)", item.guid, field.Key, field.Value);
    }

    /// <summary>
    /// Read the complete player graph from one consistent login transaction.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <returns>Detached player, roster, resource and chapter data.</returns>
    private MasterData Read(ISqlSession session)
    {
        var row = session.Query("SELECT * FROM master_player WHERE pid=1")[0];

        var data = new MasterData
        {
            crops = ReadCrops(session),
            production = ReadProduction(session),
            unlockedFacilities = ReadFacilities(session),
            tasks = ReadPlayerTasks(session),
            bag = ReadBag(session),
            homeWorld = ReadWorld(session),
            pid = Int(row, "pid"),
            vip = Int(row, "vip"),
            mainHeroId = Int(row, "main_hero_id"),
            revision = row.GetInt64("revision"),
            importedLegacy = row.GetInt64("imported") != 0,
            recoveredFromBackup = row.GetInt64("recovered") != 0
        };

        bool resized = false;
        var world = data.homeWorld;
        foreach (var entry in session.Query("SELECT * FROM server_hero ORDER BY id"))
        {
            var hero = ReadHero(session, entry);
            data.heros.Add(hero);
            if (world != null && world.nutrition.TryGetValue(hero.heroId, out var food))
                resized |= food.AdjustCapacity(HeroGrowth.Get(hero.configurationId, hero.level).Capacity);
        }

        if (resized)
        {
            session.Execute("UPDATE world_clock SET nutrition=? WHERE world_id=?",
                Newtonsoft.Json.JsonConvert.SerializeObject(world.nutrition), world.worldId);
        }

        foreach (var entry in session.Query("SELECT * FROM master_resources ORDER BY prop_id"))
            data.resources.Add(Int(entry, "prop_id"), entry.GetInt64("number"));

        foreach (var entry in session.Query("SELECT * FROM master_chapters ORDER BY chapter_id"))
        {
            var chapter = new ChapterData
            {
                chapterId = Int(entry, "chapter_id"),
                curLayer = Int(entry, "cur_layer"),
                maxLayer = Int(entry, "max_layer"),
                curLevel = Int(entry, "cur_level"),
                routeSeed = Int(entry, "route_seed")
            };

            data.chapters.Add(chapter.chapterId, chapter);
        }

        return data;
    }

    /// <summary>
    /// Read one hero's equipment, skills and talents using its persistent identity.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <param name="row">Hero progression row.</param>
    /// <returns>Independent complete hero progression.</returns>
    private static HeroData ReadHero(ISqlSession session, SqlRow row)
    {
        var hero = new HeroData
        {
            heroId = Int(row, "id"),
            recruitTaskId = Int(row, "recruit_task_id"),
            injured = row.GetInt64("injured") != 0,
            configurationId = Int(row, "config"),
            level = Int(row, "level"),
            experience = row.GetInt64("experience"),
            unlocked = row.GetInt64("unlocked") != 0
        };

        foreach (var rank in session.Query("SELECT * FROM hero_ranks WHERE hero_id=? ORDER BY kind,id", hero.heroId))
        {
            var target = rank.GetInt64("kind") == 0 ? hero.skills : hero.talents;
            target.Add(Int(rank, "id"), Int(rank, "level"));
        }

        foreach (var entry in session.Query("SELECT * FROM hero_items WHERE hero_id=? ORDER BY part", hero.heroId))
            hero.equipment.Add(Int(entry, "part"), ReadItem(session, entry));

        return hero;
    }

    /// <summary>
    /// Read typed equipment and every ordered child collection.
    /// </summary>
    /// <param name="session">Consistent read transaction.</param>
    /// <param name="row">Equipment row.</param>
    /// <returns>Independent equipment data.</returns>
    private static ItemData ReadItem(ISqlSession session, SqlRow row)
    {
        var identity = row.GetString("guid");

        var item = new ItemData {
            // Recruitment migration reads the ten original columns before schema 40.
            durability = row.count == 10 ? 100 : Int(row, "durability"),
            guid = identity,
            propId = Int(row, "config"),
            number = Int(row, "number"),
            level = Int(row, "level"),
            quality = Int(row, "quality"),
            apparel = row.GetInt64("apparel") != 0,
            coreAttrs = ReadAttributes(session, identity, 0),
            mainAttrs = ReadAttributes(session, identity, 1),
            viceAttrs = ReadAttributes(session, identity, 2),
            backAttrs = ReadAttributes(session, identity, 3)
        };

        if (!row.IsNull("reward_id"))
            item.resolvePrice = new ItemResource {
                resourceId = Int(row, "reward_id"),
                number = Int(row, "reward_number")
            };
        item.slotAttrs = session.Query("SELECT * FROM item_sockets WHERE guid=? ORDER BY ordinal", identity)
            .Select(value => new ItemSocket { type = Int(value, "type"), value = Int(value, "value") }).ToArray();
        item.skillAttrs = session.Query("SELECT * FROM item_skills WHERE guid=? ORDER BY ordinal", identity)
            .Select(value => new ItemSkillAttribute {
                entryId = Int(value, "entry"),
                effectType = Int(value, "effect"),
                skillId = Int(value, "skill")
            }).ToArray();
        foreach (var field in session.Query("SELECT * FROM item_extensions WHERE guid=? ORDER BY name", identity))
            item.legacyFields.Add(field.GetString("name"), field.GetString("value"));

        return item;
    }

    /// <summary>
    /// Read modifiers preserving decimal text and nullable legacy metadata.
    /// </summary>
    /// <param name="session">Read transaction.</param>
    /// <param name="identity">Item GUID.</param>
    /// <param name="group">Modifier group.</param>
    /// <returns>Ordered detached modifiers.</returns>
    private static ItemAttribute[] ReadAttributes(ISqlSession session, string identity, int group)
    {
        return session.Query("SELECT * FROM item_attributes WHERE guid=? AND grp=? ORDER BY ordinal", identity, group)
            .Select(value => new ItemAttribute {
                attrId = Int(value, "attr"),
                type = (ItemAttributeOperation)Int(value, "operation"),
                value = decimal.Parse(value.GetString("value"), CultureInfo.InvariantCulture),
                entryId = value.IsNull("entry") ? (int?)null : Int(value, "entry"),
                effectType = value.IsNull("effect") ? (int?)null : Int(value, "effect")
            }).ToArray();
    }

    /// <summary>
    /// Read a checked application integer.
    /// </summary>
    /// <param name="row">Result row.</param>
    /// <param name="column">Column name.</param>
    /// <returns>The exact Int32 value.</returns>
    private static int Int(SqlRow row, string column)
    {
        return checked((int)row.GetInt64(column));
    }
}

/// <summary>
/// Detached committed local login metadata.
/// </summary>
public sealed class LocalAccountData
{
    /// <summary>
    /// Stable single-profile player identifier.
    /// </summary>
    public int pid
    { get; set; }

    /// <summary>
    /// Original account creation time in UTC Unix seconds.
    /// </summary>
    public long tmcreate
    { get; set; }

    /// <summary>
    /// Latest successful login time in UTC Unix seconds.
    /// </summary>
    public long loginAt
    { get; set; }

    /// <summary>
    /// Complete player data read within the login transaction.
    /// </summary>
    public MasterData data
    { get; set; }

}
