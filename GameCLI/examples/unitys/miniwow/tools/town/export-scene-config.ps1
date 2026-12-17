param(
    [string]$LanguageChanges = "$PSScriptRoot/../blacksmith-ui/language-changes.json",
    [switch]$HeroRosterOnly,
    [switch]$HeroRosterWithBattle
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath("$PSScriptRoot/../..")
$inputDirectory = Join-Path $root 'client/Library/SceneConfigExport/input'
$outputDirectory = Join-Path $root 'client/Library/SceneConfigExport/output'
$workspace = [IO.Path]::GetFullPath((Join-Path $root 'client/Library/SceneConfigExport'))
foreach ($path in @($inputDirectory, $outputDirectory)) {
    if (![IO.Path]::GetFullPath($path).StartsWith($workspace + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Exporter output escaped the temporary workspace.'
    }
    New-Item -ItemType Directory -Force -Path $path | Out-Null
}
Copy-Item -LiteralPath "$root/config/propHero.xlsx" -Destination "$inputDirectory/propHero.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propScene.xlsx" -Destination "$inputDirectory/propScene.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propActor.xlsx" -Destination "$inputDirectory/propActor.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propFunctionSystem.xlsx" -Destination "$inputDirectory/propFunctionSystem.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propCommonText.xlsx" -Destination "$inputDirectory/propCommonText.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propSevenDaySign.xlsx" -Destination "$inputDirectory/propSevenDaySign.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propGrowthTrial.xlsx" -Destination "$inputDirectory/propGrowthTrial.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propDaily.xlsx" -Destination "$inputDirectory/propDaily.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propTask.xlsx" -Destination "$inputDirectory/propTask.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propHomeBuilding.xlsx" -Destination "$inputDirectory/propHomeBuilding.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propShop.xlsx" -Destination "$inputDirectory/propShop.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propBlacksmith.xlsx" -Destination "$inputDirectory/propBlacksmith.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propVillage.xlsx" -Destination "$inputDirectory/propVillage.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propExplore.xlsx" -Destination "$inputDirectory/propExplore.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propExploreDispatch.xlsx" -Destination "$inputDirectory/propExploreDispatch.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propFight.xlsx" -Destination "$inputDirectory/propFight.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propArena.xlsx" -Destination "$inputDirectory/propArena.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propTower.xlsx" -Destination "$inputDirectory/propTower.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propManor.xlsx" -Destination "$inputDirectory/propManor.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propMysticRealm.xlsx" -Destination "$inputDirectory/propMysticRealm.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propManorCampaign.xlsx" -Destination "$inputDirectory/propManorCampaign.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propStatue.xlsx" -Destination "$inputDirectory/propStatue.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propRecruit.xlsx" -Destination "$inputDirectory/propRecruit.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propRecruitResult.xlsx" -Destination "$inputDirectory/propRecruitResult.xlsx" -Force
Copy-Item -LiteralPath "$root/config/propOpening.xlsx" -Destination "$inputDirectory/propOpening.xlsx" -Force
$exporter = [IO.Path]::GetFullPath("$root/config/bin/Debug/net8.0/e2cs.exe")
& dotnet build "$root/tools/e2cs/e2cs.csproj" --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Failed to build the project-local e2cs exporter.' }
& $exporter -i $inputDirectory -o $outputDirectory -f Config
if ($LASTEXITCODE -ne 0) { throw 'Scene export failed.' }
& python -X utf8 "$root/tools/task-config/verify.py" --output $outputDirectory --language-changes $LanguageChanges
if ($LASTEXITCODE -ne 0) { throw 'Task configuration verification failed; generated files were not installed.' }
& dotnet run --project "$root/tools/task-config/ExpressionValidation/ExpressionValidation.csproj" -- $root $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Task expression validation failed; generated files were not installed.' }
& python -X utf8 "$root/tools/hospital-ui/verify.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Hospital configuration verification failed.' }
& python -X utf8 "$root/tools/shop-market-system/configure.py" --verify "$outputDirectory/json"
if ($LASTEXITCODE -ne 0) { throw 'Trading configuration verification failed.' }
& python -X utf8 "$root/tools/equipment-system/configure.py" --verify $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Blacksmith configuration verification failed.' }
& python -X utf8 "$root/tools/explore/verify.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Exploration configuration verification failed.' }
& python -X utf8 "$root/tools/first-battle/fidelity/dispatch-source/verify.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Multi-hero exploration configuration verification failed.' }
& python -X utf8 "$root/tools/recruit/verify.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Recruitment configuration verification failed.' }
& python -X utf8 "$root/tools/dungeon-tax-batch/verify.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Random dungeon and tax source fidelity failed.' }
& python -X utf8 "$root/tools/growth-capability-batch/m/verify.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Exploration growth, green dungeon and representative-task source fidelity failed.' }
& python -X utf8 "$root/tools/inn-system/configuration/verify_export.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Complete inn source and installed resource references failed.' }
& python -X utf8 "$root/tools/inn-system/condition-description/prepare_merge.py" --verify-output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Inn original area requirement descriptions failed.' }
& python -X utf8 "$root/tools/hospital-system/configuration/verify_export.py" --output $outputDirectory `
    --report "$workspace/hospital-complete-validation.json"
if ($LASTEXITCODE -ne 0) { throw 'Complete hospital source and resource references failed.' }
& python -X utf8 "$root/tools/hospital-system/condition_descriptions.py" --verify-output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Hospital original area requirement descriptions failed.' }
& python -X utf8 "$root/tools/explore-system/configuration/verify_export.py" --output $outputDirectory `
    --skip-resource-files --report "$workspace/explore-complete-source-validation.json"
if ($LASTEXITCODE -ne 0) { throw 'Complete exploration and sanctuary source fidelity failed.' }
& python -X utf8 "$root/tools/building-system/configuration/verify_export.py" --output $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Complete building and village growth source fidelity failed.' }
& python -X utf8 "$root/tools/battle-system/config/verify_formal_export.py" --product $root `
    --directory "$outputDirectory/json" --generated "$outputDirectory/csharp/client" `
    --plan "$root/tools/battle-system/config/battle-source-plan.json" `
    --plan "$root/tools/battle-system/config/settlement-source-delta.json" `
    --plan "$root/tools/battle-system/config/settlement-original-guide-terminal-delta.json" `
    --plan "$root/tools/battle-system/config/projectile-source-delta.json" `
    --plan "$root/tools/battle-system/config/revive-playback/revive-playback-source-delta.json" `
    --output "$workspace/battle-complete-source-validation.json"
if ($LASTEXITCODE -ne 0) { throw 'Complete battle source and generated schema fidelity failed.' }
& python -X utf8 "$root/tools/arena-system/config/arena.py" --verify $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Arena configuration does not match the source or hero references.' }
& python -X utf8 "$root/tools/tower-system/config/tower.py" --verify $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Tower configuration does not match the source, drops or hero references.' }
& python -X utf8 "$root/tools/statue-system/config/statue.py" --verify $outputDirectory
if ($LASTEXITCODE -ne 0) { throw 'Statue projection or chapter integration failed.' }
& python -X utf8 "$root/tools/manor-resource-system/tables.py" --verify "$outputDirectory"
if ($LASTEXITCODE -ne 0) { throw 'Manor projection failed.' }
& python -X utf8 "$root/tools/manor-mystic-realm/tables.py" --verify "$outputDirectory"
if ($LASTEXITCODE -ne 0) { throw 'Mystic realm projection failed.' }
& python -X utf8 "$root/tools/manor-campaign/tables/prepare_campaign.py" --verify "$outputDirectory"
if ($LASTEXITCODE -ne 0) { throw 'Manor campaign projection failed.' }
$table = Get-Content -Raw "$outputDirectory/json/SceneConfig.bytes" | ConvertFrom-Json
if (!$table.data.'10001'.Path -or !$table.data.'10002'.Path) { throw 'Required scene entries are missing.' }
if ($HeroRosterOnly -or $HeroRosterWithBattle) {
    # An existing hero's scene binding changes data only. Require the installed schemas to match.
    $roster = @('RecruitHero', 'HeroResource', 'ExploreDispatchHero')
    if ($HeroRosterWithBattle) {
        $roster += @('BlacksmithHero', 'FightModel', 'FightModelSkill', 'FightPlay', 'FightProjectile')
    }
    foreach ($name in $roster) {
        $source = Get-Content -Raw -LiteralPath "$outputDirectory/csharp/client/${name}Config.cs"
        $installed = Get-Content -Raw -LiteralPath "$root/client/Assets/Scripts/Config/client/${name}Config.cs"
        if ($source.Replace("`r`n", "`n") -cne $installed.Replace("`r`n", "`n")) {
            throw "Generated $name schema changed. A full export is required."
        }
    }
    foreach ($name in $roster) {
        Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination "$root/client/Assets/Data/Jsons/Excels" -Force
    }
    Write-Output "Validated the full scene export and installed only $($roster.Count) hero roster tables."
    return
}
foreach ($file in @('client/SceneConfig.cs', 'client/ActorConfig.cs', 'client/FunctionSystemConfig.cs', 'client/CommonTextConfig.cs', 'client/TaskConfig.cs', 'client/TaskChapterConfig.cs', 'client/TaskUnlockConfig.cs', 'client/TaskGuideConfig.cs', 'client/TaskSettingConfig.cs', 'client/TaskRewardDisplayConfig.cs', 'client/HomeInnSettingConfig.cs', 'client/HomeHospitalSettingConfig.cs', 'client/HomeBuildingConfig.cs', 'client/HomeBuildingLevelConfig.cs', 'client/HomeBuildingCostConfig.cs', 'client/HomeBuildingConditionConfig.cs', 'client/HomeBuildingGoodsConfig.cs', 'client/HomeBuildingItemConfig.cs', 'client/VillageSettingConfig.cs', 'client/VillageTaskConfig.cs', 'client/HomeOpeningConfig.cs', 'client/OpeningDialogueConfig.cs', 'client/OpeningRescueConfig.cs', 'client/ExcelEnumDefine.cs', 'language/LanguageConfig.cs', 'common/Excel.cs')) {
    $target = "$root/client/Assets/Scripts/Config/$file"
    New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
    Copy-Item -LiteralPath "$outputDirectory/csharp/$file" -Destination $target -Force
}
$destination = "$root/client/Assets/Data/Jsons/Excels"
foreach ($name in @('TowerSetting', 'TowerFloor', 'TowerHero', 'TowerAttribute',
                     'TowerChapter', 'TowerDrop', 'TowerItem', 'Totem',
                     'StatuePart', 'StatueAttribute', 'StatueAttributeLib',
                     'ManorGlobal', 'ManorLevel', 'ManorResource', 'ManorWorker', 'ManorWorkerQuality',
                     'ManorWorkerFetter', 'ManorFunction', 'ManorAura', 'ManorItem', 'ManorPlunder',
                     'ManorCampaignGlobal', 'ManorCampaign', 'ManorCampaignItem', 'ManorCampaignAttribute',
                     'MysticRealmGlobal', 'MysticRealmMain', 'MysticRealmScene', 'MysticRealmFixLayout',
                     'MysticRealmRandomLayout', 'MysticRealmResource', 'MysticRealmChoice', 'MysticRealmWorker',
                     'MysticRealmWorkerPreview', 'MysticRealmItem', 'MysticRealmBattle')) {
    Copy-Item -LiteralPath "$outputDirectory/csharp/client/${name}Config.cs" -Destination "$root/client/Assets/Scripts/Config/client" -Force
    Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination $destination -Force
}
foreach ($name in @('ArenaSetting', 'ArenaRobot', 'ArenaRobotHero', 'ArenaAttribute',
                     'ArenaHistoryReward', 'ArenaRankReward', 'ArenaShop', 'ArenaItem')) {
    Copy-Item -LiteralPath "$outputDirectory/csharp/client/${name}Config.cs" -Destination "$root/client/Assets/Scripts/Config/client" -Force
    Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination $destination -Force
}
foreach ($name in @('GrowthTrialSetting', 'GrowthTrialTask', 'GrowthTrialProgress', 'GrowthTrialGroup', 'GrowthTrialItem', 'SevenDaySignDay', 'SevenDaySignSetting', 'DailyPool', 'DailyStage', 'DailySetting', 'FirstRecharge', 'FirstRechargeSetting', 'HeroGrowth', 'HeroStat', 'HeroLevel', 'HeroStar', 'HeroSkillMap', 'HeroAbility', 'HeroGrowthSetting', 'HeroDescriptionLink', 'HeroResource', 'RecruitCallLevel', 'RecruitCallPool', 'RecruitCallQuality', 'RecruitCallSetting', 'RecruitStep', 'RecruitDialogue', 'RecruitHero', 'RecruitResult', 'BattleEntry', 'FightLane', 'FightRule', 'FightWave', 'FightModel', 'FightPlay', 'HomeSettlement', 'HomeFeature', 'ExploreRandomEvent', 'ExploreSearch', 'ExploreLevel', 'ExploreHornSetting', 'ExploreArea', 'ExploreStage', 'HomeGraveyardSetting', 'HomeTaxSetting', 'IdleProduction', 'IdleSetting', 'HomeBuildingFormula', 'FightSkill', 'FightSkillEffect', 'FightBuff', 'FightModelSkill', 'FightBuffPlay', 'FightBuffShow', 'FightSettlement', 'FightFailureTip', 'FightProjectile')) {
    Copy-Item -LiteralPath "$outputDirectory/csharp/client/${name}Config.cs" -Destination "$root/client/Assets/Scripts/Config/client/${name}Config.cs" -Force
    Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination "$destination/${name}Config.bytes" -Force
}
Copy-Item -LiteralPath "$outputDirectory/csharp/client/ExploreJourneyConfig.cs" -Destination "$root/client/Assets/Scripts/Config/client/ExploreJourneyConfig.cs" -Force
Copy-Item -LiteralPath "$outputDirectory/json/ExploreJourneyConfig.bytes" -Destination "$destination/ExploreJourneyConfig.bytes" -Force
foreach ($name in @('ExploreDispatchSetting', 'ExploreDispatchHero', 'ExploreDispatchEvent')) {
    Copy-Item -LiteralPath "$outputDirectory/csharp/client/${name}Config.cs" -Destination "$root/client/Assets/Scripts/Config/client/${name}Config.cs" -Force
    Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination "$destination/${name}Config.bytes" -Force
}
foreach ($name in @('ShopGoods', 'ShopSetting', 'ShopShow', 'ShopArea', 'BlacksmithSetting', 'BlacksmithRecipe', 'BlacksmithCost', 'BlacksmithMaterial', 'BlacksmithHero', 'BlacksmithShop', 'BlacksmithEnhance', 'BlacksmithAttribute', 'BlacksmithAffixLib', 'BlacksmithAffixPack')) {
    Copy-Item -LiteralPath "$outputDirectory/csharp/client/${name}Config.cs" -Destination "$root/client/Assets/Scripts/Config/client/${name}Config.cs" -Force
    Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination "$destination/${name}Config.bytes" -Force
}
New-Item -ItemType Directory -Force -Path $destination | Out-Null
Copy-Item -LiteralPath "$outputDirectory/json/SceneConfig.bytes" -Destination "$destination/SceneConfig.bytes" -Force
Write-Output 'Exported propScene.xlsx through e2cs.'

Copy-Item -LiteralPath "$outputDirectory/json/ActorConfig.bytes" -Destination "$destination/ActorConfig.bytes" -Force
Copy-Item -LiteralPath "$outputDirectory/json/FunctionSystemConfig.bytes" -Destination "$destination/FunctionSystemConfig.bytes" -Force
Copy-Item -LiteralPath "$outputDirectory/json/CommonTextConfig.bytes" -Destination "$destination/CommonTextConfig.bytes" -Force
Copy-Item -LiteralPath "$outputDirectory/json/LanguageConfig.bytes" -Destination "$destination/LanguageConfig.bytes" -Force
Copy-Item -LiteralPath "$inputDirectory/propLanguage.xlsx" -Destination "$root/config/propLanguage.xlsx" -Force
foreach ($name in @('HomeInnSetting', 'HomeHospitalSetting', 'HomeBuilding', 'HomeBuildingLevel', 'HomeBuildingCost', 'HomeBuildingCondition', 'HomeBuildingGoods', 'HomeBuildingItem', 'VillageSetting', 'VillageTask', 'Task', 'TaskChapter', 'TaskUnlock', 'TaskGuide', 'TaskSetting', 'TaskRewardDisplay', 'HomeOpening', 'OpeningDialogue', 'OpeningRescue')) {
    Copy-Item -LiteralPath "$outputDirectory/json/${name}Config.bytes" -Destination "$destination/${name}Config.bytes" -Force
}
