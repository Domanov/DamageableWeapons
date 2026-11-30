# DMNV-DamageableWeapons

Bullets, grenade fragments and blasts that hit a weapon lower its durability. The loss depends on the projectile's energy (caliber and speed; for fragments, their damage value), penetration, hit angle, the part that was hit (barrel and receiver/slide count most) and a random roll.

- **Every gun in the world:** in hands, slung on the back or holstered, lying on the ground, and left on bodies. Custom weapons from other mods work automatically (parts are recognised by item class).
- **Guns catch bullets:** each part resists like a thin plate. Weaker rounds stop in the gun, stronger ones go through weakened (setting: Off / SlowOnly / StopAndSlow).
- **Bots:** guns this mod damaged can jam. A hard barrel hit can jam the next shot (players too). A bot whose gun is shot out switches to its second gun or pistol, or to melee.
- **Impact effects:** the game's impact sound for the part's material; HollywoodFX sparks when HollywoodFX is installed.
- **Notification** when your own gun is hit; optional `overrides.json` for per-template part and multiplier corrections.

Author: DMNV · GUID: `com.dmnv.damageableweapons` · Target: SPT ~4.1.6 · client-only BepInEx plugin

- Client → `C:\Games\SPT\BepInEx\plugins\DMNV-DamageableWeapons\`

Build: `dotnet build Client` (deploys to the dev install). Tests: `dotnet test Tests`. Release zip (client + Fika bridge): `dotnet build Fika -c Release` → `dist\DMNV-DamageableWeapons-<version>.zip`.

Fika co-op: `DamageableWeapons.Fika.dll` (next to the client DLL, loaded only when Fika is installed) syncs hits. Each gun's owner applies its hits (a human's guns on their own client; bots', ground and corpse guns on the host) and broadcasts the resulting durability to everyone. Without the bridge DLL, hits stay off in co-op. Every player needs the same mod version.

Mods that interact:
- *HollywoodFX* (optional) provides the spark particles.
- *SAIN* is supported for bot weapon switching.
- *Cobra's Durability Tweaks* can turn malfunctions off, which hides the jam effect.
- *Component Wear* changes how weapon durability is tracked; not tested together yet.
