$filePath = "Assets\data\New Data.json"
$content = [System.IO.File]::ReadAllText($filePath, [System.Text.Encoding]::UTF8)
$content = $content -replace [char]0x00A0, ' '
[System.IO.File]::WriteAllText($filePath, $content, [System.Text.UTF8Encoding]::new($false))
Write-Host "Fixed non-breaking spaces in JSON file"

