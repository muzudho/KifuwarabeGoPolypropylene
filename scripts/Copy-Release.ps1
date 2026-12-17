# Copy one complete engine runtime into an explicitly selected slot.
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][ValidateRange(1, 9)][int]$Slot,
    [string]$SourceDirectory = 'D:\github.com\muzudho\KifuwarabeGoPolypropylene\KifuwarabeGoPolypropylene\bin\Release\net10.0',
    [string]$DestinationRoot = 'D:\Projects\KifuwarabeGoPolypropyleneBots\remote-match-switch'
)
$ErrorActionPreference = 'Stop'
$baseName = 'KifuwarabeGoPolypropylene'
$root = [IO.Path]::GetFullPath($DestinationRoot)
$configPath = Join-Path $root 'engine-switch.json'
$configuredLayout = Test-Path -LiteralPath $configPath -PathType Leaf
$canonicalLayout = (Split-Path $root -Leaf) -eq 'remote-match-switch'
$expected = if ($canonicalLayout) { Join-Path (Split-Path $root -Parent) ('pod-remote-match\{0:D2}' -f $Slot) }
    else { Join-Path $root ($Slot.ToString() + '系') }
$source = [IO.Path]::GetFullPath($SourceDirectory)
if ($source -eq $expected) { throw 'Source and destination must be different directories.' }
$files = @("$baseName.exe", "$baseName.dll", "$baseName.deps.json", "$baseName.runtimeconfig.json")
foreach ($name in $files) {
    if (!(Test-Path -LiteralPath (Join-Path $source $name) -PathType Leaf)) { throw "Release file not found: $name in $source" }
}
if (!$PSCmdlet.ShouldProcess($expected, 'Deploy and verify the four engine runtime files')) { return }
New-Item -ItemType Directory -Path $root -Force | Out-Null
$gate = [IO.File]::Open((Join-Path $root 'engine-switch.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
try {
    $config = $null
    $destination = $expected
    if ($configuredLayout) {
        $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
        if ($Slot -gt @($config.engines).Count) { throw 'Slot is not configured' }
        $configured = [IO.Path]::GetFullPath($config.engines[$Slot - 1].path,$root)
        $destination = Split-Path $configured -Parent
        if ($canonicalLayout -and $destination -ne $expected) { throw 'Configured engine path does not match the remote pod' }
        if (!$canonicalLayout -and !$destination.StartsWith($root.TrimEnd('\') + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Configured slot escapes the deployment root' }
    }
    if ($source -eq $destination) { throw 'Source and destination must be different directories.' }
    if ((Test-Path -LiteralPath $destination) -and (Get-Item -LiteralPath $destination).LinkType) { throw 'Deployment requires the physical pod directory' }
    foreach ($process in Get-CimInstance Win32_Process | Where-Object Name -in 'KifuwarabeGoPolypropylene.exe','KifuwarabeGoPolypropylene.ThinkEngine.exe') {
        if (!$process.ExecutablePath -or $process.ExecutablePath.StartsWith($destination + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Target slot may be in use' }
    }

    $tag = [guid]::NewGuid().ToString('N')
    $stage = Join-Path $root ('.deploy-' + $tag)
    $backup = Join-Path $root ('deployment-backups\' + $tag)
    New-Item -ItemType Directory -Path $stage | Out-Null
    foreach ($name in $files) {
        Copy-Item -LiteralPath (Join-Path $source $name) -Destination $stage
        if ((Get-FileHash -LiteralPath (Join-Path $source $name)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $stage $name)).Hash) { throw "Copy mismatch: $name" }
    }
    # Preserve tournament settings and other per-pod files while replacing the runtime.
    if (Test-Path -LiteralPath $destination -PathType Container) {
        foreach ($item in Get-ChildItem -LiteralPath $destination -Force | Where-Object Name -NotIn $files) {
            Copy-Item -LiteralPath $item.FullName -Destination $stage -Recurse
        }
        New-Item -ItemType Directory -Path (Split-Path $backup -Parent) -Force | Out-Null
        [IO.Directory]::Move($destination,$backup)
    }
    try {
        [IO.Directory]::Move($stage,$destination)
        if ($config -and [IO.Path]::GetFileName($configured) -ne ($baseName+'.exe')) {
            $config.engines[$Slot - 1].path = (Join-Path $destination ($baseName+'.exe')).Replace('\','/')
            $tempConfig = $configPath + '.' + $tag + '.tmp'
            [IO.File]::WriteAllText($tempConfig,($config | ConvertTo-Json -Depth 30) + "`n")
            [IO.File]::Move($tempConfig,$configPath,$true)
        }
    }
    catch {
        if (Test-Path -LiteralPath $destination) { [IO.Directory]::Move($destination,$stage) }
        if (Test-Path -LiteralPath $backup) { [IO.Directory]::Move($backup,$destination) }
        throw
    }
    Write-Host "Copied and verified engine runtime in: $destination"
} finally { $gate.Dispose() }
