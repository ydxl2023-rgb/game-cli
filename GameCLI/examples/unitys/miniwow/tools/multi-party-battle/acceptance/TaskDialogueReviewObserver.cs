using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
/// <summary>Independent read observations and explicit duplicate intention boundaries outside Assets.</summary>
public static class TaskDialogueReviewObserver
{
    /// <summary>Reads current actual dialogue content, original sprite and instance count.</summary>
    /// <returns>Detached actual widget values.</returns>
    public static string Snapshot()
    {
        return JsonConvert.SerializeObject(Object.FindObjectsOfType<UIRecruit>().Select(page => new {
            instance = page.GetInstanceID(),
            texts = page.GetComponentsInChildren<Text>().Select(text => new {text.name,text.text}),
            images = page.GetComponentsInChildren<Image>().Select(image => new {image.name,path=image.sprite ? AssetDatabase.GetAssetPath(image.sprite):null})
        }));
    }
    /// <summary>Retries the old completion after page close and the already committed manual reward claim.</summary>
    /// <returns>Actual task state following explicit business boundaries, not pointer proof.</returns>
    public static string RetryBoundaries()
    {
        XPluginUtility.FireEvent(new ReqRecruitContinue());
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId=60321 });
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        return JsonConvert.SerializeObject(new {status=tasks.GetTask(60321).status.ToString(),tasks.GetTask(60321).progress});
    }
}
