using System.Diagnostics;
using System.Text.Json;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

/// <summary>Updates authored facility coordinates and publishes their exported runtime data.</summary>
internal static class Program
{
    /// <summary>Scene-authored world position and interaction radius.</summary>
    private sealed class Point
    {
        /// <summary>Stable facility identity.</summary>
        public int id { get; set; }
        /// <summary>World X coordinate.</summary>
        public double x { get; set; }
        /// <summary>World Y coordinate.</summary>
        public double y { get; set; }
        /// <summary>World Z coordinate.</summary>
        public double z { get; set; }
        /// <summary>World Y coordinate.</summary>
        /// <summary>World yaw in degrees.</summary>
        public double yaw { get; set; }
        /// <summary>Interaction radius in world units.</summary>
        public double radius { get; set; }
    }

    /// <summary>Synchronize requested facility points.</summary>
    /// <param name="args">Project root and input JSON arguments.</param>
    /// <returns>Zero on success; one when synchronization fails.</returns>
    private static int Main(string[] args)
    {
        string temporary = Path.Combine(Path.GetTempPath(), "oathx-facility-" + Guid.NewGuid().ToString("N"));
        try
        {
            var options = new Dictionary<string, string>();
            for (int i = 0; i < args.Length; i += 2)
                options.Add(args[i], args[i + 1]);

            string root = Path.GetFullPath(options["--project"]);
            var points = JsonSerializer.Deserialize<Point[]>(File.ReadAllText(options["--input"]))!;
            if (points.Length == 0 || points.Select(p => p.id).Distinct().Count() != points.Length)
                throw new InvalidDataException("Supply at least one point with unique facility IDs.");

            foreach (var p in points)
            {
                if (!new[] { p.x, p.y, p.z, p.yaw, p.radius }.All(double.IsFinite) || p.radius <= 0)
                    throw new InvalidDataException("Invalid coordinates or radius for facility " + p.id);
            }

            Directory.CreateDirectory(temporary);
            string input = Path.Combine(temporary, "input");
            string output = Path.Combine(temporary, "output");
            Directory.CreateDirectory(input);
            foreach (string file in Directory.GetFiles(Path.Combine(root, "config"), "*.xlsx"))
                File.Copy(file, Path.Combine(input, Path.GetFileName(file)));

            string workbook = Path.Combine(input, "propFacility.xlsx");
            string source = Path.Combine(root, "config/propFacility.xlsx");
            byte[] snapshot = File.ReadAllBytes(source);
            File.WriteAllBytes(workbook, snapshot);
            UpdateWorkbook(workbook, points);
            Export(root, input, output);
            byte[] json = File.ReadAllBytes(Path.Combine(output, "json/FacilityConfig.bytes"));
            ValidateNames(root, json);
            var files = new Dictionary<string, byte[]>
            {
                [source] = File.ReadAllBytes(workbook),
                [Path.Combine(root, "config/data/json/FacilityConfig.bytes")] = json,
                [Path.Combine(root, "client/Assets/Data/Jsons/Excels/FacilityConfig.bytes")] = json,
                [Path.Combine(root, "config/data/jscode/FacilityConfig.js")] =
                    File.ReadAllBytes(Path.Combine(output, "jscode/FacilityConfig.js"))
            };
            Publish(files, source, snapshot);
            Console.WriteLine("Synchronized " + points.Length + " facility point(s).");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
        finally
        {
            if (Directory.Exists(temporary))
                Directory.Delete(temporary, true);
        }
    }

    /// <summary>Changes only numeric placement cells, locating rows by their ID.</summary>
    /// <param name="path">Staged workbook path.</param>
    /// <param name="points">Requested placement updates.</param>
    private static void UpdateWorkbook(string path, Point[] points)
    {
        using var input = new MemoryStream(File.ReadAllBytes(path));
        using var book = new XSSFWorkbook(input);
        var sheet = book.GetSheet("Facility");
        var header = sheet.GetRow(0);
        var columns = header.Cells.ToDictionary(cell => cell.StringCellValue, cell => cell.ColumnIndex);
        var rows = Enumerable.Range(3, sheet.LastRowNum - 2).Select(sheet.GetRow)
            .Where(row => row != null && row.GetCell(columns["ID"]) != null)
            .ToDictionary(row => Convert.ToInt32(row.GetCell(columns["ID"]).ToString()), row => row);

        foreach (var point in points)
        {
            if (!rows.TryGetValue(point.id, out var row))
                throw new InvalidDataException("Unknown facility ID " + point.id);

            var values = new Dictionary<string, double>
            {
                ["X"] = point.x,
                ["Y"] = point.y,
                ["Z"] = point.z,
                ["Yaw"] = point.yaw,
                ["Radius"] = point.radius
            };
            foreach (var value in values)
                row.GetCell(columns[value.Key], MissingCellPolicy.CREATE_NULL_AS_BLANK).SetCellValue(value.Value);
        }

        using var stream = File.Create(path);
        book.Write(stream, true);
    }

    /// <summary>Runs the existing exporter against isolated copies of every source workbook.</summary>
    /// <param name="root">Product root containing e2cs.</param>
    /// <param name="input">Isolated source directory.</param>
    /// <param name="output">Temporary export directory.</param>
    private static void Export(string root, string input, string output)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var arg in new[]
        {
            "run", "--project", Path.Combine(root, "tools/e2cs/e2cs.csproj"),
            "--", "-i", input, "-o", output, "-n", "Config", "-f", "Config"
        })
            start.ArgumentList.Add(arg);

        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Task.WaitAll(stdout, stderr);
        if (process.ExitCode != 0)
            throw new InvalidOperationException("Configuration export failed:\n" + stdout.Result + stderr.Result);
    }

    /// <summary>Rejects name changes that need a full configuration and language export.</summary>
    /// <param name="root">Product root.</param>
    /// <param name="json">Newly exported facilities.</param>
    private static void ValidateNames(string root, byte[] json)
    {
        string directory = Path.Combine(root, "client/Assets/Data/Jsons/Excels");
        using var previous = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(directory, "FacilityConfig.bytes")));
        using var language = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(directory, "LanguageConfig.bytes")));
        using var updated = JsonDocument.Parse(json);
        foreach (var row in updated.RootElement.GetProperty("data").EnumerateObject())
        {
            string name = row.Value.GetProperty("Name").GetString()!;
            var oldRows = previous.RootElement.GetProperty("data");
            if (!oldRows.TryGetProperty(row.Name, out var old)
                || old.GetProperty("Name").GetString() != name
                || !language.RootElement.GetProperty("data").TryGetProperty(name, out _))
                throw new InvalidDataException("Facility names changed. Run a full configuration export first.");
        }
    }

    /// <summary>Locks all existing outputs before writing and restores originals if publication fails.</summary>
    /// <param name="files">Paths and replacement bytes.</param>
    /// <param name="source">Authored workbook path.</param>
    /// <param name="snapshot">Source bytes captured before export.</param>
    private static void Publish(Dictionary<string, byte[]> files, string source, byte[] snapshot)
    {
        var opened = new List<(FileStream stream, byte[] original, byte[] updated)>();
        try
        {
            foreach (var file in files)
            {
                var stream = new FileStream(file.Key, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                var original = new byte[stream.Length];
                stream.ReadExactly(original);
                opened.Add((stream, original, file.Value));
            }

            var workbook = opened.Single(file => file.stream.Name == Path.GetFullPath(source));
            if (!workbook.original.SequenceEqual(snapshot))
                throw new IOException("Facility workbook changed during export. Retry synchronization.");

            try
            {
                foreach (var file in opened)
                    Write(file.stream, file.updated);
            }
            catch
            {
                foreach (var file in opened)
                    Write(file.stream, file.original);

                throw;
            }
        }
        finally
        {
            foreach (var file in opened)
                file.stream.Dispose();
        }
    }

    /// <summary>Replace contents of an exclusively owned stream.</summary>
    /// <param name="stream">Locked destination.</param>
    /// <param name="bytes">Replacement contents.</param>
    private static void Write(FileStream stream, byte[] bytes)
    {
        stream.Position = 0;
        stream.Write(bytes);
        stream.SetLength(bytes.Length);
        stream.Flush(true);
    }
}


