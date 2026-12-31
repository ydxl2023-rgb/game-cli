using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using UnityEngine;

/// <summary>Render the visitors and the actual timber stock on the delivery pad.</summary>
public sealed partial class HomeDisplayWorld
{
    private readonly Dictionary<int, ActorShape> shoppers = new Dictionary<int, ActorShape>();
    private readonly List<GameObject> timberStack = new List<GameObject>();
    private int visibleLogs;

    /// <summary>Height of one bound layer, seated between the logs below it.</summary>
    private const float timberLayer = 0.365f;

    /// <summary>Top of the visible stack for the worker and customer hand-offs.</summary>
    internal Vector3 timberTop
    {
        get
        {
            int layers = (visibleLogs + 2) / 3;

            return yard + Vector3.up * (0.14f + layers * timberLayer);
        }
    }

    internal void SetTimberStock(long stock)
    {
        int count = (int)System.Math.Min(stock, 12);
        if (visibleLogs == count)
            return;

        while (timberStack.Count < count)
        {
            int index = timberStack.Count;
            var log = Object.Instantiate(pickupHud.Delivery(Config.Excel.RESOURCE_WOOD).prefab,
                timberYard.transform, false);
            log.name = "TimberStock_" + index;
            log.transform.localPosition = new Vector3(0f, 0.14f + index / 3 * timberLayer, (index % 3 - 1) * 0.43f);
            log.transform.localScale *= 0.76f;
            timberStack.Add(log);
        }

        for (int i = 0; i < timberStack.Count; i++)
            timberStack[i].SetActive(i < count);

        visibleLogs = count;
        lumberMill.SetStackTop(timberTop);
    }

    internal void MoveShopper(int id, F64Vector3D point, float speed)
    {
        var view = shoppers[id];
        if (!view.transform.gameObject.activeSelf)
            view.transform.gameObject.SetActive(true);

        view.MoveVisitor(new Vector3(point.X.Float, 0, point.Z.Float), speed);
    }

    internal void HideShopper(int id)
    {
        shoppers[id].transform.gameObject.SetActive(false);
    }

    internal void ShowShopPayment(int id)
    {
        var destination = facilityNpcs[id].transform.position + Vector3.up;
        FlyItem(shoppers[id].transform.position + Vector3.up, destination, false, 70001);
    }
}
