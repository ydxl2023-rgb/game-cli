# Collect current handwritten DTO declarations before generating typed copy and comparison code.
$ErrorActionPreference = 'Stop'
$systems = Join-Path $PSScriptRoot '../../client/Assets/Scripts/Systems'
$types = @{}
$enums = @()
foreach ($file in Get-ChildItem $systems -Recurse -Filter '*.cs' | Sort-Object FullName) {
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName))
    foreach ($node in $tree.GetRoot().ChildNodes()) {
        if ($node.Kind().ToString() -eq 'EnumDeclaration') { $enums += $node.Identifier.Text }
        if ($node.Kind().ToString() -ne 'ClassDeclaration') { continue }
        $name = $node.Identifier.Text
        if (!$types.ContainsKey($name)) { $types[$name] = @{members=@();base=$null} }
        if ($node.BaseList) { $types[$name].base = $node.BaseList.Types[0].ToString() }
        foreach ($member in $node.Members) {
            if ($member.Kind().ToString() -eq 'PropertyDeclaration' -and
                $member.AccessorList.ToString().Contains('set;') -and
                $member.AttributeLists.ToString() -notmatch 'JsonIgnore') {
                $types[$name].members += ,@($member.Type.ToString(),$member.Identifier.Text)
            } elseif ($member.Kind().ToString() -eq 'FieldDeclaration' -and $member.Modifiers.ToString() -eq 'public') {
                $types[$name].members += ,@($member.Declaration.Type.ToString(),$member.Declaration.Variables[0].Identifier.Text)
            }
        }
    }
}
@{types=$types;enums=$enums} | ConvertTo-Json -Depth 10 -Compress | python "$PSScriptRoot/generate.py"
if ($LASTEXITCODE) { throw 'Village copy generation failed.' }
