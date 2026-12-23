    /// <summary>Capture only the isolated Player back buffer. Never read a desktop or Editor window.</summary>
    private IEnumerator RecordGame()
    {
        var frameEnd = new WaitForEndOfFrame();
        var frame = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        var rect = new Rect(0, 0, 1080, 1920);
        var config = new System.Diagnostics.ProcessStartInfo
        {
            FileName = @"FFMPEG_PATH",
            Arguments = "-hide_banner -loglevel error -n -f rawvideo -pixel_format rgb24 -video_size 1080x1920 "
                + "-framerate 12 -i pipe:0 -vf vflip -threads 3 -c:v libx264 -preset veryfast -crf 18 "
                + "-pix_fmt yuv420p " + root + "game.mp4",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true
        };
        using (var encoder = System.Diagnostics.Process.Start(config))
        using (var pts = new StreamWriter(root + "pts.tsv"))
        {
            double due = 4;
            int sample = 0;
            while (true)
            {
                yield return frameEnd;
                double now = Time.realtimeSinceStartupAsDouble - start;
                if (now < due)
                    continue;

                if (now > 90)
                    break;

                if (Screen.width != 1080 || Screen.height != 1920)
                {
                    if (sample > 0)
                        throw new InvalidOperationException("Unexpected Player dimensions " + Screen.width + "x" + Screen.height);
                    continue;
                }

                frame.ReadPixels(rect, 0, 0, false);
                var rgb = frame.GetRawTextureData();
                encoder.StandardInput.BaseStream.Write(rgb, 0, rgb.Length);
                pts.WriteLine(sample + "\t" + now + "\t" + Time.frameCount + "\t" + step);
                sample++;
                due = Math.Max(now, due + 1d / 12);
            }
            encoder.StandardInput.Close();
            encoder.WaitForExit();
            notes.WriteLine("video\t" + sample + "\t" + encoder.ExitCode);
        }
        Destroy(frame);
    }
