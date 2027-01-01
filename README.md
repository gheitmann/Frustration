# Frustration

## Original project

- Original repository: https://svn.code.sf.net/p/mp-plugins/code/trunk/plugins/Frustration/
- Original author(s): Mark Koenig (kroko)
- Licence: No licence file was found in the original repository; all rights remain with the author.
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

Frustration dice game plugin for MediaPortal 1.39 (x86 and x64).

Ported to **MediaPortal 1.39** and built for **x86 and x64**. The plugin assembly is
AnyCPU, so the same DLL runs in both clients.

## Installation

Ready-made package: `dist/Frustration-0.3.2.0.mpe1` - install it from
MediaPortal Configuration via *Extensions -> File -> Install package*. The
package installs only `Plugins\Windows\Frustration.dll`; the `MyFrustration.xml`
layout is maintained by the MediaPortal 1.39 skins (Titan, DefaultWideHD and the
other maintained skins).

## Building

Requirements: Visual Studio Build Tools (MSBuild) and a MediaPortal 1.39
installation (`C:\Program Files\Team MediaPortal\MediaPortal` for the 64-bit
client, the x86 installation path for the 32-bit client).

```
msbuild MyFrustration/MyFrustration/MyFrustration.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU ^
  /p:MediaPortalInstallPath="C:\Program Files\Team MediaPortal\MediaPortal\"
```

## Status

* builds against MediaPortal 1.39 (Release) with 0 errors
* 0.3.2.0: package cleanup - all `%Skin%` files removed; the package ships only
  the plugin DLL, the skins own `MyFrustration.xml`
* 0.3.0.1: replaced legacy Blue3 `font16` with `TitanLight16` in the Titan skin XML
* window 32647501 opens with Ludo board, dice and controls in the MediaPortal 1.39 Titan test client
* package passes release preflight and portable client smoke test

Origin and licence: see `NOTICE.md`.

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (Frustration, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![Frustration - Apollo - Interaction state](docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![Frustration - Apollo - Main window](docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![Frustration - Ares - Interaction state](docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![Frustration - Ares - Main window](docs/screenshots/x64-Ares-main-01.png) |
