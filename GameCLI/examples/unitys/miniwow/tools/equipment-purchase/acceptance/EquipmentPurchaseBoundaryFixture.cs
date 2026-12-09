using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Declared transient failure/geometry inputs, separate from the read-only evidence sampler.</summary>
public static class EquipmentPurchaseBoundaryFixture
{
    private static HomeEquipmentPurchaseCaption preview;
    private static HomeEquipmentPurchaseView previewOwner;
    private static Vector3 previewWorld;

    /// <summary>Submits a declared concurrency request through the existing aggregate, without pretending it was a pointer.</summary>
    /// <param name="heroId">Actual owned hero currently in the service-priority boundary.</param>
    /// <param name="equipmentId">An instance genuinely forged through the original UI before this boundary.</param>
    /// <returns>The actual quote validation and transient order; no transaction is forced or timed here.</returns>
    public static string ReserveDeclaredConcurrency(int heroId, long equipmentId)
    {
        var entities = XEntityManager.GetSingleton();
        var home = entities.QueryEntity<HomeEntity>();
        var forge = entities.QueryEntity<BlacksmithEntity>();
        if (!forge.SelectHero(home.village, heroId))
            throw new InvalidOperationException("The declared buyer is not actually owned.");
        forge.SelectEquipment(equipmentId);
        int result = home.village.ExecuteBlacksmith(forge, BlacksmithAction.Sell,
            entities.QueryEntity<TaskCollectionEntity>());
        return JsonConvert.SerializeObject(new { declaredAggregateConcurrencyBoundary = true,
            realPointerOrNaturalSourceClaimed = false, result, orders = forge.CapturePurchases() });
    }

    /// <summary>Uses the existing renderer-only visibility API while leaving the logical actor and Shape update enabled.</summary>
    /// <param name="actorId">Exact existing logical world actor.</param>
    /// <param name="visible">Requested display-only state.</param>
    /// <returns>Actual before/after logical values and native visibility.</returns>
    public static string ShowActorRenderer(int actorId, bool visible)
    {
        var actor = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().FindActor(actorId);
        var field = typeof(ActorShape).GetField("actor", BindingFlags.Instance | BindingFlags.NonPublic);
        var shape = UnityEngine.Object.FindObjectsOfType<ActorShape>(true)
            .Single(value => ReferenceEquals(field.GetValue(value), actor));
        Vector3 before = actor.position;
        var phase = actor.phase;
        shape.SetPresentationVisible(visible);
        return JsonConvert.SerializeObject(new { declaredRendererBoundary = true, actorId, visible,
            shapeEnabled = shape.enabled, gameObjectActive = shape.gameObject.activeInHierarchy,
            positionUnchangedByDisplayCall = before == actor.position, phaseUnchangedByDisplayCall = phase == actor.phase });
    }

    /// <summary>Removes only the live test scene's purchase component; no asset or saved field is changed.</summary>
    /// <returns>Exact native component identity; caller must wait for its normal end-of-frame destruction.</returns>
    public static string RemoveLivePurchaseView()
    {
        var view = UnityEngine.Object.FindObjectsOfType<HomeEquipmentPurchaseView>().Single();
        int instance = view.GetInstanceID();
        UnityEngine.Object.Destroy(view);
        return JsonConvert.SerializeObject(new { declaredResourceBoundary = true, instance,
            mechanism = "normal Destroy of this Play scene component; original serialized scene reload restores it",
            productAssetsWritten = false, saveWritten = false });
    }

    /// <summary>Clones the actual authored caption solely for screen geometry, using a recorded real-sale caption.</summary>
    /// <param name="caption">Exact three-line text already observed during a genuine transaction.</param>
    /// <returns>Declared fixture identity; this is not a sale or natural-flow proof.</returns>
    public static string BeginAttributeGeometry(string caption)
    {
        if (preview)
            throw new InvalidOperationException("End the existing visual fixture before creating another.");
        previewOwner = UnityEngine.Object.FindObjectsOfType<HomeEquipmentPurchaseView>().Single();
        var field = typeof(HomeEquipmentPurchaseView).GetField("attributesTemplate",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var source = (HomeEquipmentPurchaseCaption)field.GetValue(previewOwner);
        preview = UnityEngine.Object.Instantiate(source, previewOwner.transform, false);
        preview.name = "ReviewDeclaredAttributeGeometry";
        preview.SetCaption(caption);
        preview.gameObject.SetActive(true);
        previewWorld = UnityEngine.Object.FindObjectsOfType<Transform>().Single(value => value.name == "Point_60002")
            .position + Vector3.up * 2.4f;
        AssemblyReloadEvents.beforeAssemblyReload += EndAttributeGeometry;
        return RefreshAttributeGeometry();
    }

    /// <summary>Uses the product's actual world-projection method after one real viewport update.</summary>
    /// <returns>Native screen corners and actual text fitting, without changing a product VM or business owner.</returns>
    public static string RefreshAttributeGeometry()
    {
        if (!preview || !previewOwner)
            throw new InvalidOperationException("No declared geometry fixture is active.");
        typeof(HomeEquipmentPurchaseView).GetMethod("Place", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(previewOwner, new object[] { (RectTransform)preview.transform, previewWorld });
        Canvas.ForceUpdateCanvases();
        var text = preview.GetComponentInChildren<Text>();
        var corners = new Vector3[4];
        text.rectTransform.GetWorldCorners(corners);
        return JsonConvert.SerializeObject(new { declaredVisualFixture = true, saleOrChapterClaimed = false,
            frame = Time.frameCount, width = Screen.width, height = Screen.height, text.text, text.fontSize,
            text.preferredHeight, rectHeight = text.rectTransform.rect.height,
            minimum = new[] { corners.Min(value => value.x), corners.Min(value => value.y) },
            maximum = new[] { corners.Max(value => value.x), corners.Max(value => value.y) },
            worldMount = new[] { previewWorld.x, previewWorld.y, previewWorld.z } });
    }

    /// <summary>Destroys only the external visual clone and detaches its diagnostic hook.</summary>
    public static void EndAttributeGeometry()
    {
        AssemblyReloadEvents.beforeAssemblyReload -= EndAttributeGeometry;
        if (preview)
        {
            preview.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(preview.gameObject);
        }
        preview = null;
        previewOwner = null;
    }
}
