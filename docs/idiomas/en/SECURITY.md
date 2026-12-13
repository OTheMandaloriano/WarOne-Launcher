<!-- idiomas -->
<p align="right">
<a href="../../../SECURITY.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="SECURITY.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="../ru/SECURITY.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
</p>
<!-- /idiomas -->

# Security policy

## Reporting a vulnerability

Use [GitHub's private security report form](https://github.com/OTheMandaloriano/WarOne-Launcher/security/advisories/new). Do not publish exploit details in issues or Discord. Include the affected version, impact, and reproduction steps without attaching passwords, tokens, or player data.

## Data handling and known limits

- “Remember me” protects the password with Windows DPAPI for the current Windows account. Processes running under that account can still access the password in memory.
- TLS certificate validation is disabled for both XMPP login and the profile API. The connection encrypts traffic but does not verify the server's identity; an active interception can capture credentials. Until certificate validation or pinning is implemented, use only a trusted private network and do not use real credentials on public networks.
- IgEmulator's HTTP API on port 8081 has no authentication. Routes such as `/getaccount` can expose credentials and tokens. Keep the API and MongoDB restricted to `127.0.0.1`; do not forward these ports to the Internet.
- IgEmulator includes old components, including Node.js 13.14, and its default MongoDB has no authentication. Firewalling and local isolation are required parts of server configuration.

## Server operation

Expose only the ports needed by the client and matches. Review both Windows and provider firewalls. The repository health scripts check some of these boundaries but do not replace a review of the VPS configuration.

Functional issues without a security impact can be reported through [Issues](https://github.com/OTheMandaloriano/WarOne-Launcher/issues/new/choose). Do not include credentials, private IPs, or logs containing player data.
