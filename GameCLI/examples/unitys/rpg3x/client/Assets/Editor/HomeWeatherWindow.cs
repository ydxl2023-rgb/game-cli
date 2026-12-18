using Oathx.Battle;
using UnityEditor;
using UnityEngine;

/// <summary>Preview precipitation without advancing Home time or triggering world events.</summary>
public sealed class HomeWeatherWindow : EditorWindow
{
    /// <summary>Only the displayed season and minute are substituted.</summary>
    private readonly WorldTimeConfigure calendar = new WorldTimeConfigure { daysPerMonth = 1 };

    /// <summary>Selected season.</summary>
    private WorldSeason season = WorldSeason.Winter;

    /// <summary>Minute of day for manual scrubbing.</summary>
    private int minute = 630;

    /// <summary>Open the Home preview from the scene tools menu.</summary>
    [MenuItem("Rpg3x/Home/天气预览")]
    private static void Open()
    {
        GetWindow<HomeWeatherWindow>("天气预览");
    }

    /// <summary>Use world time again when the window is closed.</summary>
    private void OnDisable()
    {
        HomeWeather.preview = null;
    }

    /// <summary>Switch the preview to a specific seasonal minute.</summary>
    /// <param name="value">Target season.</param>
    /// <param name="minutes">Local time in minutes.</param>
    private void ShowWeather(WorldSeason value, int minutes)
    {
        season = value;
        minute = minutes;
        HomeWeather.preview = new WorldTime((int)season * 3 * 1440 + minute, calendar);
    }

    /// <summary>Offer snapshots and a full-day weather scrubber while playing.</summary>
    private void OnGUI()
    {
        EditorGUILayout.HelpBox("进入 Home 后使用。仅预览天气，不改变游戏时间、光照或存档。关闭窗口恢复自动天气。", MessageType.Info);
        using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("春季"))
                ShowWeather(WorldSeason.Spring, 1060);

            if (GUILayout.Button("夏季"))
                ShowWeather(WorldSeason.Summer, 1060);

            if (GUILayout.Button("秋季"))
                ShowWeather(WorldSeason.Autumn, 1060);

            if (GUILayout.Button("冬季"))
                ShowWeather(WorldSeason.Winter, 1060);

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("小雨"))
                ShowWeather(WorldSeason.Spring, 513);

            if (GUILayout.Button("大雨"))
                ShowWeather(WorldSeason.Summer, 915);

            if (GUILayout.Button("雨后"))
                ShowWeather(WorldSeason.Summer, 995);

            if (GUILayout.Button("变干"))
                ShowWeather(WorldSeason.Summer, 1027);

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("初雪"))
                ShowWeather(WorldSeason.Winter, 479);

            if (GUILayout.Button("大雪"))
                ShowWeather(WorldSeason.Winter, 633);

            if (GUILayout.Button("积雪"))
                ShowWeather(WorldSeason.Winter, 749);

            if (GUILayout.Button("融雪"))
                ShowWeather(WorldSeason.Winter, 868);

            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();
            season = (WorldSeason)EditorGUILayout.EnumPopup("季节", season);
            minute = EditorGUILayout.IntSlider($"时间  {minute / 60:00}:{minute % 60:00}", minute, 0, 1439);
            if (EditorGUI.EndChangeCheck())
                ShowWeather(season, minute);

            if (GUILayout.Button("恢复自动天气"))
                HomeWeather.preview = null;

            EditorGUILayout.LabelField(HomeWeather.preview.HasValue ? "当前为手动预览" : "当前跟随游戏时间");
        }
    }
}
