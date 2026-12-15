/// <summary>Collects rendered frame times during delivery without polling the full ledger.</summary>
public static class DeliveryFrames
{
    /// <summary>One timestamp and the submitted balance observed on that frame.</summary>
    private struct Sample
    {
        public int frame;
        public double time;
        public long balance;
    }

    /// <summary>Preallocated storage for a short recording.</summary>
    private static readonly System.Collections.Generic.List<Sample> frames =
        new System.Collections.Generic.List<Sample>(2048);

    /// <summary>Current Home attachment during the recording.</summary>
    private static HomeVillageEntity village;

    /// <summary>Starts after the random outcome closes and Home regains control.</summary>
    public static void Begin()
    {
        UnityEngine.Canvas.willRenderCanvases -= Record;
        frames.Clear();

        var home = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        village = home.village;

        UnityEngine.Canvas.willRenderCanvases += Record;
    }

    /// <summary>Reads only scalar values and never serializes during the presentation.</summary>
    private static void Record()
    {
        int current = UnityEngine.Time.frameCount;
        if (frames.Count >= 2048 || frames.Count > 0 && frames[frames.Count - 1].frame == current)
            return;

        var sample = new Sample
        {
            frame = current,
            time = UnityEngine.Time.realtimeSinceStartupAsDouble,
            balance = village.taxBalance
        };

        frames.Add(sample);
    }

    /// <summary>Stops sampling before serializing the retained observations.</summary>
    /// <returns>Rendered samples ordered by Unity frame.</returns>
    public static string Finish()
    {
        UnityEngine.Canvas.willRenderCanvases -= Record;
        village = null;

        return Newtonsoft.Json.JsonConvert.SerializeObject(frames);
    }
}
