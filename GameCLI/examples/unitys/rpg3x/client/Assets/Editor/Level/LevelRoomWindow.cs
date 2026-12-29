using UnityEditor;

/// <summary>Keep the former menu shortcut on the shared chapter editor.</summary>
public static class LevelRoomWindow
{
    [MenuItem("Rpg3x/LevelRoom")]
    public static void Open()
    {
        LevelMapGenWindow.Open();
    }
}
