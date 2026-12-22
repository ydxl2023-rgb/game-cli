using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Oathx.MapGen;
using UnityEditor;
using UnityEngine;

/// <summary>One chapter recipe plus its approved slots. Runtime loads only the selected map.</summary>
[Serializable]
public sealed class LevelChapter
{
    public LevelSettings settings = new LevelSettings();
    public List<int> locked = new List<int>();
    [NonSerialized] public List<LevelMap> maps = new List<LevelMap>();

    public static string Folder(int chapter)
    {
        return $"Assets/Data/Levels/Chapter{chapter:000}";
    }

    public static string FileName(int chapter, int number)
    {
        return $"{Folder(chapter)}/Level{chapter:000}{number:00}.bytes";
    }

    /// <summary>Reopen approved bytes, including independently rerolled slots.</summary>
    public static LevelChapter Load(int chapter)
    {
        string path = Folder(chapter) + "/Chapter.json";
        if (!File.Exists(path))
            return new LevelChapter { settings = new LevelSettings { chapter = chapter, chapterName = $"第 {chapter} 章" } };

        var result = JsonUtility.FromJson<LevelChapter>(File.ReadAllText(path));
        result.maps = new List<LevelMap>();
        for (int i = 1; i <= result.settings.count; i++)
        {
            var map = JsonUtility.FromJson<LevelMap>(File.ReadAllText(FileName(chapter, i)));
            if (map.version != 1 || map.chapter != chapter || map.number != i)
                throw new InvalidDataException($"关卡数据与章节不匹配：{chapter}-{i}");

            result.maps.Add(map);
        }

        return result;
    }

    /// <summary>Generate into a new list so failed attempts never discard the previous chapter.</summary>
    public void Generate()
    {
        if (locked.Any(slot => slot > settings.count))
            throw new InvalidOperationException("请先解锁超出新关卡数量的关卡。");

        var approved = maps.Where(map => locked.Contains(map.number)).ToDictionary(map => map.number);
        maps = LevelGenerator.Chapter(settings, approved);
    }

    /// <summary>Validate navigation and references against the actual character export.</summary>
    public int Validate()
    {
        if (maps.Count != settings.count || maps.Any(map => map.chapter != settings.chapter))
            throw new InvalidOperationException("请先生成当前章节。");

        var file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/Jsons/Excels/CharacterConfig.bytes");
        var characters = JsonConvert.DeserializeObject<Config.CharacterConfig>(file.text).data;
        var checkedIds = new HashSet<int>();
        var layouts = new HashSet<string>();
        int paths = 0;
        foreach (var map in maps)
        {
            if (!layouts.Add(map.terrain.cells))
                throw new InvalidDataException($"第 {map.number} 关地图重复。");

            foreach (var actor in map.camps.SelectMany(camp => camp.monsters))
            {
                if (!checkedIds.Add(actor.characterId))
                    continue;

                if (!characters.TryGetValue(actor.characterId, out var config)
                    || !AssetDatabase.LoadAssetAtPath<GameObject>(config.Skeleton))
                    throw new InvalidDataException($"找不到怪物模型 {actor.characterId}");
            }

            paths += MapGen.Validate(map.terrain, map.Destinations());
        }

        return paths;
    }

    /// <summary>Write only the selected chapter and never rewrite an unchanged approved slot.</summary>
    public void Export()
    {
        Validate();
        string folder = Folder(settings.chapter);
        Directory.CreateDirectory(folder);
        foreach (var map in maps)
        {
            string path = FileName(map.chapter, map.number);
            string json = JsonUtility.ToJson(map);
            if (!File.Exists(path) || File.ReadAllText(path) != json)
                File.WriteAllText(path, json);
        }

        File.WriteAllText(folder + "/Chapter.json", JsonUtility.ToJson(this, true));
        AssetDatabase.Refresh();
    }
}
