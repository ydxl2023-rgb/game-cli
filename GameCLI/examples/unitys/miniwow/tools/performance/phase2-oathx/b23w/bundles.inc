        using (var stream = new StreamWriter(root + "bundles" + step + ".tsv"))
        {
            float time = Time.realtimeSinceStartup;
            foreach (var bundle in Oathx.Bundle.Assets.XRes.GetAllAssetBundles())
                stream.WriteLine($"{bundle.entry.name}\t{time}\t{bundle.lastReadTime}\t{bundle.autoReleaseTime}\t{bundle.isDone}\t{bundle.isLoading}\t{bundle.Ref()}\t{bundle.Unused(time)}\t{string.Join(",", bundle.dependencies)}");
        }
