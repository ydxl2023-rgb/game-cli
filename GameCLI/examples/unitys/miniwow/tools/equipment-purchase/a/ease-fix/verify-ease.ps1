$ErrorActionPreference = 'Stop'
$productRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$publicPath = Join-Path $productRoot 'tools/first-battle/fidelity/battle-text-source/independent-public'
$public = [IO.File]::ReadAllText((Join-Path $publicPath 'Tween-EaseManager.cs.txt'))
$enumSource = [IO.File]::ReadAllText((Join-Path $publicPath 'Tween-EaseType.cs.txt'))
$enum = [regex]::Match($enumSource, 'public enum EaseType\s*\{[^}]+\}').Value
$native = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'workspace/MiniwowBattleMapSetup.cs'))
$branch = [regex]::Match($native, 'case 29:(.*?)case 31:', [Text.RegularExpressions.RegexOptions]::Singleline).Groups[1].Value
$compiled = $public + @"
namespace UnityEngine { public static class Mathf { public const float PI = 3.14159265358979323846f; } }
namespace FairyGUI { $enum public class CustomEase { public float Evaluate(float t) { throw new System.NotSupportedException(); } } }
public static class OriginalPurchaseEaseCheck
{
    public static float Actual(float progress) { $branch }
    public static float MaximumError()
    {
        float maximum = 0;
        for (int index = 0; index <= 10000; index++)
        {
            float t = index / 10000f;
            float expected = FairyGUI.EaseManager.Evaluate((FairyGUI.EaseType)29, t, 1);
            maximum = System.Math.Max(maximum, System.Math.Abs(Actual(t) - expected));
        }
        return maximum;
    }
}
"@
Add-Type -TypeDefinition $compiled
$maximum = [OriginalPurchaseEaseCheck]::MaximumError()
if ($maximum -gt 0.000001) { throw "Actual source evaluator disagrees with retained public FairyGUI BounceOut: $maximum" }
$samples = foreach ($t in 0, .25, .5, .75, 1) { [pscustomobject]@{time=$t;actual=[OriginalPurchaseEaseCheck]::Actual($t)} }
$result = [pscustomobject]@{comparison='Actual case29 source versus retained public FairyGUI EaseManager.Evaluate(BounceOut)';points=10001;maximumAbsoluteError=$maximum;samples=$samples;scope='Independent formula comparison, not Unity compilation or same-version native method-body recovery'}
$result | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $PSScriptRoot 'formula-check.json') -Encoding utf8NoBOM
$result | ConvertTo-Json -Depth 5
