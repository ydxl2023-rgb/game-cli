using Newtonsoft.Json;

/// <summary>Home crop and plot coordinates from propConst.</summary>
public sealed class FarmRules
{
    public string crop;
    public int resource;
    public int yieldCount;
    public int growMinutes;
    public int wellId;
    public int waterId;
    public int repairWood;
    public float wellX;
    public float wellZ;
    public float drawSeconds;
    public float pourSeconds;
    public Plot[] plots;

    /// <summary>A missing row denotes ruins. Repaired soil is dry after harvest and wet before sowing.</summary>
    public const long Dry = -1;
    public const long Wet = 0;


    public sealed class Plot
    {
        public float x;
        public float z;
    }

    /// <summary>Read an independent snapshot for each side of the session.</summary>
    public static FarmRules Read()
    {
        return JsonConvert.DeserializeObject<FarmRules>(Config.Excel.propConstById(Config.Excel.CONST_HOME_FARM).Value);
    }
}
