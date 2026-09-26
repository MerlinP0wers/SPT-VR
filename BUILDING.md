# Building the SPT 4.1 compatibility port

This branch ports the stable SPT-VR 1.3 source to SPT 4.1 APIs. It does not incorporate the author's prerelease feature additions. The plugin version is 1.3.1. Compatibility has been compiled against the local SPT 4.1.5 installation; other 4.1 builds and actual headset behavior still need testing.

## Requirements

- Windows PowerShell or PowerShell 7.
- .NET 8 SDK (the installed 8.0.421 SDK was sufficient).
- An SPT 4.1.5 installation outside this repository, with its BepInEx/core files.
- The repository's existing `libs/Managed`, `libs/ModSupport`, and `libs backup/ModSupport` reference libraries. Installed Fika and supported optional-mod assemblies take precedence over those fallbacks. This build was checked with installed Fika.Core 2.4.2.

No additional downloads were needed on this machine. Visual Studio and a separate publicizer are not required.

## Build

Open PowerShell and run:

```powershell
Set-Location 'C:\Users\danko\OneDrive\Documents\GitHub\SPT-VR'
.\build.ps1 -SptPath 'D:\SPT_4.1'
```

The script creates compile-only reference copies under `.build/References`, builds both plugins in Release mode, and places the update in:

```text
.build/package/BepInEx/plugins/sptvr/SPT-VR.dll
.build/package/BepInEx/plugins/sptvr/SPT-VR-FikaSync.dll
```

The SPT directory is only read. The script does not install, launch, or change the game. Never deploy `.build/References`: those DLLs have their access visibility changed for compilation and are not runtime replacements.

To prepare references and then use an IDE:

```powershell
.\build.ps1 -SptPath 'D:\SPT_4.1' -PrepareOnly
```

Open `TarkovVR.sln` and build Release. Run the full script again to refresh the update package after further source edits. Reference preparation should be repeated when the SPT installation or optional mod versions change.

## Manual testing after building

The output is a plugin-only update, not the complete VR release. In a separate test installation, retain the stable v1.3 release's assets, bindings, configuration, and VR runtime files, then replace its two plugin DLLs with the build output. Keep a backup of the original DLLs. Do not mix the prerelease author's DLL with this companion build. For Fika sessions, use the matching companion on participating peers and the host as required by the original mod setup.

Check the BepInEx log for patch exceptions, missing methods, and missing fields during startup, menu loading, hideout entry, raid entry, and raid exit. Then exercise inventory/settings/insurance menus; movement and body IK; firearms, scopes, reloads, grenades and melee; food/medical actions; loot, doors, containers and body dragging; rendering and enabled upscalers. If using Fika, also test joining/hosting and remote arm, eating and dragging synchronization.

Compilation and static patch checks do not establish in-game VR or multiplayer correctness. The game was not launched or modified during this port.

## Verification on this machine

The full Release build completed with 0 errors and 166 compiler warnings (unused members, obsolete Unity APIs and existing source diagnostics). Both plugin DLLs were packaged. Static checks covered migrated Harmony targets and argument/field bindings; no in-game test was performed. SHA-256 checks of installed reference sources matched after the build.

