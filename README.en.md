<div align="center">

# WarOne

**Launcher and tooling for a private Warface server**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/platform-Windows-0078D6?style=flat-square)](#requirements)
[![Game build](https://img.shields.io/badge/build-1.11700.452.21500-00D96A?style=flat-square)](#which-game-version-this-is-for)
[![Languages](https://img.shields.io/badge/languages-PT%20%C2%B7%20EN%20%C2%B7%20RU-lightgrey?style=flat-square)](#languages)

[Português](README.md) · **English** · [Русский](README.ru.md)

</div>

---

WarOne replaces the original Warface launcher with one that talks to your own server.
It checks the account before starting the game, verifies the client files, shows the
signed-in player's profile and handles local settings.

The server itself is [IgEmulator](https://github.com/ivanygames/igemulator). This
repository holds the launcher, the API that feeds it and the scripts that keep an
installation running.

---

## Which game version this is for

| | |
|---|---|
| **Build** | `1.11700.452.21500` |
| **Region** | `br` (Brazil) |
| **Client** | Warface, as distributed by Level Up |

Other builds use a different protocol and data format. The launcher will probably
connect, but the emulator will reject the client and the file manifest will not match.

---

## What it does

**Before starting the game**

- Checks login and password by speaking XMPP directly to the server, so a wrong
  password shows up here and not a minute later, inside the game.
- Verifies client files against a manifest published by the server, and downloads
  whatever is missing or different.
- Remembers the login with the password protected by Windows DPAPI: only the same
  Windows account, on the same machine, can read it back.

**While it is open**

- Shows the profile coming from the server: nickname, rank with insignia, all three
  currencies, clan and progress toward the next rank.
- Carries news, a player ranking and a clan ranking, with search and pagination.
- Says whether the server is available, under maintenance or offline, and blocks the
  play button when playing is not possible.

**Looking after the installation**

- Cleans up run logs, which the game creates and never deletes.
- Answers the "Too many apps" dialog the game shows when dedicated servers run on the
  same machine.
- Runs one at a time. If a launcher is already open, it asks that one to close first.

---

## What it does not do yet

- **Update itself.** A new version is still delivered by hand.
- **Installer.** For now you unpack a folder.
- **Store.** The balance is shown, but there is no way to spend it from the launcher.
- **Chunked file comparison.** Verification compares whole files, so changing one
  texture inside an 800 MB `.pak` means downloading all 800 MB.

---

## Requirements

**To play**

- Windows 10 or 11
- The Warface client on the build above
- A running WarOne server, and its address

No .NET install needed: the executable carries the runtime.

**To host**

- Node.js and MongoDB (both ship in the server package)
- The emulator ports free on the machine

**To build**

- [.NET SDK 10.0](https://dotnet.microsoft.com/download) or newer

---

## Usage

### Playing

1. Unpack the client package.
2. Run `WarOne.exe`.
3. On first run, point it at the server address in settings.
4. Sign in with the login and password the server owner gave you.

The launcher starts in your Windows language. To change it, use the selector in the
corner of the sign-in screen; your choice then applies on every later start.

### Hosting

The scripts in [`servidor/scripts`](servidor/scripts) cover the installation lifecycle:

| Script | What it does |
|---|---|
| `INSTALAR-TUDO.ps1` | prepares an installation from scratch |
| `INICIAR-SERVIDOR.ps1` | starts database, emulator and dedicated servers |
| `PARAR-SERVIDOR.ps1` | stops only this installation's processes |
| `CRIAR-CONTA.ps1` | creates a player account |
| `GERAR-MANIFESTO.ps1` | publishes the file list used by verification |
| `EMPACOTAR.ps1` | builds the distribution package without local data |
| `VERIFICAR-SAUDE.ps1` | reports what is up and what is not |
| `LIMPAR.ps1` | removes accumulated run logs |

All of them run in dry-run mode by default and only act with an explicit flag.

### Building

```bash
git clone https://github.com/OTheMandaloriano/WarOne.git
cd WarOne/launcher/src/WarOne
dotnet publish -c Release
```

The result is a single self-contained executable.

A clean clone builds and runs without the images: they are third-party artwork and stay
out of the repository. The script
[`ferramentas/baixar-assets.ps1`](ferramentas/baixar-assets.ps1) assembles the
`Recursos` folder, and the launcher handles each image being absent.

---

## Languages

Portuguese, English and Russian. The launcher starts in your Windows language when it
is one of the three, and in English when it is not.

Adding a language means adding one line to
[`Nucleo/Idioma.cs`](launcher/src/WarOne/Nucleo/Idioma.cs), a dictionary with the same
keys and a flag image. No screen needs to be touched.

---

## Layout

```
WarOne/
├── launcher/          the C# and WPF launcher
│   ├── src/WarOne/
│   └── exemplos/      configuration templates
├── servidor/          server scripts, API and documentation
│   ├── scripts/
│   ├── bats/
│   └── exemplos/
├── cliente/           player-side scripts
├── ferramentas/       development utilities
└── docs/              project state, decisions and findings
```

Technical documentation lives in [`docs/`](docs), in Portuguese. Start with
[`docs/ESTADO.md`](docs/ESTADO.md), which describes where the project stands.

---

## How it works

### Sign-in

The launcher speaks the same protocol as the game, enough to know whether the password
is valid:

1. Opens TCP on the login port and sends the XMPP header.
2. Upgrades to TLS.
3. Authenticates with SASL PLAIN.

SASL PLAIN carries `\0login\0version~password`. Version and password travel together,
separated by a tilde, which is why the password cannot contain that character.

The server certificate is self-signed, so normal validation would fail and is skipped.
That opens no hole: the password on the wire is the same one the game sends next
through the same channel, and the server is chosen by the user in the config file.

### File verification

Two levels, and the difference between them is why both exist:

- **Quick**, on startup: checks existence and size. Finishes in seconds on a
  multi-gigabyte game because it reads no file contents.
- **Full**, on the repair button: computes SHA-256 for every file. Catches corruption
  that size does not, and therefore reads every byte from disk.

Anything that differs is written to a temporary file and only then moved into place: a
dropped connection leaves the temporary half-written, not the file the game needs.

---

## About the original launcher

Level Up's launcher is present in the game files but does not open. It waits on an
update service that went away when the game shut down in Brazil, and hangs waiting for
a reply that never comes.

The executable is .NET without obfuscation, so what it did is readable. That is where
the understanding of the sign-in protocol implemented here came from.

---

## Credits

Developed by [**@OTheMandaloriano**](https://github.com/OTheMandaloriano).

The server is [IgEmulator](https://github.com/ivanygames/igemulator), by Ivan Ygames.
Reading the game's `.pak` files follows the path of
[WFPakCrypt](https://github.com/n1kodim/WFPakCrypt), by n1kodim.

---

## License and legal notice

Personal project, with no affiliation whatsoever to **Crytek** or **Level Up Games**.

Warface is a trademark and property of Crytek. This repository distributes neither the
game nor any of its files: it contains only original code and scripts. The images the
launcher uses are third-party artwork and are deliberately kept out of the repository.

The goal is preservation and study of a game no longer operated in Brazil.
