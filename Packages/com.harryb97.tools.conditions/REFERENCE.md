# HarryTools Conditions: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [Condition lists](#condition-lists)
- [Conditions](#conditions)
- [LogicContext](#logiccontext)
- [Choosing objects](#choosing-objects)
- [Included conditions](#included-conditions)
- [Upgrading to 2.0.0](#upgrading-to-200)

The main types are in the `HarryTools.Conditions` namespace, and the included conditions in `HarryTools.Conditions.Variants`.

## Installing by git URL

Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too:

```json
"com.harryb97.tools.conditions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.conditions#conditions/2.0.0-beta.2",
"com.harryb97.tools.scenerefs": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.scenerefs#scenerefs/1.0.0-beta.1",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3"
```

Requires Unity 6000.0 or later.

## Condition lists

`ConditionList` is a serializable class, to be used as a field of any component or ScriptableObject.

| Member | Meaning |
|---|---|
| `Check(LogicContext)` | `true` if the list is met. |
| `Mode` | `All` or `Any`. |
| `Conditions` | The conditions. |
| `IsEmpty` | `true` if there are no conditions, or all the entries are empty. |

- An empty list is met in both modes.
- Empty entries are ignored.
- The conditions are checked in order, and it stops as soon as the result is known.

It can be created from code: `new ConditionList(ConditionList.EvaluationMode.Any, conditionA, conditionB)`.

Any list or array of `ICondition` has the same checks as extension methods, `CheckAll(context)` and `CheckAny(context, resultIfEmpty)`. `CheckAny` on an empty collection returns `false` unless told otherwise.

## Conditions

| Type | Use |
|---|---|
| `ICondition` | The interface: `bool Check(LogicContext)`. |
| `Condition` | Base class that adds the **Invert** option. The method to write is `Evaluate`. |

A condition is synchronous: it checks and returns, without waiting and without changing anything.

The classes have to be `[Serializable]`. `[TypeMenu("Group/Name")]` sets where they appear in the list; without it, they appear under their namespace.

## LogicContext

Says who runs the logic. It is a `readonly struct`.

| Member | Meaning |
|---|---|
| `Self` | The object that runs it. |
| `Target` | Optional second object. |
| `From(component, target)` | Creates it with the object of a component as `Self`. |
| `WithSelf(object)`, `WithTarget(object)` | A copy with one of the two changed. |
| `Empty` | A context without objects. |

## Choosing objects

`TargetGameObject` and `TargetComponent<T>` are serializable fields with three sources: `Self`, `Target` and `Custom`. `Resolve(context)` returns the object or component, or `null` if there is none.

- With `Self` and `Target`, `TargetComponent<T>` looks for the component with `GetComponent`, on the object itself.
- `Custom` is a `SceneRef<T>` of `scenerefs`. It accepts objects of the same scene, of another scene or from an asset, and finds them by the ID of the object, shown in the header of its inspector.

## Included conditions

| Condition | Fields | Has Invert |
|---|---|---|
| Logic > Constant | **Value** | No |
| Logic > All (AND) | **Conditions** | Yes |
| Logic > Any (OR) | **Conditions**. Without any, it is met. | Yes |
| Logic > Not | **Condition**. Without one, it is met. | No |
| GameObject > Is Active | **Target**; **In Hierarchy**: the parents also have to be active. | Yes |
| GameObject > Compare Tag | **Target**, **Tag** | Yes |
| GameObject > Object Is Assigned | **Value**: any object or asset. | Yes |
| Components > Behaviour Is Enabled | **Behaviour**; **Active And Enabled**: its object also has to be active. | Yes |
| Components > Animator Is In State | **Animator**, **State Name**, **Layer**. During a transition, the state is still the one it comes from. | Yes |
| Components > Audio Source Is Playing | **Audio Source** | Yes |
| Transform > Distance | **From**, **To**, **Comparison**, **Distance** | Yes |
| Random > Chance | **Probability**, from 0 to 1. It is drawn again in each check. | Yes |
| Application > Is Platform | **Platforms** | Yes |
| Application > Is Debug Build | | Yes |

When the object of a condition does not exist, the result is `false`, and `true` with **Invert**.

`Comparison` is the enum with `==`, `!=`, `>`, `>=`, `<` and `<=`. It can be used in other conditions: `comparison.Evaluate(a, b)`, with `int` or `float`.

## Upgrading to 2.0.0

The `Custom` references and the one of **Behaviour Is Enabled** were stored in a different way, so they have to be assigned again in the inspector.
