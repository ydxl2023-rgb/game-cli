    private void NativeCensus()
    {
        using (var file = new StreamWriter(root+"native"+step+".tsv"))
        {
            foreach (var page in Resources.FindObjectsOfTypeAll<UIHero>())
            {
                var go = page.gameObject;
                file.WriteLine($"hero\t{go.GetInstanceID()}\t{page.GetInstanceID()}\t{go.scene.IsValid()}\t{go.activeInHierarchy}\t{go.GetComponentsInChildren<Transform>(true).Length}\t{go.hideFlags}\t{go.name}");
            }
            foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
                file.WriteLine($"sprite\t{sprite.GetInstanceID()}\t{(sprite.texture ? sprite.texture.GetInstanceID() : 0)}\t{sprite.hideFlags}\t{sprite.name}");
            foreach (var texture in Resources.FindObjectsOfTypeAll<Texture2D>())
                file.WriteLine($"texture\t{texture.GetInstanceID()}\t{Profiler.GetRuntimeMemorySizeLong(texture)}\t{texture.hideFlags}\t{texture.name}");
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (!go.scene.IsValid() && !go.transform.parent)
                    file.WriteLine($"root\t{go.GetInstanceID()}\t{go.GetComponentsInChildren<Transform>(true).Length}\t{go.hideFlags}\t{go.name}");
        }
    }

    private IEnumerator CheckUnused()
    {
        float begin = Time.realtimeSinceStartup;
        notes.WriteLine("unused-begin\t"+step);
        yield return Resources.UnloadUnusedAssets();
        notes.WriteLine("unused-end\t"+step+"\t"+(Time.realtimeSinceStartup-begin));
    }
