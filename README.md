<div align="center">

# Replanted Online
**A peer-to-peer multiplayer mod for _Plants vs. Zombies: Replanted_ on Steam.**

[![License](https://img.shields.io/github/license/D1GQ/ReplantedOnline?style=flat-square)](https://github.com/D1GQ/ReplantedOnline/blob/HEAD/LICENSE)
[![Stars](https://img.shields.io/github/stars/D1GQ/ReplantedOnline?style=flat-square&logo=github)](https://github.com/D1GQ/ReplantedOnline/stargazers)
[![Issues](https://img.shields.io/github/issues/D1GQ/ReplantedOnline?style=flat-square)](https://github.com/D1GQ/ReplantedOnline/issues)
[![Last commit](https://img.shields.io/github/last-commit/D1GQ/ReplantedOnline?style=flat-square)](https://github.com/D1GQ/ReplantedOnline/commits)

[![MelonLoader](https://img.shields.io/badge/MelonLoader-0.7.2-brightgreen?style=flat-square)](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.2)
[![.NET SDK](https://img.shields.io/badge/.NET_SDK-8.0.102%2B-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Platform](https://img.shields.io/badge/platform-Steam-1b2838?style=flat-square&logo=steam&logoColor=white)](#installation)

[![Discord](https://img.shields.io/badge/Discord-Join-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/9PN4gxHC4B)
[![GameBanana](https://img.shields.io/badge/GameBanana-Visit-FFD800?style=for-the-badge)](https://gamebanana.com/mods/747249)

<img alt="Replanted Online" src="/assets/PVZR-Online-Promo-Logo.png" width="100%" />

[About](#about) · [Installation](#installation) · [Building](#building-from-source) · [Project structure](#project-structure) · [Support](#support) · [Legal Inquiries](#legal-inquiries)

</div>

---

## About

Replanted Online adds balance changes and lets you play **Versus Mode** over direct peer-to-peer connections, with no need for Parsec or Steam Remote Play.

> [!IMPORTANT]
> You must own a legitimate Steam copy of Plants vs. Zombies: Replanted to use this mod.

## Installation

### Requirements

| Dependency | Version |
| --- | --- |
| [MelonLoader](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.2) | 0.7.2 |
| [BloomEngine](https://gamebanana.com/mods/640948) | See GameBanana |

> [!NOTE]
> Launch the game once after installing MelonLoader so the required assemblies are generated.

## Building from source

### Prerequisites

- [Microsoft Visual Studio](https://visualstudio.microsoft.com/) with the .NET desktop development tools
- .NET SDK 8.0.102 or newer

### Steps

1. Clone the repository:

   ```bash
   git clone https://github.com/D1GQ/ReplantedOnline.git
   cd ReplantedOnline
   ```

2. Run the setup script to configure all required dependencies:

   ```bat
   setup.bat
   ```

3. When prompted, enter your game's MelonLoader directory, for example:

   ```text
   C:\Program Files (x86)\Steam\steamapps\common\PVZ Replanted\MelonLoader
   ```

4. Open `ReplantedOnline.sln` in Visual Studio and build in the `Release` configuration.

## Project structure

<details>
<summary><b>Gameplay</b></summary>

| Path | Contents |
| --- | --- |
| `src/Modules/Reloaded/Versus/Configs` | Plant and zombie configurations |
| `src/Modules/Reloaded/Versus/Gamemodes` | Gamemode setup and logic |
| `src/Modules/Reloaded/Versus/Arenas` | Arena setup and logic |
| `src/Managers/Reloaded/VersusLobbyManager.cs` | Lobby logic and states |
| `src/Managers/Reloaded/VersusGameplayManager.cs` | Gameplay logic and states |
| `src/Managers/Reloaded/VersusEndGameManager.cs` | Endgame logic and states |

</details>

<details>
<summary><b>Networking</b></summary>

**Client**

| Path | Contents |
| --- | --- |
| `Client/ReloadedMatchmaking.cs` | Steamworks matchmaking |
| `Client/ReplantedLobby.cs` | Steamworks and LAN lobbies |
| `Client/ReplantedLobbyData.cs` | Lobby data |
| `Client/Packet` | Handlers for routed packets |
| `Client/RPC` | Handlers for static RPCs |
| `Client/Object/Gameplay` | Synced gameplay network objects |

**Server and transport**

| Path | Contents |
| --- | --- |
| `Client/Routing/Transport` | Networking transports |
| `Client/Routing/NetworkManager.cs` | Packet routing and dispatching |
| `Server/Lan` | LAN testing server |

**Serialization**

| Path | Contents |
| --- | --- |
| `Serialization/PacketWriter.cs` | Binary serialization |
| `Serialization/PacketReader.cs` | Binary deserialization |
| `Serialization/Messages` | Serialized packet message types |
| `Serialization/FastResolvers` | Fast serialization resolvers |

</details>

<details>
<summary><b>Harmony patches and hooks</b></summary>

| Path | Contents |
| --- | --- |
| `src/Patches/Reloaded/Client` | Local client code |
| `src/Patches/Steam` | Steam client |
| `src/Patches/Misc` | Miscellaneous |
| `src/Patches/Reloaded/Gameplay` | Versus gameplay |
| `src/Patches/Reloaded/Gameplay/UI` | Versus UI |
| `src/Patches/Reloaded/Gameplay/Versus` | Versus logic |
| `src/Patches/Reloaded/Gameplay/Networked` | Syncing Versus logic across the network |
| `src/Patches/Reloaded/Gameplay/Plants` | Syncing plant-specific logic |
| `src/Patches/Reloaded/Gameplay/Zombies` | Syncing zombie-specific logic |
| `src/Patches/Reloaded/Gameplay/Arenas` | Arena-specific logic |
| `src/Patches/Hooks` | Hooks for code Harmony has trouble patching |

</details>

## Support

- **Bugs:** [open an issue](https://github.com/D1GQ/ReplantedOnline/issues)
- **Community:** [join the Discord](https://discord.gg/9PN4gxHC4B)

## Legal Inquiries
- **Email:** replantedonlineofficial@gmail.com

<sub>This is an unofficial mod permitted under the Plants vs. Zombies Mod Policy. Plants vs. Zombies game materials, copyrights, and trademarks are the property of Electronic Arts Inc. Electronic Arts and PopCap have not endorsed and are not responsible for the operation or content of this mod.</sub>
