# SpaceShooter_New: Project Progress, Key Decisions & Architectural Plan

**Project Path:** `I:\Education\Works\Unity\SpaceShooter_New\`  
**Engine Version:** Unity 2022.3.12f1  
**Last Updated:** November 2026  

---

## 1. Executive Summary

The **SpaceShooter_New** project is a modular 2D space shooter prototype developed in Unity. The codebase has been organized with Assembly Definitions (`.asmdef`), custom event systems, and modular domain namespaces (`Nithin.Core`, `Nithin.Enemy`, `Nithin.Player`, `Nithin.Interfaces`, `Nithin.UI`). 

This document summarizes the technical progress completed across recent milestones, documents key architectural decisions, and outlines a concrete refactoring roadmap to transform the project's game-specific implementations into reusable, decoupled engine frameworks.

---

## 2. Progress & Milestones to Date

### 2.1 Project Setup & Environment Launch
* **Unity Version Verification:** Verified targeted Unity version `2022.3.12f1` from `ProjectVersion.txt`.
* **Automated Launch:** Configured and launched the Unity Editor binary targeting the project workspace.
* **Profiling Protocol:** Outlined play-mode performance profiling best practices using Unity's built-in Profiler (`Ctrl + 7`), covering CPU/GPU allocations and Deep Profile trade-offs.

### 2.2 Input & Player Controls Analysis
* **Script Review (`JoystickHandler.cs`):** Audited the newly added touch/mouse control script.
* **Identified Issues & Fixes:**
  * **Bound Clamping:** Replaced hardcoded bounds (`-2f, 2f`) with configurable fields (`boundX`, `boundY`).
  * **Physics vs. Transform Mutation:** Identified direct `transform.position` updates bypassing `Rigidbody2D`, recommending `MovePosition` during physics frames to avoid collision glitches.
  * **Namespace Hygiene:** Aligned class declarations with `namespace Nithin.Player` and cleaned up empty lifecycle methods.

### 2.3 Interface & System Design Critique (`IScoreProvider`)
* **Codebase Audit:** Evaluated whether `IScoreProvider` provided tangible architectural value or introduced premature abstraction.
* **Finding:** Because `EnemyManager` directly passed concrete `EnemyMovement` instances rather than querying `IScoreProvider`, the interface was redundant in its current state.
* **Recommendation:** Provided a clear criteria matrix for when to use an abstract base class (`EnemyBase`) versus when an interface pattern with `TryGetComponent<IScoreProvider>()` is justified (heterogeneous score sources).

### 2.4 Framework Reusability Evaluation
* **Audit of `.asmdef` structure:** Confirmed good compilation boundary separation (`Core`, `Interfaces`, `Enemy`, `Player`, `UI`).
* **Framework Feasibility Check:** Identified blockers preventing the code from functioning as a drop-in framework for other projects (concrete dependencies in `Core`, hardcoded save paths, and duplicate pooling).

---

## 3. Key Technical Decisions Log

| Decision ID | Area | Context / Problem | Decision Made | Rationale |
| :--- | :--- | :--- | :--- | :--- |
| **DEC-001** | **Compilation** | Monolithic vs. modular compilation times. | Maintained separate `.asmdef` files for Core, Interfaces, Player, Enemy, and UI. | Enforces strict dependency boundaries and dramatically reduces script recompile times in Unity. |
| **DEC-002** | **Scoring Architecture** | `IScoreProvider` vs. Direct Component / Base Class. | Retain interface only if scoring expands to non-enemy entities (coins, obstacles); otherwise simplify to an `EnemyBase` property. | Avoids interface bloat when only one concrete class implements it and callers still reference the concrete type. |
| **DEC-003** | **Movement & Physics** | `Transform.position` vs. `Rigidbody2D.MovePosition`. | Adopt `Rigidbody2D.MovePosition` inside `FixedUpdate()` for player and enemy translation. | Ensures Unity's 2D physics engine properly computes collisions and prevents tunneling through boundary colliders. |
| **DEC-004** | **Event Handling** | Static event hub (`GameEvents`) vs. Object references. | Maintain decoupled event broadcasting, but schedule transition toward a type-safe generic Event Bus. | Decouples UI (`PlayerUI`, `ShopUI`) from concrete gameplay loops, preventing direct cross-assembly references. |
| **DEC-005** | **Save System** | `SaveManager` hardcoded to `PlayerSaveData`. | Refactor to generic serializer `ISaveService<T>`. | Allows saving multiple distinct data models (settings, inventory, progress) without altering core file IO logic. |

---

## 4. Current Architecture vs. Target Framework

### Current State
```mermaid
graph TD
    subgraph Current Architecture
        A["Nithin.Core (Contains PlayerSaveData, DeathReason, ShopItem)"] --> B["Nithin.Interfaces (IScoreReceiver, IScoreProvider, IEnemy)"]
        C["Nithin.Player (PlayerManager: Input + Physics + Shooting + Local Queue Pool)"] --> A
        D["Nithin.Enemy (EnemyManager: Local Queue Pool + Concrete EnemyMovement)"] --> A
        D --> B
        E["Nithin.UI (PlayerUI, ShopUI)"] --> A
    end
