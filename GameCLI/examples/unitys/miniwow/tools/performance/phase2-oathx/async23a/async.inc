        StartupTrace.Begin();
        if (assets == null || assets.Length == 0 || !TryGetExcelFields(out var fields))
        {
            complete(false);
            yield break;
        }
        var input = new List<(System.Type type, byte[] bytes)>();
        foreach (var resource in assets)
        {
            if (!(resource is TextAsset asset))
                continue;
            var type = assembly.GetType(GetConfigTypeName(asset.name));
            if (type != null && typeof(Config.IConfigData).IsAssignableFrom(type))
                input.Add((type, asset.bytes));
        }
        StartupTrace.Mark(1);
        var job = System.Threading.Tasks.Task.Run(() =>
        {
            StartupTrace.Worker(true);
#if DELAY_TEST
            System.Threading.Thread.Sleep(4000);
#endif
            var parsed = new Dictionary<string, object>();
            foreach (var entry in input)
            {
                var text = System.Text.Encoding.UTF8.GetString(entry.bytes);
                var row = JsonConvert.DeserializeObject(text, entry.type) as Config.IConfigData;
                if (row == null || string.IsNullOrEmpty(row.GetName()))
                    throw new System.IO.InvalidDataException();
                parsed.Add(row.GetName(), row.GetData());
#if FAILURE_TEST
                if (parsed.Count == 72) throw new InvalidDataException("isolated failure");
#endif
            }
            StartupTrace.Worker(false);
            return parsed;
        });
        while (!job.IsCompleted)
            yield return null;
        if (!running || generation != startupGeneration)
            yield break;
        StartupTrace.Mark(4);
        if (job.IsCanceled || job.IsFaulted)
        {
            if (job.IsFaulted) Debug.LogException(job.Exception);
            complete(false);
            yield break;
        }
        var result = job.Result;
        if (result.Count != fields.Count || result.Any(pair => !fields.TryGetValue(pair.Key, out var field) || !field.FieldType.IsInstanceOfType(pair.Value)))
        {
            complete(false);
            yield break;
        }
        foreach (var pair in result)
            fields[pair.Key].SetValue(null, pair.Value);
        complete(true);
