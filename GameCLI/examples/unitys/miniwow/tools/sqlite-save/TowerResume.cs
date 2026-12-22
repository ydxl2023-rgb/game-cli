using System;
using System.IO;
using System.Linq;
using Oathx.Entity;
using Oathx.Widget;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TowerResume
{
    private static int phase;
    private static double next;
    private static HomeVillageEntity village;
    private static long revision;

    static TowerResume()
    {
        if (SessionState.GetBool("MWResume", false))
            EditorApplication.update += Advance;
    }

    public static void Begin()
    {
        if (Application.companyName != "MWStorageIsolated" || !MiniwowStore.isolated
            || !Application.dataPath.StartsWith("D:/MWBuild-20261222/")
            || !File.Exists(Path.Combine(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"),"miniwow.db")))
            throw new InvalidOperationException("Require restored isolated checkpoint.");

        SessionState.SetBool("MWResume", true);
        EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
        EditorApplication.update += Advance;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        EditorApplication.EnterPlaymode();
    }

    private static void Advance()
    {
        if (!EditorApplication.isPlaying)
        {
            if (SessionState.GetBool("MWSettled",false))
                EditorApplication.Exit(0);
            return;
        }

        double now = Time.realtimeSinceStartupAsDouble;
        if (now < next)
            return;

        try
        {
            if (phase == 0)
            {
                if (Time.frameCount < 20 || !UISystem.GetSingleton().TryGetWidget<UILogin>(out var login) || !login.vm)
                    return;

                VillagePerf.Enter();
                phase++;
                next = now + 9;
                return;
            }

            if (phase == 1)
            {
                var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
                village = home.village;
                var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
                var entry = village.ReadTower();
                revision = entry.revision;
                Debug.Log("MW_RESTORED " + revision + " " + entry.pending?.attemptId + " " + tasks.IsClaimed(63826));
                if (!tasks.IsClaimed(63826) || !village.HasTaskReceipt(63826) || entry.pending?.attemptId != "tower:154")
                    throw new InvalidDataException("Unexpected restored state.");

                VillagePerf.Start("resume");
                phase++;
                next = now + 2;
                return;
            }

            if (phase == 2)
            {
                if (!UISystem.GetSingleton().TryGetWidget<UITower>(out var page))
                    throw new Exception("Missing tower view");

                var skip = page.GetComponentsInChildren<Button>().First(button => button.name == "Skip");
                if (!skip.IsInteractable())
                    throw new Exception("Unavailable skip");

                skip.onClick.Invoke();
                Debug.Log("MW_SKIP_CLICK");
                phase++;
                next = now + 5;
                return;
            }

            if (phase == 3)
            {
                Debug.Log("MW_SAMPLE_COUNT " + VillagePerf.Stop());
                var end = village.ReadTower();
                Debug.Log("MW_SETTLED " + end.revision + " " + end.currentId + " " + end.won);
                if (end.pending != null || end.revision != revision + 1 || village.FinishTower(revision))
                    throw new Exception("Invalid settlement or repeated result");

                Debug.Log("MW_REPEAT_REJECTED");
                phase++;
                SessionState.SetBool("MWSettled",true);
                EditorApplication.ExitPlaymode();
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(4);
        }
    }
}
