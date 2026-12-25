PICO-8 Cartridges & Assets: Licences and Attribution
====================================================

PICO-8 font and 16-colour palette: Lexaloffle Games (CC0).

Bundled cartridges
------------------

These five are in this repository and in `zzz-smbmod-gameboy.pk3`.

| File | Title | Author and source | Licence |
| --- | --- | --- | --- |
| `conformance.p8` | PICO-8 conformance and sound test | The SMB modpack (https://github.com/MarioSMB/modpack) | GPL-3.0, with the modpack (text: `LICENSE` in the repository root) |
| `devkit-input.p8` | Mouse and keyboard input test | The SMB modpack (https://github.com/MarioSMB/modpack) | GPL-3.0, with the modpack (text: `LICENSE` in the repository root) |
| `elephant.p8` | Elephant in the Room | Csaba Ekart, "ekaktusz" (https://github.com/ekaktusz/elephant) | MIT, text below |
| `frog.p8` | Froggo Adventure | Manon, "manon-gfx" (https://github.com/manon-gfx/pico-8-game) | MIT, text below |
| `starfall.p8` | Starfall | fps.gratis | CC0 1.0, as stated at the top of the cartridge (https://creativecommons.org/publicdomain/zero/1.0/) |

Optional cartridges, not distributed here
-----------------------------------------

These two are neither in this repository nor in the packs built from a clean checkout.
`scripts/download-packs.sh --optional-carts` (`scripts/download-packs.ps1 -OptionalCarts`) downloads them from the
original modpack to your own computer. `.gitignore` keeps local copies out of git.

| File | Title | Author and source | Licence |
| --- | --- | --- | --- |
| `goat.p8` | GOAT (Goat On A Tower) | Vicente Romero (https://github.com/vteromero/goat) | CC BY-NC-SA 4.0 (https://creativecommons.org/licenses/by-nc-sa/4.0/): no commercial use, so not compatible with the GPL |
| `smb.p8` | Super Mario Bros. for PICO-8 (`smbp8`) | JadeLombax and Jwinslow23 (https://www.lexaloffle.com/bbs/?pid=smbp8) | None recorded in the modpack: no known permission to redistribute it |

A server sends its cartridges to every player who joins, which is redistribution. Check that you may do that before
you add either of them to a server's packs.

MIT License (`elephant.p8`, `frog.p8`)
--------------------------------------

`elephant.p8`: Copyright (c) 2024 Csaba Ekart

`frog.p8`: Copyright (c) 2024 Manon

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
