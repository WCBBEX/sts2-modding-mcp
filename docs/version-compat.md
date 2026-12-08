# Game Version Compatibility

This fork tracks **Slay the Spire 2 v0.111.0** (game build `41cef1ea`, released 2026-08-13).

Upstream's last commit is `ed38d78` (2026-03-31), which predates the 0.111.0 build by more
than four months. The game API drifted in that window, so parts of upstream no longer
compile or load against 0.111.0. This document records every difference we have found,
how it was fixed, and how to redo the work when the game updates again.

## Summary of differences

| Area | Upstream expects | 0.111.0 reality |
| --- | --- | --- |
| `CombatManager` | `IsPlayPhase` property | Removed — phase lives on `PlayerCombatState.Phase` |
| `MerchantRoom` | `Inventory` property | Renamed — use `GetLocalInventory()` |
| `PowerCmd.Apply<T>` | `(target, amount, applier, cardSource)` | Needs a leading `PlayerChoiceContext` |
| `Hook` | `BeforePlayPhaseStart`, `BeforeTurnEnd`, `AfterTurnEnd` | Renamed to the `*SideTurn*` family |
| `CardModel.OnUpgrade()` | `public virtual` | `protected virtual` |
| `PotionModel.OnUse(...)` | `public virtual` | `protected virtual` |
| `DynamicVar` | `Upgrade(amount)` | `UpgradeValueBy(amount)` |
| `AttackCommand.FromCard` | `FromCard(card)` | `FromCard(card, cardPlay)` |
| `Pool` attribute | `MegaCrit.Sts2.Core.Models.PoolAttribute` | Does not exist in the game — it is `BaseLib.Utils.PoolAttribute` |
| `RelicRarity` | `...Models.Relics` | `...Entities.Relics` |
| `PotionRarity` / `TargetType` / `PowerType` | `...Models.*` | `...Entities.*` |

## Bridge mod (`test_mod/`)

### `Code/Compat/GameCompat.cs` (new)

Single place for game API differences:

- `IsPlayPhase(this CombatManager)` — replaces the removed `CombatManager.IsPlayPhase`.
  In 0.111.0 the player may act while `CombatState.CurrentSide == CombatSide.Player`
  **and** the player's `PlayerCombatState.Phase == PlayerTurnPhase.Play`.
- `HookAliases` — maps upstream hook names to their 0.111.0 equivalents:

  | Upstream hook | 0.111.0 hook |
  | --- | --- |
  | `BeforePlayPhaseStart` | `AfterPlayerTurnStart` |
  | `BeforeTurnEnd` | `BeforeSideTurnEnd` |
  | `AfterTurnEnd` | `AfterSideTurnEnd` |

### `Code/Compat/ResilientPatcher.cs` (new)

Upstream calls `_harmony.PatchAll()` in one shot. A single missing hook made Harmony throw
`ArgumentException`, which aborted `ModEntry.Init()` — the bridge never opened port 21337 and
the whole mod was dead.

`ResilientPatcher.ApplyAll` now registers each patch on its own:

1. resolve the target method, falling back to `GameCompat.HookAliases`;
2. skip and log patches whose target does not exist in the running game;
3. catch per-patch registration errors so one bad patch cannot kill the bridge.

On 0.111.0 this registers 21 patches and skips 0.

## Code generation (`sts2mcp/mod_gen.py`, `sts2mcp/templates/`)

Generated card / relic / potion / power code now compiles against 0.111.0 + BaseLib 3.4.7.

- `using BaseLib.Utils;` added to the BaseLib templates — `PoolAttribute` lives there.
- `RelicRarity` / `TargetType` / `PowerType` now resolve from `MegaCrit.Sts2.Core.Entities.*`.
- `OnUpgrade` / `OnUse` overrides are `protected`.
- `DynamicVars.X.Upgrade(n)` → `DynamicVars.X.UpgradeValueBy(n)`.
- `DamageCmd.Attack(...).FromCard(this)` → `.FromCard(this, cardPlay)`.
- `PowerCmd.Apply<T>(...)` calls take a `PlayerChoiceContext` first.
- The plain (non-BaseLib) templates no longer emit `[Pool(...)]`: the 0.111.0 game has no
  such attribute. They document the `ModHelper.AddModelToPool(...)` call instead.

## Python / toolchain

- `requires-python = ">=3.12"` — the code uses f-strings with backslashes (PEP 701), which
  only 3.12+ accepts, even though the old metadata claimed 3.11.
- `mcp[cli]>=1.0.0,<2.0.0` — the 2.x API dropped `Server.list_tools()` and friends.
- `sts2mcp/setup.py` decodes `dotnet` output as UTF-8 (`encoding="utf-8", errors="replace"`)
  so build errors survive a non-UTF-8 system locale (e.g. Chinese Windows).
- `tools/roslyn_analyzer/RoslynAnalyzer.csproj` sets `RollForward=LatestMajor`, so the
  net9.0 analyzer also runs on a machine that only has a newer .NET runtime.

## Adapting to a new game version

1. Update the game, then run `python -m sts2mcp.setup -y` to refresh `decompiled/` and the
   Roslyn index.
2. Build the bridge: `cd test_mod && dotnet build MCPTest.csproj -c Debug`. Each compile
   error is a game API difference; map it in `GameCompat` or fix it in place.
3. Start the game and read `%APPDATA%\MCPTest\mcptest.log`. The patcher logs every skipped
   patch, which is the quickest way to spot renamed hooks.
4. Regenerate one card / relic / potion / power with the MCP tools and compile them against
   the new `sts2.dll` to catch template drift.
5. Update the tables in this document.

`ResilientPatcher` means a renamed hook now degrades to "that one hook is unavailable"
instead of "the bridge does not load".
