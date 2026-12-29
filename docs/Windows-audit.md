# Windows audit for 0.1.2-local.1

This record covers the local test ZIP with SHA-256
`cb6a58dc1087df42da3177f3af290b10dee8a634e926dde09fd6b16748a851cf`.
The [inventory](windows-audit.sha256) covers the 100 native DLLs and executables
under Jeu and three launcher files. The archive passed the 145-file inventory
and checksum checks. The [VirusTotal report](https://www.virustotal.com/gui/file/cb6a58dc1087df42da3177f3af290b10dee8a634e926dde09fd6b16748a851cf)
had three detections at review time. Their cause remains unresolved.
These checks establish file identity, not a security clearance.

## Launcher build

[Windows CI run](https://github.com/Stevenw0/Mario-Party-4-PC/actions/runs/52505395406)
built the launcher twice from commit 60dc67afd503cd222d54198afec4678872aa6f51.
Both builds matched a separate local rebuild with PowerShell 7.6.9.
The runner used PowerShell 7.6.11. Both used the .NET 10.0.16 runtime.
The test ZIP used PowerShell 7.7.0. Its MP4.exe and runtime configuration match CI.
Online.dll differs. The SHA-256 from the 7.6 builds is
`abcab05db0ae052238518cc14cc9fab56cd4a952237850a2a356203219f60091`.
The compiler comes from PowerShell. Use [the build instructions](Compilation.md)
and compare like toolchains. Neither launcher binary carries an Authenticode signature.

## Runtime provenance

All 100 native binaries matched the existing local Windows install from the clean
build used for packaging. CI did not rebuild the native game.

- [nod](https://github.com/encounter/nod/releases/tag/v2.0.0-alpha.12),
  [SDL3](https://github.com/encounter/sdl3-build/releases/tag/v3.4.10) and
  [Dawn](https://github.com/encounter/dawn/releases/tag/v20260807.225922)
  supplied five matching prebuilt DLLs, including dxcompiler.dll and dxil.dll.
- libpng16.dll and zlib1.dll matched the local dependency build outputs.
  All 610 regular libpng 1.6.58 source files matched upstream. Of 355 zlib-ng
  2.3.3 files, 354 matched exactly. The ARM header had Windows line endings and
  the compiler guard from Aurora's PatchZlib.cmake. Independent binary
  reproduction of these two libraries was outside this check.

Run `python qa/verify-upstream.py` with Python 3.11+ to compare five binary
hashes and the two source archive hashes. It downloads upstream inputs in memory.
The local source tree comparison above was a separate manual check.

## Launcher and network review

The Windows bootstrapper invokes dotnet from Program Files. The game launch
paths in DeckSession.cs, Lobby.cs and Play.cs disable shell execution.
No elevation request was found in the reviewed launch paths. Play.cs restricts
the named pipe to the current user. Room.cs checks the invitation certificate
fingerprint. Browser discovery observes a certificate on first contact, so
a displayed room name alone does not authenticate the host. Share invitations
and room passwords privately.

Lease.cs restricts UPnP requests to the default gateway, disables HTTP
redirects and checks mapping ownership before removal. The simulated gateway
and loopback QUIC tests passed locally and in CI, including wrong password
rejection. No physical router, external multiplayer session or full native
security assessment was included.
