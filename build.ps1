# Builds a Deadlock addon VPK that silences the Patron (Archmother / Hidden King)
# match intro themes and the death / respawn music stingers.
#
#   powershell -ExecutionPolicy Bypass -File build.ps1            # build only -> build\pak29_dir.vpk
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Install   # build and copy into game\citadel\addons
param(
    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Deadlock",
    [string]$VpkName = "pak29_dir.vpk",
    [switch]$Install
)
$ErrorActionPreference = "Stop"
Add-Type -Path "$PSScriptRoot\tools\Vpk.cs", "$PSScriptRoot\tools\Silence.cs"

$targets = @(
    # Patron themes
    "sounds/music/match_intro/music_match_intro_king_160bpm.vsnd_c",
    "sounds/music/match_intro/music_match_intro_mother_160bpm.vsnd_c",
    "sounds/music/match_intro/music_match_start_king_160bpm.vsnd_c",
    # Death / respawn
    "sounds/music/music_stinger_player_death.vsnd_c",
    "sounds/music/music_stinger_player_respawn.vsnd_c",
    "sounds/music/music_stinger_player_respawn_countdown.vsnd_c"
)

$src = Join-Path $GameDir "game\citadel\pak01_dir.vpk"
$h = [uint32]0; $t = [uint32]0
$entries = [Vpk]::List($src, [ref]$h, [ref]$t)
$files = New-Object 'System.Collections.Generic.Dictionary[string,byte[]]'
foreach ($path in $targets) {
    $e = $entries | Where-Object { $_.Path -eq $path }
    if (-not $e) { throw "Not found in game files (did an update rename it?): $path" }
    $orig = [Vpk]::Read($src, $e, $h, $t)
    $frames = 0
    $files[$path] = [Silence]::SilenceVsnd($orig, [ref]$frames)
    "silenced {0,-70} {1,5} frames" -f $path, $frames
}

$outDir = Join-Path $PSScriptRoot "build"
New-Item -ItemType Directory -Force $outDir | Out-Null
$out = Join-Path $outDir $VpkName
[Vpk]::Write($out, $files)

# Round-trip check: re-read the VPK we just wrote.
$h2 = [uint32]0; $t2 = [uint32]0
$check = [Vpk]::List($out, [ref]$h2, [ref]$t2)
foreach ($c in $check) {
    $b = [Vpk]::Read($out, $c, $h2, $t2)
    if ([Vpk]::Crc32($b) -ne $c.Crc -or -not $files.ContainsKey($c.Path)) { throw "Verify failed: $($c.Path)" }
}
"wrote $out ($($check.Count) files, verified)"

if ($Install) {
    $dest = Join-Path $GameDir "game\citadel\addons\$VpkName"
    if (Test-Path $dest) { throw "$dest already exists - pick another -VpkName" }
    Copy-Item $out $dest
    "installed -> $dest"
}
