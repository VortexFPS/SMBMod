# SMBMod: the SMB Quake mod for Vortex Arena

SMBMod brings Mario's SMB Quake mod to [Vortex Arena](https://github.com/VortexFPS/VortexArena), the Godot and C#
fork of the arena shooter Xonotic. The original is the `quake` branch of `MarioSMB/modpack`, a Xonotic mod written
in QuakeC: Quake movement, weapons, items, monsters and maps, plus a playable Game Boy that runs PICO-8 cartridges.

This is a **full rewrite in C#**. It runs as an ordinary Vortex Arena mod and needs no engine changes. It does not
contain or run the original QuakeC program, and it has nothing to do with Vortex Arena's legacy mode, which is for
joining stock Xonotic servers.

**State of the port.** The unified server mod includes Quake movement and combat, about 270 map triggers,
145 monsters, 95 weapons including the PICO-8 Game Boy, 44 champions, 44 items and 32 status effects.
Its 13 gametypes include Tower Defense with 54 turrets, Dodgeball, Horde and Coop with inventory carryover.
The server also supports Tank, six vehicles and the mission packs. The WebAssembly client provides the HUD,
shop, radial menus, voting and a PICO-8 emulator.

## How it is put together

A Vortex Arena mod has two halves. The server half is a .NET plugin with the server's full rights. The client half is
a WebAssembly module that each player's game downloads and runs in a sandbox, after asking the player.

| Part | What it is | How it is used |
| --- | --- | --- |
| `src/SMBMod.Shared` | The messages between the two halves, and definitions both need | Compiled into the client; `SMBMod.Shared.dll` sits beside the server DLL |
| `src/SMBMod.Pico8` | The PICO-8 console: cartridge reader, Lua, graphics, sound | Compiled into the client |
| `src/SMBMod.Server` | The game rules: movement, weapons, items, map entities | Loaded by the server from the setting `sv_mod_server_assembly` |
| `src/SMBMod.Client` | HUD, menus and the Game Boy screen | Compiled to `SMBMod.Client.wasm` with NativeAOT-LLVM and WASI SDK 29.0; offered to players by `sv_mod_module` |
| `assets/gameboy` | Game Boy models, sounds, pictures and cartridges | Packed into `zzz-smbmod-gameboy.pk3`; offered to players by `sv_mod_packs` |
| `tests/SMBMod.Tests` | Tests, including the whole mod in a real server | `dotnet test` |

## The Quake packs

The Quake models, sounds and maps are not in this repository. They come in four packs that you download once:

| Pack | Contents |
| --- | --- |
| `zzz-quake1-assets_05.pk3` | Shared models, sounds and pictures |
| `zzz-quake1-champions_01.pk3` | Playable champions |
| `zzz-quake1-items_01.pk3` | Weapons, items and their pictures |
| `zzz-quake1-monsters_01.pk3` | Monsters |

```bash
./scripts/download-packs.sh          # the 4 required packs, about 150 MB
./scripts/download-packs.sh --all    # also the 16 optional mission packs
```

On Windows: `./scripts/download-packs.ps1`, with `-All` for the mission packs.

The packs go to `XonData/mods/smbmod/packs` in your home folder. Choose another folder with `--dir` (`-Dir`) or the
environment variable `SMBMOD_PACKS_DIR`. Packs that are there already are not downloaded again.

**Why they are not committed.** The original mod does not keep them in its repository either: they are large binary
files, published separately, with content by many authors under terms of their own. `.gitignore` leaves out `*.pk3`,
`packs/` and `dist/`; please keep it that way.

**About the mission packs.** They are for servers that play those maps. A player's game refuses a mod of more than
256 MB by default (`cl_mod_download_max_mb`), so do not add all of them to `sv_mod_packs`.

## Building

You need:

