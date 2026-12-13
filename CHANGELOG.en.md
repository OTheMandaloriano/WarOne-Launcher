<!-- idiomas -->
<p align="right">
<a href="CHANGELOG.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="CHANGELOG.en.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="CHANGELOG.ru.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
</p>
<!-- /idiomas -->

# Changelog

## Unreleased

## [0.2.0-rc.2] — 2026-12-13

### Interface and documentation

- Centered language selector on the sign-in screen, showing both the flag and language name.
- Gallery of 31 PT/EN/RU screenshots with localized captions and masked account/profile data.
- READMEs now use local flags and Lucide icons instead of emoji; malformed tables are fixed.
- Language flags and their license notices are included in clean clones and release packages.
- The About screen now displays the full informational pre-release version.

## [0.2.0-rc.1] — 2026-12-13

First public release candidate for the Brazilian Warface client build `1.11700.452.21500`.

### Included

- WPF launcher for Windows x64 with Portuguese, English, and Russian UI.
- XMPP login, player profile, news and rankings through the configured private server.
- Client file verification and repair from the server manifest.
- Server operation scripts and a self-contained launcher publish profile.
- Local Lucide icons with their ISC license notice.

### Notes and limitations

- The launcher no longer includes the locally used third-party game icon or copied installation guides.
- TLS certificate identity validation is not implemented. Use only on a trusted private network; an active interception can capture credentials.
- Only the documented Brazilian client build is supported. Other builds have not been verified.
- Full client verification hashes whole files; incremental block downloads are not implemented.
- The release does not include the game client, extracted images, or the local third-party application icon.
- Keep the server HTTP API and MongoDB restricted to loopback; see [SECURITY.md](SECURITY.md).

## [0.1.0]

Initial functional baseline: XMPP login, server status, local settings, DPAPI credential storage, automatic handling of the game's “Too many apps” dialog, and a self-contained Windows executable.
