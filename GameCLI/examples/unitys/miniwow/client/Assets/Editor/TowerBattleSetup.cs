using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Projects the recovered BossBattleScene and all configured tower combatants.</summary>
public static class TowerBattleSetup
{
    /// <summary>Creates the camera using the common report presentation pipeline.</summary>
    /// <param name="layer">Dungeon battle viewport.</param>
    /// <returns>Native page playback owner.</returns>
    public static ArenaBattlePlayback Build(RectTransform layer)
    {
        return ArenaBattleSetup.BuildDuel(layer, "Library/GameCLI/TowerSystem/battle/",
            "Assets/Data/Widgets/Tower/BossBattleScene.prefab", BindVictory);
    }

    /// <summary>Resolve the original clear cue alongside the shared battle timeline sounds.</summary>
    /// <param name="effects">Tower-only room copy.</param>
    private static void BindVictory(SerializedObject effects)
    {
        const string path = "Assets/Data/Widgets/Tower/RoomClear.wav";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (!clip)
            throw new InvalidDataException(path);

        var keys = effects.FindProperty("soundKeys");
        var clips = effects.FindProperty("soundClips");
        int index = keys.arraySize;
        keys.arraySize = clips.arraySize = index + 1;
        keys.GetArrayElementAtIndex(index).stringValue = "ChestOpen or room clear";
        clips.GetArrayElementAtIndex(index).objectReferenceValue = clip;
        effects.ApplyModifiedPropertiesWithoutUndo();
    }
}
