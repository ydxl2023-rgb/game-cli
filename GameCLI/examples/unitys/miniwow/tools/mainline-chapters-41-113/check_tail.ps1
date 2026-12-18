$ErrorActionPreference='Stop'
$logic=Get-Content "$PSScriptRoot/logic.cs" -Raw
$check=$logic.Substring(0,$logic.IndexOf('    private static void Main()'))+@"
    private static void Main()
    {
        Prepare();
        foreach (int n in new[]{112,113})
        {
            int id = n==112 ? 64215 : 64220;
            var data = JObject.Parse(File.ReadAllText("Library/GameCLI/MW052/synthetic/"+n+"/preferences.json"));
            var profile = JsonConvert.DeserializeObject<HomeVillageSave>((string)data["home.homeentity.village"]);
            var t = Restore((string)data["task.taskcollectionentity.chapterid"]);
            Require(t.chapterId==n && !t.AdvanceCompletedChapter() && t.GetTrackedTask().configuration.ID==id, "tracking");
            Require(!profile.receipts.Contains(id) && t.GetTask(id).progress==(n==112 ? 1 : 0), "prefix");
            Require(t.GetTask(id).status==(n==112 ? TaskStatus.Completed : TaskStatus.Active), "state");
            Require(Reload(t).GetTrackedTask().configuration.ID==id,"restore");
            Console.WriteLine("PASS synthetic {0} tracked {1} receipts {2}",n,id,profile.receipts.Count);
        }
    }
}
"@
$runner=(Get-Content "$PSScriptRoot/logic.ps1" -Raw).Replace('(Get-Content "$PSScriptRoot/logic.cs" -Raw)','$check').Replace('"$PSScriptRoot/', '"'+$PSScriptRoot+'/')
& ([scriptblock]::Create($runner))
