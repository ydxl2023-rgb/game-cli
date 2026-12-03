param([string]$Source, [string]$Bin, [string]$Output)
$ErrorActionPreference = 'Stop'
[Reflection.Assembly]::LoadFrom("$Bin/ExcelDataReader.dll") > $null
[Text.Encoding]::RegisterProvider([Text.CodePagesEncodingProvider]::Instance)
$tables = @{}
foreach ($file in Get-ChildItem $Source -Filter '*.xls') {
    $rows = [Collections.Generic.List[object]]::new()
    $stream = $file.OpenRead()
    $reader = [ExcelDataReader.ExcelReaderFactory]::CreateReader($stream)
    try {
        do {
            while ($reader.Read()) {
                $values = [object[]]::new($reader.FieldCount)
                if ($values.Length -gt 0) {
                    [void]$reader.GetValues($values)
                    if ($null -ne $values[0]) { $rows.Add($values) }
                }
            }
        } while ($reader.NextResult())
    } finally { $reader.Dispose(); $stream.Dispose() }
    $tables[$file.BaseName] = $rows
}
$tables | ConvertTo-Json -Depth 5 -Compress | Set-Content -Encoding utf8NoBOM $Output
