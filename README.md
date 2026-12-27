# dl_musicremover
Because Valve decided jingles suddenly count as SFX. Thank you Valve.

Silences the Patron match intro themes and the death / respawn music in Deadlock.
Kill sounds, hitmarkers, weapons, abilities and voice lines are not changed.

## Silenced files

- `sounds/music/match_intro/music_match_intro_king_160bpm`
- `sounds/music/match_intro/music_match_intro_mother_160bpm`
- `sounds/music/match_intro/music_match_start_king_160bpm`
- `sounds/music/music_stinger_player_death`
- `sounds/music/music_stinger_player_respawn`
- `sounds/music/music_stinger_player_respawn_countdown`

## Build

Needs Windows, PowerShell and an installed copy of Deadlock. Nothing else to install.

```powershell
# Build only, writes build\pak29_dir.vpk
powershell -ExecutionPolicy Bypass -File build.ps1

# Build and copy into game\citadel\addons (close the game first)
powershell -ExecutionPolicy Bypass -File build.ps1 -Install
```

Options:

- `-GameDir "D:\SteamLibrary\steamapps\common\Deadlock"` if the game is not in the default Steam folder
- `-VpkName pak30_dir.vpk` if pak29 is already used by another mod

`-Install` only copies the file. The game must already be set up to load mods from
`citadel/addons` (Deadlock Mod Manager does this for you).

## How it works

The script reads the original sounds from your own game files, keeps every MP3 frame
header and zeroes the audio data. Length and loop points stay the same, but the sounds
play as silence. The results are packed into a new VPK. Your game files are not modified.

No original game audio is included in this repository. Not affiliated with Valve.

## License

MIT, see [LICENSE](LICENSE).
