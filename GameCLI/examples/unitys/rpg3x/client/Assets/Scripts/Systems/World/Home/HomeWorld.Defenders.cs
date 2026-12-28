using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Battle.Maths;
using Oathx.Entity;
using Oathx.Avatar;
using Oathx.Battle.Render;
using UnityEngine;

/// <summary>Deploy healthy recruits from the authoritative roster.</summary>
public sealed partial class HomeWorld
{
    private sealed class Civilian
    {
        public int heroId;

        /// <summary>View key assigned when this recruit is deployed.</summary>
        public int actorId;

        public Animator animator;
        public Transform view;
        public bool armed;
        public bool drawn;
        public bool carryOnBack;
        public AnimatorOverrideController unarmed;
        public Transform right;
        public Transform left;
        public bool staff;
        public TaskParameters patrol;
    }

    /// <summary>Configured counter, item and payment for a successful meal.</summary>
    private TaskParameters mealOffer;

    private readonly Dictionary<int, int> recruits = new Dictionary<int, int>();
    private readonly Dictionary<int, Civilian> civilians = new Dictionary<int, Civilian>();

    /// <summary>Visible meal props keyed by roster identity.</summary>
    private readonly Dictionary<int, SpriteRenderer> dishes = new Dictionary<int, SpriteRenderer>();

    /// <summary>Mirror the simulation action without delaying combat or changing the equipped weapon.</summary>
    private void DisplayMeal(int id, int actorId)
    {
        int recipe = logic.EatingDish(id);
        if (recipe == 0 && dishes.Count == 0)
            return;

        dishes.TryGetValue(id, out var prop);
        if (recipe == 0 || !presentation.TryGetShape(actorId, out var shape)
            || shape.IsAnimatorState(ActorAnimationNames.deadState))
        {
            if (prop)
                Object.Destroy(prop.gameObject);

            dishes.Remove(id);

            return;
        }

        if (!prop)
        {
            if (!Oathx.Widget.UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
                return;

            prop = new GameObject("Meal").AddComponent<SpriteRenderer>();
            prop.sprite = hud.Delivery(recipe).icon;
            prop.transform.SetParent(shape.GetBoneNogPoint("41"), false);
            prop.transform.localScale = Vector3.one * (0.28f / prop.sprite.bounds.size.y / prop.transform.lossyScale.y);
            dishes[id] = prop;
        }

        shape.PlayMeal(presentation.eatingMotion, logic.MealProgress(id));
        if (Camera.main)
            prop.transform.rotation = Camera.main.transform.rotation;
    }

    /// <summary>Each configured peaceful recruit owns an independent stance.</summary>
    private void UpdateCivilian()
    {
        DisplayMeal(hero.heroId, logic.actor.actorId);
        foreach (var person in civilians.Values)
        {
            UpdateStance(person);
            DisplayMeal(person.heroId, person.actorId);
        }
    }

    private void UpdateStance(Civilian person)
    {
        if (!logic.TryGetDefender(person.heroId, out var unit)
            || !presentation.TryGetShape(unit.actorId, out var shape))
            return;

        bool armed = logic.NeedsWeapon(unit);
        if (partnerCutting && person.heroId == partnerHero)
        {
            if (!armed)
                return;

            EndPartnerCut();
        }

        var view = shape.transform;
        bool changed = person.view != view || !person.animator;
        if (changed)
        {
            person.view = view;
            person.animator = view.GetComponentInChildren<Animator>();
            var avatar = view.GetComponentInChildren<XAvatarActor>();
            person.right = avatar.GetBoneNogPoint("41");
            person.left = avatar.GetBoneNogPoint("40");
        }

        var animator = person.animator;
        bool drawing = logic.DrawingWeapon(unit);
        if (changed || person.armed != armed)
        {
            person.armed = armed;
            animator.SetBool(ActorAnimationNames.fight, armed);
            if (drawing)
                animator.CrossFadeInFixedTime(ActorAnimationNames.equipChange, 0.08f, 0, 0f);
            else if (!armed && unit.GetPropertyValue((int)UnitProperty.Hp) > f64.Zero
                && !animator.GetBool(ActorAnimationNames.walk) && !animator.GetBool(ActorAnimationNames.run))
                animator.CrossFadeInFixedTime(ActorAnimationNames.idle, 0.12f);
        }

        bool visible = armed && (!drawing || !changed && person.drawn);
        if (drawing && !visible)
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            visible = state.IsName(ActorAnimationNames.equipChange) && state.normalizedTime >= 0.45f;
        }

        if (!changed && person.drawn == visible)
            return;

        person.drawn = visible;
        shape.SetWeaponMotions(visible, person.unarmed);

        if (person.carryOnBack)
        {
            shape.SetWeaponDrawn(visible, person.right, person.staff ? null : person.left);

            return;
        }

        foreach (Transform item in person.right)
            item.gameObject.SetActive(visible);

        foreach (Transform item in person.left)
            item.gameObject.SetActive(visible);
    }

