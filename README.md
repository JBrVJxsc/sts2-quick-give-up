# Quick Give Up

A Slay the Spire 2 mod that adds a **Quick Give Up** button to the pause menu, directly under **Give Up**. One
confirmation, then you're back at the main menu. There's no death animation, no game-over screen, and the run is
not recorded.

## What it does

| | Vanilla Give Up | Quick Give Up |
|---|---|---|
| Confirmations | one | one |
| Death animation and game-over screen | yes | no |
| Recorded as a loss / in run history | yes | no |
| Win streak | broken | untouched |
| Main menu offers Continue | no | no |

Under the hood it does what **Save and Quit** does (`NGame.ReturnToMainMenu`: fade, clean up the run, load the
main menu, none of which records anything), but also deletes the run save, so there's nothing to continue.

Steps, in order:

1. Lock the pause menu, the same way the game's own Save and Quit does.
2. Fade to black.
3. Clean up the run. This sets `RunManager.ShouldSave` to false, after which the game refuses every further run
   save. Pausing doesn't stop an in-flight combat-win save, so this has to come before the delete.
4. Wait for any save that was already being written to finish.
5. Delete `current_run.save` and its backup (`SaveManager.DeleteCurrentRun`, the same call the main menu's own
   Abandon uses). With Steam Cloud on, this also deletes the cloud copy.
6. Load the main menu, which finds no run save.

"Not recorded" means no run history entry and no loss, so your win streak stays intact. Progress the game saves
during the run itself, such as cards and relics you've seen and fights won, was written as it happened and stays,
just as it does with Save and Quit.

Single-player only. In multiplayer the button is disabled, and it's hidden wherever vanilla Give Up is hidden. It's
also disabled once the run is already over.

## Languages

All 17 languages the game ships. The button builds on the game's own Give Up wording in each language, and the
Yes/No buttons use the game's own localization.

## Building

The build needs three assemblies from your game install. They are the game's own files, so they aren't in this
repo:

```
<Steam>/steamapps/common/Slay the Spire 2/data_sts2_<platform>/
    sts2.dll  GodotSharp.dll  0Harmony.dll
```

Copy them into `./lib/` (gitignored) or pass `-p:Sts2DataDir=<that folder>`. You need the .NET 9 SDK.

## Installing

Copy the `QuickGiveUp` folder (`QuickGiveUp.dll` + `QuickGiveUp.json`) into
`<Steam>/steamapps/common/Slay the Spire 2/mods/` and restart the game, or subscribe on the Steam Workshop.

- `./package.sh`: clean build, run the tests, then stage `dist/QuickGiveUp/` and `dist/QuickGiveUp-<version>.zip`.
- `./deploy.sh`: build and copy to a Steam Deck over SSH (`DECK=deck@<host>`, default `deck@steamdeck.local`).
- `workshop/publish.sh`: upload `dist/QuickGiveUp` to the Workshop with SteamCMD.

## Tests

```sh
cd tests && dotnet test
```

These cover the string table: every language has every key, no blank entries, no placeholders or markup, the
popup body states both consequences, and the fallbacks work.

## License

MIT. See `LICENSE`. Not affiliated with Mega Crit.
