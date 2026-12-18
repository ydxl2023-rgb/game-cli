$ErrorActionPreference='Stop'
$p=(Resolve-Path client/Library/ScriptAssemblies/spine-csharp.dll).Path
[void][Reflection.Assembly]::LoadFrom($p)
Add-Type -ReferencedAssemblies $p -TypeDefinition 'public class TextureProbe: Spine.TextureLoader{public void Load(Spine.AtlasPage p,string s){} public void Unload(object x){}}'
$f=Get-Item client/Assets/Data/Scenes/FirstBattle/hero_20058/hero_20058.skel.bytes
$atlas=[Spine.Atlas]::new([IO.StringReader]::new([IO.File]::ReadAllText(($f.FullName.Replace('.skel.bytes','.atlas.txt')))),"",[TextureProbe]::new())
$b=[Spine.SkeletonBinary]::new([Spine.Atlas[]](,$atlas)); $inputFile=[IO.File]::OpenRead($f.FullName);try {$s=$b.ReadSkeletonData($inputFile)}finally{$inputFile.Dispose()}; $actor=[Spine.Skeleton]::new($s); $actor.UpdateWorldTransform([Spine.Skeleton+Physics]::None);$d='client/Library/GameCLI/HeroRollout';Add-Type -ReferencedAssemblies $p,netstandard,System.Collections,System.Runtime -Path 'client/Assets/Scripts/Systems/Explore/ExploreMiningAnimation.cs';$m=[ExploreMiningAnimation]::Create($s);
if ($s.FindAnimation("mining") -or $m.Name -ne 'mining' -or $m.Duration -ne 1) {throw 'Unexpected original or cycle'}
$state=[Spine.AnimationState]::new([Spine.AnimationStateData]::new($s))
[void]$state.SetAnimation(0,'walk',$true)
$state.Update(.1);[void]$state.Apply($actor)
[void]$state.SetAnimation(0,$m,$true)
$check=foreach($i in 0..120){
    $state.Update(1/60); [void]$state.Apply($actor)
    $actor.UpdateWorldTransform([Spine.Skeleton+Physics]::None)
    if (!$actor.FindSlot('chutou').Attachment -or $actor.FindSlot('武器').Attachment -or $actor.FindSlot('武器2').Attachment){throw 'Equipment mismatch'}
    foreach($bone in $actor.Bones){
        if (![float]::IsFinite($bone.WorldX+$bone.WorldY+$bone.A+$bone.B+$bone.C+$bone.D)) {throw 'Invalid pose'}
        if($i%60 -eq 0){$bone.WorldX;$bone.WorldY;$bone.A;$bone.B;$bone.C;$bone.D}
    }
}
$n=$s.Bones.Count*6
$max=0
for($i=$n;$i -lt $check.Count;$i++){$max=[math]::Max([double]$max,[math]::Abs($check[$i]-$check[$i%$n]))}
if($max -gt .005){throw "Loop error $max"}
[void]$state.SetAnimation(0,'walk',$true)
$state.Update(.1);[void]$state.Apply($actor)
if ($actor.FindSlot('chutou').Attachment -or !$actor.FindSlot('武器').Attachment -or !$actor.FindSlot('武器2').Attachment){throw 'Walk equipment not restored'}
"PASS 121 samples, walk-mining-walk, bones=$($s.Bones.Count), loop error=$max"
