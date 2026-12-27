# Music Remover
Have you also had it with Deadlock's respawn jingles (the one that plays when you're about to respawn and the one that plays when you're going back to your lane) interrupting a good session of listening to your favorite artists on your preferred streaming platform of choice? Why would Valve let us mute the music from the game, but these jingles, for some reason, count as sound effects?

Sound Remover aims to soothe your music connoisseur nerves so that you (hopefully) never have to listen to two pieces of media at once.

AI tools (claude) were used to code the mod, with testing from a human. All visible assets (mainly just the logo (and this applies to GameBanana only)) is made by a human

## Simple installation

Just use Deadlock Mod Manager.

## Manual installation

1. Close Deadlock.
2. In Steam, right-click Deadlock > **Manage** > **Browse local files**, then open `game\citadel`.
3. If there is no `addons` folder, create one.
4. Copy `pak29_dir.vpk` into `addons`. If that name is already taken, rename it to a free number, for example `pak30_dir.vpk`.
5. If you have never used mods before, make a backup of `gameinfo.gi` (also in `game\citadel`), open it in a text editor and replace the whole `SearchPaths` block with this:

    ```
    SearchPaths
    {
        Game_UILanguage     citadel_*LANGUAGE*
        Game_LowViolence    citadel_lv
        Game                citadel/addons
        Mod                 citadel
        Write               citadel
        Game                citadel
        Mod                 core
        Write               core
        Game                core
    }
    ```

    Skip this step if your other mods already work. Game updates can reset this file, so do it again if your mods stop loading.
6. Start the game.

To uninstall, close the game and delete the file you copied.

## Building from source

You need Windows and an installed copy of Deadlock.

1. Download or clone this repo.
2. Open PowerShell in the repo folder and run:

    ```powershell
    powershell -ExecutionPolicy Bypass -File build.ps1
    ```

    If Deadlock is not in the default Steam folder, add its path:

    ```powershell
    powershell -ExecutionPolicy Bypass -File build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Deadlock"
    ```
3. The mod is written to `build\pak29_dir.vpk`. Install it with the manual steps above.
