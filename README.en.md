<div align="center">

# WarOne

**Launcher and tooling for a private Warface server**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![WPF](https://img.shields.io/badge/WPF-XAML-0C54C2?logo=windows&logoColor=white)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Node.js](https://img.shields.io/badge/Node.js-API-339933?logo=nodedotjs&logoColor=white)](https://nodejs.org)
[![MongoDB](https://img.shields.io/badge/MongoDB-4.4-47A248?logo=mongodb&logoColor=white)](https://www.mongodb.com)
[![PowerShell](https://img.shields.io/badge/PowerShell-scripts-5391FE?logo=powershell&logoColor=white)](https://learn.microsoft.com/powershell/)

[![Game build](https://img.shields.io/badge/build-1.11700.452.21500-00D96A?style=flat-square)](#version)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?style=flat-square&logo=windows11&logoColor=white)](#requirements)
[![Languages](https://img.shields.io/badge/languages-PT%20%7C%20EN%20%7C%20RU-lightgrey?style=flat-square)](#languages)
[![Pre-release](https://img.shields.io/badge/release-0.2.0--rc.2-orange?style=flat-square)](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.2)
[![License](https://img.shields.io/badge/license-MIT-blue?style=flat-square)](LICENSE)

<p align="center">
<a href="README.md"><img src="launcher/src/WarOne/Recursos/bandeiras/br.png" width="24" alt="Português" title="Português" /></a>
<a href="README.en.md"><img src="launcher/src/WarOne/Recursos/bandeiras/us.png" width="24" alt="English" title="English" /></a>
<a href="README.ru.md"><img src="launcher/src/WarOne/Recursos/bandeiras/ru.png" width="24" alt="Русский" title="Русский" /></a>
</p>

</div>

---

WarOne replaces the original Warface launcher with one that talks to your own server.
It checks the account before starting the game, verifies the client files, shows the
signed-in player's profile and handles local settings.

The server itself is [IgEmulator](https://github.com/ivanygames/igemulator). This
repository holds the launcher, the API that feeds it and the scripts that keep an
installation running.

**[Download 0.2.0-rc.2](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.2) · [Changelog](CHANGELOG.en.md) · [Contribute](CONTRIBUTING.md) · [Security](SECURITY.md)**

**[Game version](#version) · [Screenshots](#screenshots) · [What it does](#what-it-does) · [Requirements](#requirements) · [Usage](#usage) · [Languages](#languages) · [Layout](#layout) · [Internals](#internals) · [Roadmap](#roadmap) · [Credits](#credits)**

---

## <img src="docs/assets/icons/monitor.svg" width="22" height="22" align="top" alt="" /> &nbsp;Screenshots

<a name="screenshots"></a>

<div align="center">
<a href="docs/screenshots/en/home.png"><img src="docs/screenshots/en/home.png" width="720" alt="WarOne Launcher home page in English" /></a>
<br>
<sub>English home page. Account names, avatar, and profile data are masked.</sub>
</div>

<details>
<summary><b>View the other 10 English screenshots</b></summary>

<br>

The sign-in and language-menu captures preserve the supplied layout. In RC2, the flag and language name are centered above the sign-in fields.

<table>
<tr><td align="center"><b>Startup</b><br><a href="docs/screenshots/en/splash.png"><img src="docs/screenshots/en/splash.png" width="360" alt="English startup screen" /></a></td><td align="center"><b>Sign-in</b><br><a href="docs/screenshots/en/login.png"><img src="docs/screenshots/en/login.png" width="360" alt="English sign-in screen, fields masked" /></a></td></tr>
<tr><td align="center"><b>Language menu</b><br><a href="docs/screenshots/en/language.png"><img src="docs/screenshots/en/language.png" width="360" alt="Menu showing the three available languages" /></a></td><td align="center"><b>Server check</b><br><a href="docs/screenshots/en/server-checking.png"><img src="docs/screenshots/en/server-checking.png" width="360" alt="Server check in English" /></a></td></tr>
<tr><td align="center"><b>Server available</b><br><a href="docs/screenshots/en/server-online.png"><img src="docs/screenshots/en/server-online.png" width="360" alt="Server available in English" /></a></td><td align="center"><b>News</b><br><a href="docs/screenshots/en/news.png"><img src="docs/screenshots/en/news.png" width="360" alt="News page in English" /></a></td></tr>
<tr><td align="center"><b>Rankings</b><br><a href="docs/screenshots/en/ranking.png"><img src="docs/screenshots/en/ranking.png" width="360" alt="Player and clan rankings, names and data masked" /></a></td><td align="center"><b>Profile</b><br><a href="docs/screenshots/en/profile.png"><img src="docs/screenshots/en/profile.png" width="360" alt="Player profile, personal data masked" /></a></td></tr>
<tr><td align="center"><b>Settings</b><br><a href="docs/screenshots/en/settings.png"><img src="docs/screenshots/en/settings.png" width="360" alt="Settings in English" /></a></td><td align="center"><b>About</b><br><a href="docs/screenshots/en/about.png"><img src="docs/screenshots/en/about.png" width="360" alt="About page, owner identifiers masked" /></a></td></tr>
</table>

<p><a href="docs/screenshots/en/README.md">Full gallery with captions</a></p>
</details>

---

## <img src="docs/assets/icons/gamepad.svg" width="22" height="22" align="top" alt="" /> &nbsp;Compatibility

<a name="version"></a>

| | |
|---|---|
|  **Build** | `1.11700.452.21500` |
|  **Region** | `br` (Brazil) |
|  **Client** | Warface, as distributed by Level Up |

> [!IMPORTANT]
> Other builds use a different protocol and data format. The launcher will probably
> connect, but the emulator will reject the client and the file manifest will not match.

---

## <img src="docs/assets/icons/shield-check.svg" width="22" height="22" align="top" alt="" /> &nbsp;Features

<a name="what-it-does"></a>

<table>
<tr>
<td width="33%" valign="top">

### <img src="docs/assets/icons/security.svg" width="20" height="20" align="top" alt="" /> &nbsp;Before starting

Checks login and password by speaking XMPP directly to the server, so a wrong password
shows up here and not a minute later, inside the game.

Verifies client files against a manifest published by the server, and downloads
whatever is missing.

Remembers the login with the password protected by Windows DPAPI.

</td>
<td width="33%" valign="top">

### <img src="docs/assets/icons/server.svg" width="20" height="20" align="top" alt="" /> &nbsp;While it is open

Shows the profile coming from the server: nickname, rank with insignia, all three
currencies, clan and progress toward the next rank.

Carries news, a player ranking and a clan ranking, with search and pagination.

Says whether the server is available, under maintenance or offline.

</td>
<td width="33%" valign="top">

### <img src="docs/assets/icons/download.svg" width="20" height="20" align="top" alt="" /> &nbsp;Looking after the install

Cleans up run logs, which the game creates and never deletes.

Answers the "Too many apps" dialog the game shows when dedicated servers run on the
same machine.

Runs one at a time, and closes when the game starts.

</td>
</tr>
</table>

---

## <img src="docs/assets/icons/server.svg" width="22" height="22" align="top" alt="" /> &nbsp;Requirements

<a name="requirements"></a>

### To play

| Icon | Requirement | Version | Note |
|---|---|---|---|
| <img src="docs/assets/icons/monitor.svg" width="18" height="18" alt="" /> | **Windows** | 10 or 11 | |
| <img src="docs/assets/icons/gamepad.svg" width="18" height="18" alt="" /> | **Warface client** | build above | the launcher does not distribute the game |
| <img src="docs/assets/icons/server.svg" width="18" height="18" alt="" /> | **WarOne server** | running | and its address |

> [!NOTE]
> No .NET install needed: the executable carries the runtime.

### To host

| Icon | Requirement | Note |
|---|---|---|
| <img src="docs/assets/icons/code.svg" width="18" height="18" alt="" /> | **Node.js** | ships in the server package |
| <img src="docs/assets/icons/database.svg" width="18" height="18" alt="" /> | **MongoDB** | ships in the server package |
| <img src="docs/assets/icons/network.svg" width="18" height="18" alt="" /> | **Free ports** | 5222, 5224, 5347, 8081, 8095, 27017 |

### To build

| Icon | Requirement | Minimum version |
|---|---|---|
| <img src="docs/assets/icons/code.svg" width="18" height="18" alt="" /> | **.NET SDK** | [10.0](https://dotnet.microsoft.com/download) |

---

## <img src="docs/assets/icons/download.svg" width="22" height="22" align="top" alt="" /> &nbsp;Install and use

<a name="usage"></a>

<details open>
<summary><b><img src="docs/assets/icons/gamepad.svg" width="18" height="18" align="top" alt="" /> &nbsp;Playing</b></summary>

<br>

1. Unpack the client package.
2. Run `WarOne.exe`.
3. On first run, point it at the server address in settings.
4. Sign in with the login and password the server owner gave you.

The launcher starts in your Windows language. To change it, use the selector in the
corner of the sign-in screen; your choice then applies on every later start.

</details>

<details>
<summary><b><img src="docs/assets/icons/server.svg" width="18" height="18" align="top" alt="" /> &nbsp;Hosting</b></summary>

<br>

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

> [!TIP]
> All of them run in dry-run mode by default and only act with an explicit flag.
> Run without arguments first to see what would happen.

</details>

<details>
<summary><b><img src="docs/assets/icons/code.svg" width="18" height="18" align="top" alt="" /> &nbsp;Building</b></summary>

<br>

```bash
git clone https://github.com/OTheMandaloriano/WarOne-Launcher.git
cd WarOne-Launcher/launcher/src/WarOne
dotnet publish -c Release
```

The result is a single self-contained executable.

To create the release ZIP, return to the clone root and run
`powershell -File ferramentas\empacotar-release.ps1`. It includes the three language flags and their licenses plus the
configuration example; it does not include the game client or extracted game artwork.

A clean clone builds and runs without game artwork. The three language flags are MIT
assets; game ranks, avatars, and currency art stay out of the repository. The script
[`ferramentas/baixar-assets.ps1`](ferramentas/baixar-assets.ps1) assembles the
optional game assets, and the launcher handles each image being absent.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Languages

<a name="languages"></a>

<div align="center">

| Flag | Language | Status |
|---|---|---|
| <img src="launcher/src/WarOne/Recursos/bandeiras/br.png" width="24" alt="" /> | Português | complete |
| <img src="launcher/src/WarOne/Recursos/bandeiras/us.png" width="24" alt="" /> | English | complete |
| <img src="launcher/src/WarOne/Recursos/bandeiras/ru.png" width="24" alt="" /> | Русский | complete |

</div>

The launcher starts in your Windows language when it is one of the three, and in English
when it is not. A manual choice wins and is saved. On the sign-in screen, the language
flag and name are centered above the login fields.

<details>
<summary>Adding a language</summary>

<br>

One line in [`Nucleo/Idioma.cs`](launcher/src/WarOne/Nucleo/Idioma.cs), a dictionary
with the same keys and a flag image. No screen needs to be touched.

A test checks that the tables share the same keys and that format placeholders
(`{0}`, `{1:N0}`) match across them: a placeholder present in one language and missing
in another throws at runtime, and only on the machine of whoever uses that language.

**Rank names are the exception.** They live in the game's localization files, one per
language, and are not translatable: "Sargento de 2ª Classe" is the name Crytek gave that
rank in Portuguese, and the Russian equivalent is a different name. Without the table for
the language in use, the launcher shows "Rank 21", which is honest.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Documentation

<a name="layout"></a>

```
WarOne/
├──   launcher/          the C# and WPF launcher
│   ├── src/WarOne/
│   └── exemplos/          configuration templates
├──   servidor/          server scripts, API and documentation
│   ├── scripts/
│   ├── bats/
│   └── exemplos/
├──   cliente/           player-side scripts
├──   ferramentas/       development utilities
└──   docs/              state, decisions and findings
```

<details>
<summary><b>Technical documentation</b></summary>

<br>

Written in Portuguese.

| Document | What it covers |
|---|---|
| [Screenshot gallery](docs/screenshots/README.md) | PT, EN, and RU launcher screens with personal data masked |
| [`ESTADO.md`](docs/ESTADO.md) | where the project stands and what comes next |
| [`ROADMAP.md`](docs/ROADMAP.md) | what comes after, with effort and payoff per item |
| [`API.md`](docs/API.md) | the API routes and what each returns |
| [`DECISOES.md`](docs/DECISOES.md) | why each choice was made |
| [`DESCOBERTAS.md`](docs/DESCOBERTAS.md) | what was learned the hard way |

</details>

---

## <img src="docs/assets/icons/code.svg" width="22" height="22" align="top" alt="" /> &nbsp;Architecture and details

<a name="internals"></a>

<details>
<summary><b><img src="docs/assets/icons/shield-check.svg" width="18" height="18" align="top" alt="" /> &nbsp;Sign-in</b></summary>

<br>

The launcher speaks the same protocol as the game, enough to know whether the password
is valid:

```
1. TCP on the login port  →  send the XMPP header
2. STARTTLS               →  upgrade to an encrypted connection
3. SASL PLAIN             →  \0login\0version~password
```

Version and password travel together, separated by a tilde, which is why the password
cannot contain that character.

The server certificate is self-signed, and the launcher accepts any certificate. TLS
encrypts traffic but does not verify the server identity; an active interception can
capture credentials. Until certificate validation or pinning is implemented, use only a
trusted private network and do not enter real credentials on public networks.

</details>

<details>
<summary><b><img src="docs/assets/icons/license.svg" width="18" height="18" align="top" alt="" /> &nbsp;File verification</b></summary>

<br>

Two levels, and the difference between them is why both exist:

| Level | When | What it checks | Cost |
|---|---|---|---|
| **Quick** | every start | exists and has the right size | seconds, on 5 GB |
| **Full** | repair button | SHA-256 of every file | reads every byte |

Anything that differs is written to a temporary file and only then moved into place: a
dropped connection leaves the temporary half-written, not the file the game needs.

> [!WARNING]
> Comparison is per whole file. Seventeen files carry 78.7% of the game's weight, and the
> largest is 811 MB: changing one texture inside it means downloading all 811 MB. Chunked
> comparison is on the [roadmap](docs/ROADMAP.md).

</details>

<details>
<summary><b><img src="docs/assets/icons/book-open.svg" width="18" height="18" align="top" alt="" /> &nbsp;About the original launcher</b></summary>

<br>

Level Up's launcher is present in the game files but does not open. It waits on an update
service that went away when the game shut down in Brazil, and hangs waiting for a reply
that never comes.

The executable is .NET without obfuscation, so what it did is readable. That is where the
understanding of the sign-in protocol implemented here came from.

</details>

---

## <img src="docs/assets/icons/roadmap.svg" width="22" height="22" align="top" alt="" /> &nbsp;Roadmap

<a name="roadmap"></a>

| Icon | Item | Why |
|---|---|---|
| <img src="docs/assets/icons/refresh-cw.svg" width="18" height="18" alt="" /> | **Chunked comparison** | today a kilobyte-sized fix can cost an 811 MB download |
| <img src="docs/assets/icons/download.svg" width="18" height="18" alt="" /> | **Installer** | shortcut, default folder and uninstall, which a ZIP does not give |
| <img src="docs/assets/icons/refresh-cw.svg" width="18" height="18" alt="" /> | **Launcher self-update** | a new version is still delivered by hand |
| <img src="docs/assets/icons/database.svg" width="18" height="18" alt="" /> | **Automatic database backup** | one corruption loses everything, and it happened once |
| <img src="docs/assets/icons/credits.svg" width="18" height="18" alt="" /> | **Accounts in the database** | creating one today requires a restart that drops everyone online |

[`ROADMAP.md`](docs/ROADMAP.md) covers each item with effort, payoff and prerequisites.

---

## <img src="docs/assets/icons/credits.svg" width="22" height="22" align="top" alt="" /> &nbsp;Credits

<a name="credits"></a>

<div align="center">

Developed by

[![GitHub](https://img.shields.io/badge/@OTheMandaloriano-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/OTheMandaloriano)

</div>

**Standing on the shoulders of:**

| Project | What it brought |
|---|---|
| [IgEmulator](https://github.com/ivanygames/igemulator) | the server, by Ivan Ygames |
| [WFPakCrypt](https://github.com/n1kodim/WFPakCrypt) | the path to reading `.pak` files, by n1kodim |

---

## <img src="docs/assets/icons/license.svg" width="22" height="22" align="top" alt="" /> &nbsp;License and notices

<a name="license"></a>

> [!NOTE]
> Independent project, not affiliated with **Crytek** or **Level Up Games**.

Warface is a trademark and property of Crytek. This repository **does not distribute the
game client or images extracted from it**. Project code is MIT licensed; that license does
not cover Warface marks, names, localized text, or artwork. See [NOTICE](NOTICE.md).

<div align="center">
<br>
<img src="docs/assets/icons/star.svg" width="16" height="16" align="top" alt="" /> &nbsp;<sub>If this project was useful, consider leaving a GitHub star.</sub>
</div>
