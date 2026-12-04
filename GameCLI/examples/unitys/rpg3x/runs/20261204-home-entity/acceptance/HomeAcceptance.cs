using Newtonsoft.Json;
using Oathx.Entity;

internal static class HomeAcceptance
{
    private static int count;
    public static void Run()
    {
        var root = Path.Combine(Path.GetTempPath(), "rpg3x-home-acceptance-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var configs = Config.Excel.characterConfig.Values.Where(c => c.Type == 1).ToArray();
            var id = configs[0].ID;
            var path = Path.Combine(root, "hero.json");
            var home = new HomeEntity();
            Check(home.hero == null, "construction does not create hero");
            Check(home.InitializeHero(id, path), "initialization accepted");
            Check(home.hero != null && home.hero.configurationId == id && home.hero.unlocked, "default unlocked hero");
            Check(File.Exists(path) && !home.hero.dirty, "initialization persisted");
            var original = home.hero;
            original.AddExperience(1);
            Check(!home.InitializeHero(id, Path.Combine(root, ".", "hero.json")), "same normalized path no-op");
            Check(ReferenceEquals(original, home.hero) && home.hero.experience == 1 && home.hero.dirty, "reentry retains unsaved hero");
            Reject(() => home.InitializeHero(configs[1].ID, path));
            Reject(() => home.InitializeHero(id, Path.Combine(root, "other.json")));
            Check(ReferenceEquals(original, home.hero) && home.hero.experience == 1, "mismatch is atomic");
            Check(home.SaveHero(), "dirty save reports success");
            Check(!home.SaveHero(), "clean save no-op");
            Check(!home.hero.dirty, "save clears dirty");
            var loaded = HeroStore.Load(path, out _);
            Check(loaded.experience == 1, "saved progression");
            var second = new HomeEntity();
            Check(second.InitializeHero(id, path) && second.hero.experience == 1, "recreated owner loads progression");
            second.hero.AddExperience(1);
            second.SaveHero();
            File.WriteAllText(path, "broken");
            var recovered = new HomeEntity();
            recovered.InitializeHero(id, path);
            Check(recovered.recoveredFromBackup && recovered.hero.experience == 1, "backup recovery");
            var wrong = new HomeEntity();
            Reject(() => wrong.InitializeHero(configs[1].ID, path));
            Check(wrong.hero == null, "wrong saved config leaves owner empty");
            var impossible = new HomeEntity();
            var blocker = Path.Combine(root, "file-not-directory");
            File.WriteAllText(blocker, "x");
            Reject(() => impossible.InitializeHero(id, Path.Combine(blocker, "hero.json")));
            Check(impossible.hero == null, "IO failure initialization atomic");
            var failedSavePath = Path.Combine(root, "save-failure.json");
            var failedSave = new HomeEntity();
            failedSave.InitializeHero(id, failedSavePath);
            failedSave.hero.AddExperience(1);
            File.Delete(failedSavePath);
            Directory.CreateDirectory(failedSavePath);
            Reject(() => failedSave.SaveHero());
            Check(failedSave.hero.dirty && failedSave.hero.experience == 1, "failed save retains dirty progression");
            Directory.Delete(failedSavePath);
            Check(failedSave.SaveHero(), "failed save can retry");
            var lockedPath = Path.Combine(root, "locked.json");
            HeroStore.Save(lockedPath, new HeroEntity(id, id));
            var locked = new HomeEntity();
            locked.InitializeHero(id, lockedPath);
            Check(locked.hero.unlocked && HeroStore.Load(lockedPath, out _).unlocked, "old locked hero unlocked and saved");
            var beforeDestroy = File.ReadAllText(lockedPath);
            locked.hero.AddExperience(1);
            locked.Destroy();
            Check(locked.hero == null && File.ReadAllText(lockedPath) == beforeDestroy, "Destroy releases without implicit persistence");
            locked.SaveHero();
            Check(locked.hero == null, "empty owner save safe");
        }
        finally
        {
            Directory.Delete(root, true);
        }
        Console.WriteLine("HomeEntity assertions=" + count);
    }
    private static void Check(bool ok, string message)
    {
        if (!ok)
            throw new Exception(message);
        count++;
    }
    private static void Reject(Action action)
    {
        bool rejected = false;
        try { action(); } catch { rejected = true; }
        Check(rejected, "expected rejection");
    }
}