```

* **Limitations:** `Nithin.Core` contains gameplay-specific models (`PlayerSaveData`, `ShopItem`, `DeathReason`), meaning another game importing `Nithin.Core` inherits space shooter assets and types.

---

### Target Architecture (Reusable Framework)

```mermaid
graph TD
    subgraph Reusable Engine Packages (Agnostic)
        F["Framework.Core: Generic Event Bus, Serialization Service (ISaveService)"]
        G["Framework.Pooling: Generic ObjectPool<T>, PoolManager"]
        H["Framework.Combat: IDamageable, IHealth, DamageData, HealthComponent"]
    end

    subgraph SpaceShooter Implementation (Game-Specific)
        I["SpaceShooter.Core: GameEvents, ShooterSaveData, ShopModels"]
        J["SpaceShooter.Player: SpaceshipController, ShooterWeapons"]
        K["SpaceShooter.Enemy: WaveSpawner, EnemyAI"]
        L["SpaceShooter.UI: HUD, ShopScreens"]
    end

    I --> F
    J --> F
    J --> G
    J --> H
    K --> G
    K --> H
    L --> F
```

---

## 5. Architectural Blueprint for Framework Extraction

To transform the existing prototype into a clean framework suitable for multiple game genres, the following 4 modules will be decoupled:

### Module 1: Generic Save System (`Framework.Core.Storage`)
* **Objective:** Move beyond the fixed `playerData` file and support arbitrary data contracts.
* **Proposed Interface:**
  ```csharp
  public interface ISaveService
  {
      void Save<T>(string key, T data);
      T Load<T>(string key, T defaultValue = default);
      bool Exists(string key);
      void Delete(string key);
  }
  ```
* **Implementations:** `JsonFileSaveService` (using `JsonUtility` or `Newtonsoft.Json`), `BinarySaveService`, or `PlayerPrefsSaveService`.

### Module 2: Generic Object Pool (`Framework.Core.Pooling`)
* **Objective:** Eliminate redundant `Queue<GameObject>` logic across `PlayerManager` and `EnemyManager`.
* **Proposed Design:**
  * Utilize Unity's `UnityEngine.Pool.IObjectPool<T>` or a lightweight generic `Pool<T>`.
  * Support auto-instantiation, spawn-on-demand, and auto-return timeouts.

### Module 3: Type-Safe Event Bus (`Framework.Core.Events`)
* **Objective:** Replace static, hardcoded callbacks in `GameEvents.cs` with an open publish/subscribe event bus.
* **Proposed Pattern:**
  ```csharp
  public static class EventBus
  {
      public static void Subscribe<T>(Action<T> handler) { ... }
      public static void Unsubscribe<T>(Action<T> handler) { ... }
      public static void Publish<T>(T eventArgs) { ... }
  }
  ```
* **Benefit:** Any game can define custom structs (`struct ScoreChangedEvent { public int NewScore; }`) without modifying the engine event dispatcher.

### Module 4: Generic Damage & Health (`Framework.Gameplay.Combat`)
* **Objective:** Unify player and enemy health, collision responses, and damage attribution.
* **Components:**
  * `IDamageable`: Accepts `TakeDamage(DamageInfo info)`.
  * `HealthComponent`: Manages current/max HP, invulnerability frames, and fires `OnDeath` / `OnHealthChanged`.

---

## 6. Implementation Roadmap

```
Phase 1: Code Cleanup & Stabilization (Immediate)
├── Unify JoystickHandler into Nithin.Player namespace
├── Synchronize Rigidbody2D movement for all player control modes
└── Clean unused / commented code across Player & Enemy modules

Phase 2: Core Refactoring (Short-Term)
├── Extract generic JsonSaveService from SaveManager
├── Implement reusable ObjectPool to replace manual Queues in PlayerManager & EnemyManager
└── Remove game-specific enums (DeathReason, PlayerState) from pure Core

Phase 3: Package Modularization (Long-Term)
├── Isolate generic components into UPM-compliant local packages
└── Re-implement SpaceShooter gameplay on top of the generic framework
```
