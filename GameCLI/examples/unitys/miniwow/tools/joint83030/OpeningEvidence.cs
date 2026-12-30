using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

public static class OpeningEvidence
{
    public static string Inspect()
    {
        var opening = Object.FindObjectOfType<HomeOpeningScene>();
        var root = opening.gameObject.scene.GetRootGameObjects();
        var nodes = root.SelectMany(o => o.GetComponentsInChildren<Transform>(true));
        var hp = nodes.Single(x => x.name == "hpBar" && x.parent.name == "HP" && x.parent.parent.name == "OriginalHeroVisual");
        var fill = hp.Find("Foreground").GetComponent<MeshRenderer>();
        var block = new MaterialPropertyBlock();
        fill.GetPropertyBlock(block);
        var sweep = Object.FindObjectOfType<HomeTaskHighlight>();
        var scroll = Object.FindObjectOfType<UIChapterTaskScroll>();
        return JsonConvert.SerializeObject(new {
            frame = Time.frameCount, time = Time.realtimeSinceStartup,
            hp = hp.gameObject.activeInHierarchy, bar = fill.isVisible,
            hero = hp.parent.parent.gameObject.activeInHierarchy,
            progress = block.GetFloat("_Progress"), width = fill.sharedMaterial.mainTexture.width,
            mount = hp.parent.localPosition.y, offset = hp.localPosition.y,
            active = sweep != null, interactive = sweep && sweep.raycastTarget,
            dialogue = Object.FindObjectsOfType<Text>().Where(t => t.isActiveAndEnabled && t.text.Length > 4)
                .Select(t => new {t.name, t.text}),
            scroll = scroll ? scroll.verticalNormalizedPosition : -1f
        });
    }
}
