using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Fixture-only inspection of native tax routes, live deposit times and original report text.</summary>
public static class TaxDeliveryObserver
{
    private static readonly List<object> samples = new List<object>();
    private static Coroutine sampling;

    private static string sourcePrefix;

    public static string TraceBattle(string attemptId)
    {
        samples.Clear();
        sourcePrefix = attemptId + ":";
        sampling = XCoroutine.Run(Observe());
        return attemptId;
    }

    public static string Start()
    {
        samples.Clear();
        sourcePrefix = "fixture-";
        sampling = XCoroutine.Run(Observe());

        // Exercise the real reservation API only in the declared protected fixture.
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var pending = home.village.CapturePendingTaxes();
        if (!pending.Any(entry => entry.heroId == 139 && entry.receiptId.StartsWith("fixture-")))
            return "null";

        bool selected = forge.SelectHero(home.village, 139);
        forge.SelectEquipment(1);
        int result = home.village.ExecuteBlacksmith(forge, BlacksmithAction.Sell, tasks, false);

        return JsonConvert.SerializeObject(new { selected, result, orders = forge.CapturePurchases(), pending });
    }

    public static string Stop()
    {
        if (sampling != null)
            XCoroutine.StopCoroutine(sampling);
        sampling = null;

        return JsonConvert.SerializeObject(samples);
    }

    public static string Report()
    {
        var view = UnityEngine.Object.FindObjectOfType<UIHomeTaxReport>();
        if (!view)
            return "null";

        var labels = view.GetComponentsInChildren<Text>();
        return JsonConvert.SerializeObject(new {
            total = labels.FirstOrDefault(label => label.name == "Total")?.text,
            rows = labels.Where(label => label.name == "Text").Select(label => label.text).ToArray(),
            now = DateTime.UtcNow.Ticks
        });
    }

    private static object Field(object owner, string name)
    {
        return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic
            | BindingFlags.Public).GetValue(owner);
    }

    private static IEnumerator Observe()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tax = Field(Field(runtime, "village"), "tax");
        var routes = (IDictionary)Field(tax, "routes");
        var flights = (IList)Field(tax, "flights");
        while (runtime && samples.Count < 9000)
        {
            var state = (HomeVillageSave)Field(home.village, "state");
            foreach (DictionaryEntry pair in routes)
            {
                var route = pair.Value;
                var key = (string)Field(route, "receiptId");
                if (!key.StartsWith(sourcePrefix))
                    continue;

                var position = home.FindActor((int)Field(route, "actorId")).position;
                var destination = (Vector3)Field(route, "destination");
                var delivery = state.tax.entries[key];
                samples.Add(new {
                    key, frame = Time.frameCount, delta = Time.deltaTime,
                    elapsed = (float)Field(route, "arrivedSeconds"), arrived = (bool)Field(route, "arrived"),
                    distance = Vector3.Distance(position, destination),
                    delivery.submitted, delivery.submittedUtcTicks,
                    reservation = (string)Field(route, "purchaseId"),
                    buyerEquipment = state.blacksmith.equipped.ContainsKey(139) ? state.blacksmith.equipped[139].id : 0,
                    icons = flights.Cast<object>().Where(f => (string)Field(f, "receiptId") == key)
                        .Select(f => (RectTransform)Field(f, "icon")).Where(icon => icon && icon.gameObject.activeInHierarchy)
                        .SelectMany(icon => icon.GetComponentsInChildren<Image>())
                        .Where(image => image.enabled && image.sprite).Select(image => image.sprite.name).ToArray()
                });
            }
            yield return null;
        }
    }
}
