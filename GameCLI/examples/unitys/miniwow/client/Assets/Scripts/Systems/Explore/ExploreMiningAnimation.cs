using Spine;

/// <summary>Original Miniwow mining cycle authored for hero_20058, whose supplied skeleton omits mining.</summary>
public static class ExploreMiningAnimation
{
    /// <summary>Seconds from recovery through anticipation, impact and follow-through.</summary>
    private static readonly float[] times = { 0, .12f, .27f, .39f, .46f, .54f, .60f, .65f, .69f, .76f, .87f, 1f };

    /// <summary>Builds a view-local track without modifying shared skeleton data or other heroes.</summary>
    /// <param name="data">The explorer's loaded hero_20058 data.</param>
    /// <returns>Looping one-second mining performance using the native pickaxe slot.</returns>
    public static Animation Create(SkeletonData data)
    {
        var tracks = new ExposedList<Timeline>();
        Attach(tracks, data, "武器", null);
        Attach(tracks, data, "武器2", null);
        Attach(tracks, data, "chutou", "chutou");

        var hips = data.FindBone("bone");
        var weight = new TranslateTimeline(times.Length, 0, hips.Index);
        float[] drop = { 0, .03f, 0, -.035f, -.04f, .01f, .11f, .19f, .20f, .145f, .06f, 0 };
        for (int i = 0; i < times.Length; i++)
            weight.SetFrame(i, times[i], drop[i] * hips.Y * .55f, -drop[i] * hips.Y);
        tracks.Add(weight);

        // Torso, gaze and counterbalancing arm.
        Rotate(tracks, data, "bone2", -4, -2, 5, 9, 10, 4, -8, -18, -20, -16, -9, -4);
        Rotate(tracks, data, "bone5", 2, 0, -8, -14, -15, -11, -2, 5, 4, 3, 3, 2);
        Rotate(tracks, data, "bone17", 3, 9, 18, 20, 18, 2, -15, -24, -23, -16, -6, 3);
        Rotate(tracks, data, "bone18", 6, 12, 20, 24, 22, 15, 7, 1, -2, -3, 1, 6);

        // Shoulder leads the swing. The wrist releases just before contact.
        Rotate(tracks, data, "bone14", 19, 31, 59, 69, 71, 70, 63, 47, 44, 48, 33, 19);
        Rotate(tracks, data, "bone15", 8, 10, 11, 7, 6, 7, 3, -12, -13, -9, 0, 8);
        Rotate(tracks, data, "bone16", -30, -35, -41, -32, -29, -43, -58, -48, -44, -48, -43, -30);
        Rotate(tracks, data, "bone21", -2, -5, -9, -5, 0, 6, 12, 17, 16, 7, -1, -2);
        Rotate(tracks, data, "bone45", 2, 5, 9, 5, 0, -6, -12, -17, -16, -7, 1, 2);
        Rotate(tracks, data, "bone34", 0, 3, 6, 4, 2, -3, -9, -15, -12, 4, 5, 0);

        return new Animation("mining", tracks, times[times.Length - 1]);
    }

    /// <summary>Keys one attachment for the duration of this track.</summary>
    /// <param name="tracks">Timelines belonging to the local cycle.</param>
    /// <param name="data">Source skeleton layout.</param>
    /// <param name="slot">Original slot name.</param>
    /// <param name="name">Attachment to show, or null to hide the equipped blade.</param>
    private static void Attach(ExposedList<Timeline> tracks, SkeletonData data, string slot, string name)
    {
        var timeline = new AttachmentTimeline(1, data.FindSlot(slot).Index);
        timeline.SetFrame(0, 0, name);
        tracks.Add(timeline);
    }

    /// <summary>Keys local rotations relative to the authored setup pose.</summary>
    /// <param name="tracks">Timelines belonging to the local cycle.</param>
    /// <param name="data">Source skeleton layout.</param>
    /// <param name="bone">Original bone name.</param>
    /// <param name="angles">Local angles in degrees at each sample.</param>
    private static void Rotate(ExposedList<Timeline> tracks, SkeletonData data, string bone, params float[] angles)
    {
        var timeline = new RotateTimeline(times.Length, 0, data.FindBone(bone).Index);
        for (int i = 0; i < times.Length; i++)
            timeline.SetFrame(i, times[i], angles[i]);
        tracks.Add(timeline);
    }
}