    /// <summary>Show the dining line only after a portion was deducted.</summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <param name="productId">Product deducted from stock.</param>
    /// <returns>Whether the meal was shown.</returns>
    public bool ShowMeal(int heroId, int productId)
    {
        var meal = System.Array.Find(TownProducts.current.foods, value => value.id == productId);
        var world = inputWorld;
        battleThread.SendInput(() => world.ConsumeProduct(heroId, meal));
        if (!civilians.TryGetValue(heroId, out var person))
            return false;

        presentation.ShowPurchase(person.actorId, mealOffer.facilityId, mealOffer.materialId, mealOffer.currencyId);
        presentation.ShowRecoverySpeech(person.actorId, meal.name + "真香！");

        return true;
    }

    /// <summary>Start treatment for each paid patient and show the fee at the clinic.</summary>
    public bool SupplyPatients(ClinicSale sale)
    {
        var world = inputWorld;
        var runner = battleThread;
        if (world == null || runner == null)
            return false;

        var offer = TaskParameters.Definition(TaskParameters.Bindings()["ClinicSupply"]);
        runner.SendInput(() =>
        {
            foreach (int heroId in sale.patients)
            {
                if (!world.SupplyPatient(heroId) || !world.TryGetDefender(heroId, out var patient))
                    continue;

                int id = patient.actorId;
                int dose = sale.servings[heroId];
                world.ConsumeProduct(heroId, System.Array.Find(TownProducts.current.medicines, item => item.id == dose));
                runner.Dispatch(() => presentation.ShowPurchase(id, offer.facilityId, offer.materialId, sale.income.id, true));
            }
        });

        return true;
    }

    /// <summary>Resolve revival on the simulation thread, including when the leader cannot move.</summary>
    /// <param name="healer">Station selected in the village.</param>
    /// <param name="opening">First introduction during the cemetery quest.</param>
    /// <returns>Whether the input was queued.</returns>
    private bool RequestRevival(Config.Facility healer, bool opening = false)
    {
        var site = new F64Vector3D(ToFixed(healer.X), ToFixed(healer.Y), ToFixed(healer.Z));
        var world = inputWorld;
        var runner = battleThread;
        runner.SendInput(() =>
        {
            int count = world.ReviveHeroes(site);
            runner.Dispatch(() =>
            {
                if (count > 0)
                {
                    var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
                    foreach (var entry in master.GetUnlockHeros())
                        QueueWornOutfit(entry);
                }

                ShowTaskFeedback(count > 0 ? CommonText.Get(Config.Excel.HOME_TEAM_REVIVED, count)
                    : opening ? CommonText.GetConfigured(healer.Name) + "已解锁"
                    : CommonText.Get(Config.Excel.HOME_TEAM_NO_DEAD));
            });
        });

        return true;
    }

