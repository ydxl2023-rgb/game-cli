    /// <summary>Capture the Player back buffer and seal a segment at each real size transition.</summary>
    private IEnumerator RecordGame()
    {
        var end = new WaitForEndOfFrame();
        Texture2D frame = null;
        System.Diagnostics.Process encoder = null;
        string clip = null;
        int segment = 0;
        int sample = 0;
        double due = 0;
        using var pts = new StreamWriter(root + "pts.tsv");
        try
        {
            while (true)
            {
                yield return end;

                double now = Time.realtimeSinceStartupAsDouble - start;
                if (now > 7)
                    break;

                int width = Screen.width;
                int height = Screen.height;
                if (!frame || frame.width != width || frame.height != height)
                {
                    if (encoder != null)
                    {
                        FinishCapture(encoder, clip, sample);
                        encoder = null;
                        Destroy(frame);
                    }

                    frame = new Texture2D(width, height, TextureFormat.RGB24, false);
                    clip = $"game-{segment++:000}-{width}x{height}.mp4";
                    sample = 0;
                    due = now;

                    var command = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = @"FFMPEG_PATH",
                        Arguments = "-hide_banner -loglevel error -n -f rawvideo -pixel_format rgb24 "
                            + $"-video_size {width}x{height} -framerate 12 -i pipe:0 -vf vflip -threads 3 "
                            + "-c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p " + root + clip,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true
                    };

                    encoder = System.Diagnostics.Process.Start(command);
                }

                if (now < due)
                    continue;

                frame.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                var rgb = frame.GetRawTextureData();
                encoder.StandardInput.BaseStream.Write(rgb, 0, rgb.Length);
                pts.WriteLine($"{sample}\t{now}\t{Time.frameCount}\t{step}\t{clip}");
                sample++;
                due = Math.Max(now, due + 1d / 12);
            }
        }
        finally
        {
            if (encoder != null)
                FinishCapture(encoder, clip, sample);

            if (frame)
                Destroy(frame);
        }
    }

    /// <summary>Drain and close a single stream before switching dimensions.</summary>
    /// <param name="encoder">Encoder for the current size.</param>
    /// <param name="clip">Local file name.</param>
    /// <param name="sample">Number of submitted frames.</param>
    private void FinishCapture(System.Diagnostics.Process encoder, string clip, int sample)
    {
        encoder.StandardInput.Close();
        encoder.WaitForExit();
        notes.WriteLine($"video\t{clip}\t{sample}\t{encoder.ExitCode}");
        encoder.Dispose();
    }
