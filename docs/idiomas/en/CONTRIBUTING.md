<!-- idiomas -->
<p align="right">
<a href="../../../CONTRIBUTING.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="CONTRIBUTING.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="../ru/CONTRIBUTING.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
</p>
<!-- /idiomas -->

# Contributing

Thanks for helping improve WarOne Launcher. Changes should preserve the supported Warface build and avoid exposing server or player data.

## Development setup

- Windows 10 or 11
- .NET 10 SDK with Windows Desktop support
- A Warface client for build `1.11700.452.21500` and a private server for end-to-end checks

Build the launcher:

```powershell
dotnet build launcher/src/WarOne/WarOne.csproj -c Release
```

Publish a self-contained Windows x64 executable:

```powershell
dotnet publish launcher/src/WarOne/WarOne.csproj -c Release -r win-x64 --self-contained true
```

To create the versioned ZIP, use a clean clone without local assets in `Recursos/`:

```powershell
powershell -File ferramentas\empacotar-release.ps1
```

The script reads the project version, publishes Windows x64, excludes PDB files, and writes a ZIP and SHA-256 file to `pacotes/`.

## Before submitting

1. Build the launcher and the relevant helper projects.
2. For changes to login, file verification, or process handling, describe the manual integration checks performed and the server/client build used.
3. Inspect the diff for credentials, player data, machine-specific paths, and generated artifacts.
4. Update Portuguese, English, and Russian user-facing documentation when behavior changes.

The project uses categorized commit titles, for example `[fix] validate the configured game folder`. Keep each commit focused and explain non-obvious decisions in its body.

Do not commit `bin/`, `obj/`, machine-specific `launcher.config.json`, server databases, logs, extracted game assets, or the local application icon. The examples under `launcher/exemplos/` are safe templates.

## Reports

Use [Issues](https://github.com/OTheMandaloriano/WarOne-Launcher/issues) for functional bugs and feature requests. Report vulnerabilities through the private channel in [SECURITY.md](SECURITY.md).
