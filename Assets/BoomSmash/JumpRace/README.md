# Jump Race (Zıplama Yarışı)

Everything of the Jump Race lives in this folder:

- `Scripts/` the race's state (`BSJumpRace.cs`), its screens (`BSUIJump.cs`, `BSUIJumpScreens.cs`), the live sea
  (`BSUIJumpSea.cs`) and `BSJumpRaceHooks.cs`, which joins the race to the game.
- `Resources/UI/Festival/` its pictures (`jump_*`, `badge_jump`), `Resources/Shaders/JumpTrackSea.shader`,
  `Resources/Video/badge_jump.mp4` and `Resources/Fonts/LilitaOne.ttf` (SIL Open Font License, see `LilitaOne-OFL.txt`).

## Building without it

Delete the whole `Assets/BoomSmash/JumpRace` folder (with `JumpRace.meta`) before the build. Nothing else needs to change:
the game calls the race only through empty hooks (`partial void` methods in `BSUIController.cs` and `BSGameManager.cs`),
which simply drop out when this folder is gone. The home page then shows no Jump Race badge, and its pictures, film,
shader and font are not in the build. To bring it back, restore the folder from git.

## Layout

Every screen was laid out and checked on a short (1080 x 1920) and a tall (979 x 2119) phone canvas. Parts of a card are
placed from its top edge (`JTop`), pictures keep their own shape (`JAsp`), and drawn scenes are cut round what matters
(`JScene`'s focus). The prepared pictures (`jump_cream_box`, `jump_cream_ornament`, `jump_howto_1`, `jump_howto_2`)
come from `Design/tools/jump_assets_prep.py`.