    /// <summary>Apply recruitment or treatment after the committed roster reaches Home.</summary>
    /// <param name="joinedTask">Recruitment just accepted for a visible guest.</param>
    private void RefreshDefenders(int joinedTask = 0)
    {
        if (logic == null || logic.state != VirtualWorldState.Running)
            return;

        var master = XEntityManager.GetSingleton().QueryEntity<MasterEntity>();
        foreach (var recruit in master.GetHeros())
        {
            if (!recruit.unlocked || recruit.injured || recruit.recruitTaskId <= 0
                || recruit.heroId == master.mainHeroId || logic.WasDeployed(recruit.heroId))
                continue;

            var task = TaskParameters.Read(recruit.recruitTaskId);
            var site = Config.Excel.facilityConfig[task.facilityId];
            var point = new F64Vector3D(ToFixed(site.X), ToFixed(site.Y), ToFixed(site.Z));
            int guestId = task.visitorTaskId != 0 ? task.visitorTaskId : task.rescueTaskId;
            bool joining = joinedTask == recruit.recruitTaskId && guestId != 0;
            if (joining)
            {
                var guestPoint = presentation.PatientPosition(guestId);
                point = new F64Vector3D(ToFixed(guestPoint.x), ToFixed(guestPoint.y), ToFixed(guestPoint.z));
            }

            var shape = presentation.GetMonsterTemplate(recruit.configurationId);
            var candidate = WorldEventConfiguration.BuildCombatant(recruit, shape);

            F64Vector3D? firstPost = null;
            if (joinedTask == recruit.recruitTaskId && task.patrolX.HasValue && task.patrolZ.HasValue)
                firstPost = new F64Vector3D(ToFixed(task.patrolX.Value), f64.Zero, ToFixed(task.patrolZ.Value));

            if (logic.DeployDefender(recruit.heroId, candidate, point, joining, firstPost, recruit.recruitTaskId))
            {
                recruits[recruit.recruitTaskId] = recruit.heroId;
                civilians[recruit.heroId] = new Civilian
                {
                    heroId = recruit.heroId,
                    patrol = task,
                    staff = candidate.weaponCondition == SkillCastCondition.Staff,
                    carryOnBack = task.peaceful,
                    unarmed = presentation.unarmedControllers[task.heroConfigId]
                };

                if (logic.TryGetDefender(recruit.heroId, out var ally))
                {
                    civilians[recruit.heroId].actorId = ally.actorId;
                    if (joining || firstPost.HasValue)
                    {
                        presentation.joiningActor = ally.actorId;
                        presentation.joiningSpeech = task.speech;
                    }

                    logic.InstallTalents(ally, recruit.Capture().talents);
                }

                QueueWornOutfit(recruit);
            }
        }

        foreach (var person in civilians.Values)
        {
            var task = person.patrol;
            if (task?.patrolBuildings == null || task.patrolBuildings.Length == 0)
                continue;

            if (task.patrolAfter != 0 && master.tasks.GetStatus(task.patrolAfter) != TaskStatus.Claimed)
                continue;

            var hearth = fireRules ?? CampfireRules.Load();
            var route = new List<(int, int, F64Vector3D)>();
            foreach (int id in task.patrolBuildings)
            {
                if (id == hearth.buildingId)
                {
                    route.Add((0, id, new F64Vector3D(ToFixed(hearth.x), f64.Zero, ToFixed(hearth.z))));
                    continue;
                }

                var site = Config.Excel.facilityConfig.Values.FirstOrDefault(value => value.BuildingId == id);
                if (site != null)
                    route.Add((site.ID, id, new F64Vector3D(ToFixed(site.X), ToFixed(site.Y), ToFixed(site.Z))));
                else
                    Debug.LogWarning($"Unknown patrol building {id} for recruitment {task.recruitTaskId}.");
            }

            if (route.Count > 0)
                logic.AssignPatrol(person.heroId, route.ToArray());

            person.patrol = null;
        }
    }
}