- the [.NET 10 SDK](https://dotnet.microsoft.com/download)
- a checkout of Vortex Arena, either next to this repository in a folder named `VortexArena`, or anywhere else with the
  environment variable `VORTEX_ARENA_ROOT` set to its full path
- Python 3, for `build-mod.sh` only
- [WASI SDK 29.0](https://github.com/WebAssembly/wasi-sdk/releases/tag/wasi-sdk-29) for the client half, on 64-bit
  Intel/AMD Windows or Linux, with `WASI_SDK_PATH` set to its folder

```bash
export WASI_SDK_PATH=/path/to/wasi-sdk-29.0
./scripts/build-mod.sh
```

```powershell
$env:WASI_SDK_PATH = "C:\wasi-sdk-29.0"
./scripts/build-mod.ps1
```

The result is in `dist/`:

| File | |
| --- | --- |
| `SMBMod.Server.dll`, `SMBMod.Shared.dll` | The server half. Keep both in one folder. |
| `SMBMod.Client.wasm` | The client half. Left out, with a warning, when `WASI_SDK_PATH` is not set. |
| `zzz-smbmod-gameboy.pk3` | The Game Boy pack |
| `smbmod-manifest.json` | Mod version, commit, and the size and SHA-256 of each file above |

Players are asked to accept the mod again whenever one of the files offered to them changes. Unchanged Game Boy assets
therefore give an identical pack each time. The two scripts compress differently, so stay with one of them.

## Tests

```bash
dotnet test tests/SMBMod.Tests/SMBMod.Tests.csproj
```

Some tests only check what your computer has:

- Tests of the Quake packs do nothing until you have downloaded the four required packs.
- Tests of `goat.p8` and `smb.p8` do nothing until you have downloaded those two with `--optional-carts`.
- `SandboxTests` runs the published `SMBMod.Client.wasm`, so build the client first.
- `FullModPackIntegrationTests` runs the build script for your system and replaces the files in `dist/`. It includes
  the client when `WASI_SDK_PATH` is set or the SDK is in `~/.local/opt/wasi-sdk-29.0`.

## Hosting a server

1. Build the mod and download the packs, as above.
2. Copy `configs/smbmod-server.cfg.example` to `~/XonData/smbmod-server.cfg`.
3. In the copy, replace `/srv/smbmod/dist` and `/srv/smbmod/packs` with your own full paths.
4. Start the server from the Vortex Arena folder:

   ```bash
   ./vx server <map> --serverconfig smbmod-server.cfg
   ```

5. Type `servermods` in the server console. It lists `smb-quake` when the mod is loaded.

The example explains each setting. The important ones:

| Setting | Meaning |
| --- | --- |
| `sv_mod_server_assembly` | Full path of `SMBMod.Server.dll` |
| `sv_mod_module` | Full path of `SMBMod.Client.wasm` |
| `sv_mod_packs` | The four Quake packs and the Game Boy pack, separated by `;` |
| `sv_mod_capabilities "net sound"` | What the client half may use: messages to the server, and sound |
| `sv_mod_required 0` | `1` disconnects players who do not run the client half |
| `coop 1`, `deathmatch 0`, `g_quake_skill 1` | Quake's own rules: cooperative play at normal difficulty |
| `g_quake_physics 1` | Quake movement; `2` is exact but not predicted by the players' games |

Settings that begin with `sv_mod_` are read when a map starts, so change the map after editing them.

A server mod is **not** sandboxed. It can do anything the server's user account can, so only load DLLs you built or
trust. The server also needs write access to the folder with `SMBMod.Server.dll`, where the mod keeps its record files.

## Playing

Client mods are off by default. Turn them on in the console, once, before you join:

```
cl_allow_mods 1
```

When you join, the game shows what the server offers and asks for your permission. Answer in the prompt, or type
`mod_allow once`, `mod_allow server` (always on this server) or `mod_deny`. The first download is about 155 MB and
takes about five minutes, because a server sends at most 512 KB per second to each player. After that it comes from
your disk. `mod_status` shows how far it is.

Without the client half you can still play if the server allows it, but you have no Quake HUD, menus or Game Boy screen.

## The Game Boy

Pick up a Game Boy, or type `cmd gameboy`. Alt-fire raises it. While it is lowered, fire throws an explosive cartridge.

While it is raised:

| | Player 1 | Player 2 |
| --- | --- | --- |
| Directions | Arrow keys, or your movement keys | `I` `K` `J` `L` (up, down, left, right) |
| O button | `Z` or `C` | `U` |
| X button | `X`, or fire | `O` |

| Key | Action |
| --- | --- |
| `Enter` or alt-fire | Open or close the cartridge menu |
| `[` `]` or `PageUp` `PageDown` | Previous or next cartridge |
| `P` | Pause |
| `B` | Mute |
| `V` | Change the view: centred, in the corner, or only on the weapon |
| `Q` | Put the Game Boy away |

Some cartridges read the keyboard themselves (`devkit-input.p8`, for example). While one runs, these keys go to the
cartridge instead, and alt-fire opens the menu, where you can also put the Game Boy away.

In the cartridge menu, up and down choose a cartridge and fire starts it. Press `F` to toggle a favourite,
`R` or `Backspace` to go back, and `Enter` or alt-fire to toggle the menu. Saved games last until you leave the server.

**Watching.** When you spectate a player who is using a Game Boy, you see their screen and buttons and hear their
game. `cmd gameboy_spec_next` moves on to the next player with a Game Boy, `cmd gameboy_spec_free` stops watching, and
`cmd gameboy` opens a Game Boy of your own.

**Your own cartridges.** Put `.p8` or `.p8.png` files in `assets/gameboy/data/p8/`, subfolders included, and build
again. You can also put them in a pack of your own, under `data/p8/`, and add that pack to `sv_mod_packs`.
Only add cartridges whose licence lets you hand them on: the server sends them to every player. Git ignores
additional files there, but the build includes your own cartridges in the server pack.

**The bundled cartridges.** `elephant.p8` (Elephant in the Room, the one a new Game Boy starts with), `frog.p8` (Froggo
Adventure), `starfall.p8` (Starfall), and two test cartridges, `conformance.p8` and `devkit-input.p8`.

**Two optional cartridges.** The original mod also has `goat.p8` (GOAT) and `smb.p8` (Super Mario Bros. for PICO-8).
They are not in this repository because their licences do not clearly allow it. To download them for yourself:

```bash
./scripts/download-packs.sh --optional-carts       # Windows: ./scripts/download-packs.ps1 -OptionalCarts
```

This also downloads the required Quake packs if you do not have them yet. The cartridges go to
`XonData/mods/smbmod/carts` in your home folder, or to the folder in the environment variable `SMBMOD_CARTS_DIR`.
The tests can read the optional files there. Both build scripts exclude these two filenames from the server pack
even if they have been copied into the asset tree.

## Licence and credits

The code is free software under the **GNU General Public License, version 3** (`LICENSE`), as is the mod it is based on.

- **MarioSMB** and the contributors to `MarioSMB/modpack`: the original mod, its design, and the Game Boy with its
  models and sounds
- **Team Xonotic** and its contributors: the game that mod was made for
- **The Vortex Arena contributors**: the game and the mod interface used here
- **id Software**: Quake
- **Lexaloffle Games**: PICO-8, and its font and palette (CC0). This project is not affiliated with Lexaloffle.

The bundled cartridges belong to their authors and keep **their own licences**.
They are under the GPL, MIT or CC0; `assets/gameboy/data/p8/LICENSES.md` has the list and the licence texts. The two
optional cartridges are not distributed here: `goat.p8`, by Vicente Romero, is CC BY-NC-SA 4.0, which does not allow
commercial use, and no licence is recorded for `smb.p8`. The Quake packs have terms of their own as well.
