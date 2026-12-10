# Conditions

Modular conditions configurable from the inspector. Depends on `com.harryb97.tools.serializereferences` and `com.harryb97.tools.scenerefs`.

## Installation

Besides this package, the project manifest must include `com.harryb97.tools.scenerefs` and its dependencies `com.harryb97.tools.logger` and `com.harryb97.tools.domainreload` (git/file packages do not resolve dependencies between each other).

## Usage

```csharp
using HarryTools.Conditions;

[SerializeField] private ConditionList conditions;   // All (AND) / Any (OR) mode

if (conditions.Check(LogicContext.From(this))) { ... }
```

## Creating a condition

```csharp
[Serializable, TypeMenu("Puzzles/Is Solved")]
public class PuzzleIsSolved : Condition {          // 'Condition' adds the "Invert" option
    [SerializeField] private Puzzle puzzle;

    protected override bool Evaluate(LogicContext _context) => puzzle != null && puzzle.IsSolved;
}
```

You can also implement `ICondition` directly if you do not want the invert option.

## Concepts

- **Synchronous**: a condition only checks, it never waits. To wait for something to happen, use the `Wait Until` action from the *Actions* package.
- **`LogicContext`**: `Self` (who runs it) and `Target` (optional secondary object). Allows reusable conditions without dragging references around.
- **`TargetGameObject` / `TargetComponent<T>`**: fields resolved from `Self`, `Target` or an object assigned in the inspector.
- **ID references**: the `Custom` source is a `SceneRef<T>`. It accepts objects from the same scene, from another scene or from an asset, and retrieves them by the object's ID (shown in its GameObject header). When upgrading to 2.0.0, `Custom` and `Behaviour Is Enabled` references have to be reassigned.
- **Combinations**: `All (AND)`, `Any (OR)` and `Not` are just more conditions and can be nested.

## Included

Logic (Constant, All, Any, Not) · Random (Chance) · GameObject (Is Active, Compare Tag, Object Is Assigned) · Components (Behaviour Is Enabled, Animator Is In State, Audio Source Is Playing) · Transform (Distance) · Application (Is Platform, Is Debug Build)
