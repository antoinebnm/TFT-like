# TFT-Like Game

A tactical auto-battler game inspired by Teamfight Tactics, built with Unity 6.3 LTS and C#.

## Overview

This project implements a full auto-battler game featuring:
- **Chess-like grid combat system** with unit placement and positioning
- **Shop and economy system** for recruiting champions
- **Champion progression and abilities** with stat scaling
- **Visual feedback** with highlighting, drag-and-drop mechanics
- **Game state management** for rounds, battles, and progression

## Prerequisites

Before setting up your development environment, ensure you have:
- **Unity 6.3 LTS** (specifically version `6000.3.11f1`)
- **Git** for version control
- A text editor or IDE (Rider, Visual Studio, or VS Code recommended)
- At least **10GB free disk space** for the project and library

### Operating System Support
- **macOS** 10.13+
- **Windows** 10/11
- **Linux** (Ubuntu 18.04+)

## Installation & Setup

### 1. Clone the Repository

```bash
git clone <repository-url>
cd tft
```

### 2. Install Unity 6.3 LTS

Download and install [Unity 6.3.11f1](https://unity.com/download) from the Unity Hub or directly.

**Via Unity Hub:**
- Open Unity Hub → Installs → Add → Select `6000.3.11f1`
- Wait for installation to complete

**Via CLI:**
```bash
# macOS/Linux
/Applications/Unity/Hub/Editor/6000.3.11f1/Unity.app/Contents/MacOS/Unity -batchmode -createProject <path>

# Windows
"C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor\Unity.exe" -batchmode -createProject <path>
```

### 3. Open the Project

**Using Unity Hub:**
- Click "Add project from disk"
- Navigate to the cloned repository folder
- Select the `tft` directory and open

**Using CLI:**
```bash
/Applications/Unity/Hub/Editor/6000.3.11f1/Unity.app/Contents/MacOS/Unity -projectPath $(pwd)
```

The project will import on first load—this may take 5-10 minutes.

### 4. Install Dependencies

Dependencies are managed automatically via the Package Manager. On first load, Unity will:
- Resolve all NuGet packages
- Download required assets and plugins
- Compile all scripts

Monitor the console for errors during this process. If compilation fails, try:
- `Assets → Reimport All`
- Delete `Library/` folder and reimport

## Project Structure

```
tft/
├── Assets/
│   ├── Scripts/
│   │   ├── Champions/          # Unit logic, abilities, stats
│   │   ├── Shop/               # Shop system, unit pool, odds
│   │   ├── Economy/            # Gold, leveling, interest
│   │   ├── BoardManager/       # Grid, tiles, placement
│   │   ├── Core/               # Game initialization, scene loading
│   │   └── UI/                 # Game menus, HUD
│   ├── Prefabs/                # Reusable game objects
│   ├── Scenes/                 # Game levels and menus
│   ├── Sprites/                # 2D graphics and animations
│   ├── Editor/                 # Custom editor tools
│   └── Resources/              # Runtime data and configs
├── Packages/                   # Unity Package Manager dependencies
├── ProjectSettings/            # Unity project configuration
├── CLAUDE.md                   # Development guidelines
├── README.md                   # This file
└── scripts/                    # Build and utility scripts
```

## Development Workflow

### Running the Game

1. **In Unity Editor:**
   - Open `Scenes/MainMenu.unity`
   - Click Play (Cmd+P / Ctrl+P)

2. **Standalone Build:**
   ```bash
   /Applications/Unity/Hub/Editor/6000.3.11f1/Unity.app/Contents/MacOS/Unity \
     -projectPath $(pwd) \
     -executeMethod BuildScript.BuildGame \
     -batchmode -quit
   ```

### Code Standards

All C# code must follow the project's style guide:

**Format before committing:**
```bash
csharpier format Assets/Scripts/YourScript.cs
```

Key conventions:
- **Naming:** `PascalCase` for classes/methods, `camelCase` for fields
- **Organization:** Use `#region` to group related methods
- **Comments:** Write XML docs for public methods
- **Error Handling:** Null checks and defensive programming
- **Performance:** Profile with Unity Profiler before optimizing

Example:
```csharp
/// <summary>
/// Spawns a champion at the specified board position.
/// </summary>
/// <param name="championData">The champion configuration to spawn</param>
/// <param name="position">Grid coordinates for placement</param>
public void SpawnChampion(ChampionData championData, Vector2Int position)
{
    if (championData == null)
        throw new ArgumentNullException(nameof(championData));
    
    // Implementation...
}
```

### Git Workflow

**Committing changes:**
```bash
# Format C# files
csharpier format Assets/Scripts/YourFile.cs

# Stage only source files and .meta files
git add Assets/Scripts/ Assets/Scenes/ Assets/Prefabs/ ProjectSettings/

# Do NOT commit auto-generated files
# Exclude: .csproj files, Library/, Temp/, Logs/

git commit -m "feat: add champion ability system"
git push
```

**Important:** Never commit:
- `Assembly-CSharp.csproj` (regenerated per machine)
- `Library/` folder
- `Temp/`, `Logs/`, `UserSettings/`
- `.vscode/`, `obj/`, `bin/`

These are in `.gitignore` for a reason.

## Key Systems

### Champion System
Located in `Assets/Scripts/Champions/`:
- `Champion.cs` — Core unit behavior and stats
- `ChampionSpawner.cs` — Instantiation and pooling
- `ChampionDragHandler.cs` — Drag-and-drop logic

### Shop System
Located in `Assets/Scripts/Shop/`:
- `ShopManager.cs` — Controls shop state and refresh
- `ShopOdds.cs` — Drop rate calculations by level
- `UnitPool.cs` — Available units in shop

### Economy System
Located in `Assets/Scripts/Economy/`:
- `PlayerEconomy.cs` — Gold, exp, level management

### Board Management
Located in `Assets/Scripts/BoardManager/`:
- `GridManager.cs` — 8x8 board grid
- `BoardTile.cs` — Individual tile logic
- `BenchSlot.cs` — Bench/reserve positioning

## Debugging

### Console Debugging
- Open `Window → General → Console` in Unity
- Look for debug logs with prefixes:
  - `[SHOP]` — Shop events
  - `[ECONOMY]` — Gold/level changes
  - `[BOARD]` — Placement and tile events

### Profiler
Profile performance with `Window → Analysis → Profiler`:
- Monitor CPU, memory, and rendering
- Check for garbage collection spikes
- Profile in Play mode for accurate results

### Common Issues

**Project won't open:**
- Delete `Library/` folder and reimport
- Ensure Unity version matches `ProjectSettings/ProjectVersion.txt`

**Scripts don't compile:**
- Format with `csharpier`
- Check `Assets/` folder isn't nested in another project

**Builds fail:**
- Clear `Temp/` and `Library/` folders
- Verify all scenes are in Build Settings (`File → Build Settings`)

## Package Dependencies

Key packages and their versions:
- `Unity.2D.Animation` — 13.0.4
- `Unity.InputSystem` — 1.19.0
- `Unity.RenderPipelines.Universal` — 17.3.0
- `Unity.Timeline` — 1.8.11
- `Unity.VisualScripting` — 1.9.10

See `Packages/manifest.json` for the complete list.

## Performance Targets

Target performance for releases:
- **60 FPS** on mid-range PC/Mac (2020+ hardware)
- **< 50MB** build size
- **< 100MB** RAM at runtime
- **Instant** board interactions (< 16ms frame time)

Use the Profiler to verify before shipping.

## Contributing

When contributing:
1. Create a feature branch: `git checkout -b feature/your-feature`
2. Code following standards in CLAUDE.md
3. Format with `csharpier` before committing
4. Test thoroughly in Play mode
5. Push and create a pull request

## License

This project is licensed under the [GPL-3.0 License](https://choosealicense.com/licenses/gpl-3.0/).

## Authors

- [@antoinebnm](https://github.com/antoinebnm)

## Support & Resources

- [Unity 6 Documentation](https://docs.unity3d.com/6000.3/Documentation/)
- [C# Scripting Guide](https://docs.unity3d.com/Manual/ScriptingSection.html)
- [Entity Component System](https://docs.unity3d.com/Packages/com.unity.entities/latest)
- Project-specific docs in `CLAUDE.md`
