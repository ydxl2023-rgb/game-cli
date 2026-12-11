using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Observes the real multiple-member development flow without substituting gameplay state.</summary>
public static class MiniwowPartyBattleProbe
{
    /// <summary>Actual runtime state is private and remains owned by its existing components.</summary>
    private const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reads real ownership, saved deployment, the active report and its rendered participants.</summary>
    /// <returns>Detached diagnostic data; no saved or runtime state is changed.</returns>
    public static string Snapshot()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var report = runtime ? Read<FightReport>(runtime, "report") : null;
        var rooms = Object.FindObjectsOfType<BattleLaneView>().Select(room => {
            var lane = Read<FightLane>(room, "formation");
            var actors = Read<Dictionary<int, SkeletonAnimation>>(room, "alliedActors");
            var health = Read<Dictionary<int, int>>(room, "alliedHealth");

            return new {
                lane = lane?.number,
                progress = room.Progress(),
                members = lane?.GetMembers().Select(member => new {
                    member.ownedHeroId,
                    member.instanceId,
                    member.slot,
                    member.modelId,
                    model = actors.TryGetValue(member.instanceId, out var actor) && actor
                        ? AssetDatabase.GetAssetPath(actor.skeletonDataAsset) : null,
                    actualHealth = health.TryGetValue(member.instanceId, out int current) ? (int?)current : null
                }).ToArray()
            };
        }).ToArray();
        var cards = Object.FindObjectsOfType<UIBattleDeploymentHero>().Select(card => {
            var view = (VMBattleDeploymentHero)card.GetVM();

            return new { view.heroId, active = card.gameObject.activeInHierarchy, name = card.name };
        }).ToArray();

        return JsonConvert.SerializeObject(new {
            village = home.village.Snapshot(),
            report,
            finished = runtime && Read<bool>(runtime, "finished"),
            runtime = runtime != null,
            deploymentPages = Object.FindObjectsOfType<UIBattleDeployment>().Length,
            cards,
            rooms
        });
    }

    /// <summary>Clicks the actual visible source card using its owned identity and the existing raycast verifier.</summary>
    /// <param name="heroId">Owned identity displayed by the virtual grid cell.</param>
    /// <returns>Whether the visible native button received the real pointer click.</returns>
    public static bool ClickHero(int heroId)
    {
        var card = Object.FindObjectsOfType<UIBattleDeploymentHero>().Single(item => {
            var view = (VMBattleDeploymentHero)item.GetVM();

            return view.heroId == heroId;
        });

        return MiniwowHospitalProbe.ClickButton(card.GetComponent<Button>());
    }

    /// <summary>Records the actual visible image owners when diagnosing overlap in a live result screen.</summary>
    /// <returns>Current hierarchy paths, source sprites, screen positions and inherited opacity.</returns>
    public static string Graphics()
    {
        return JsonConvert.SerializeObject(Object.FindObjectsOfType<Image>().Select(image => {
            var rect = image.rectTransform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));

            return new {
                path = Hierarchy(image.transform),
                sprite = AssetDatabase.GetAssetPath(image.sprite),
                size = new { x = rect.rect.width, y = rect.rect.height },
                screen = new { x = point.x, y = point.y },
                opacity = image.canvasRenderer.GetInheritedAlpha(),
                color = new { r = image.color.r, g = image.color.g, b = image.color.b, a = image.color.a }
            };
        }).ToArray());
    }

    /// <summary>Reads a component's current full path without searching for or changing a binding.</summary>
    /// <param name="node">Observed component transform.</param>
    /// <returns>The complete current scene hierarchy path.</returns>
    private static string Hierarchy(Transform node)
    {
        var names = new List<string>();
        for (var current = node; current; current = current.parent)
            names.Insert(0, current.name);

        return string.Join("/", names);
    }

    /// <summary>Reads one explicitly reviewed component field without inventing a diagnostic state cache.</summary>
    /// <typeparam name="T">Actual declared field type.</typeparam>
    /// <param name="owner">Existing component owning the value.</param>
    /// <param name="name">Reviewed private field name.</param>
    /// <returns>The component's current value.</returns>
    private static T Read<T>(object owner, string name)
    {
        owner = MiniwowBattleAuthoring.ResolveProbeOwner(owner, name);
        return (T)owner.GetType().GetField(name, fields).GetValue(owner);
    }
}
