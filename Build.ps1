param(
    [string]$RimWorldDir = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if (!(Test-Path -LiteralPath (Join-Path $RimWorldDir 'Assembly-CSharp.dll'))) {
        throw 'Provide the RimWorld 1.7 game directory with -RimWorldDir.'
    }
    dotnet build Source -c Release -t:Rebuild "-p:RimWorldDir=$RimWorldDir"
    if ($LASTEXITCODE) { throw 'Nightwatch build failed.' }
    dotnet run --project Checks -c Release -- --release --game "$RimWorldDir"
    if ($LASTEXITCODE) { throw 'Release checks failed.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $dist = (New-Item -ItemType Directory -Force -Path Dist).FullName
    $mod = Get-ChildItem Nightwatch -File -Recurse
    $code = Get-ChildItem Source,Checks -File | Where-Object { $_.Extension -in '.cs','.csproj','.cjs' }
    foreach ($name in 'Nightwatch-1.7','Nightwatch-1.7-source') {
        $files = @($mod)
        if ($name.EndsWith('-source')) {
            $files += @($code) + @(Get-Item Build.ps1,BUILD.md,Source/MaraCover.png)
        }
        $path = Join-Path $dist ($name + '.zip')
        $output = [IO.File]::Open($path, [IO.FileMode]::Create)
        try {
            $zip = [IO.Compression.ZipArchive]::new($output,[IO.Compression.ZipArchiveMode]::Create)
            try {
                foreach ($file in $files) {
                    $entry = $file.FullName.Substring($PSScriptRoot.Length+1).Replace('\','/')
                    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$entry) | Out-Null
                }
            } finally { $zip.Dispose() }
        } finally { $output.Dispose() }
        Write-Output $path
    }
} finally { Pop-Location }
