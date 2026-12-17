# HarryTools Serialize References

Shows a list in the inspector to choose which class goes in a variable.

You have a weapon that can shoot, freeze or explode. You write one class for each effect, and in the inspector you pick the one you want from a list. Each one shows its own settings below.

## When is it useful?

When something can be done in several ways and you want to choose without touching code: effects, rewards, behaviors of an enemy, steps of a tutorial...

With an `enum` you would have all the settings of all the options mixed in the inspector. Here you only see those of the one you have chosen.

**What the package does not include:** the classes are yours. If you want ready-made actions (wait, activate an object, play a sound...), use [HarryTools Actions](https://github.com/HarryB977/HarryTools/tree/main/Packages/com.harryb97.tools.actions), which is built with this package.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.serializereferences
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.SerializeReferences` to its references.

## Getting started

### 1. Write what all the options have in common

It is an interface, with the method that they will all have:

```csharp
// IReward.cs
public interface IReward {
    void Give();
}
```

### 2. Write one class for each option

```csharp
// CoinsReward.cs
using System;
using UnityEngine;

[Serializable]   // without this line it does not appear in the list
public class CoinsReward : IReward {
    [SerializeField] private int m_amount = 10;

    public void Give() {
        Debug.Log("Coins: " + m_amount);
    }
}
```

```csharp
// MessageReward.cs
using System;
using UnityEngine;

[Serializable]
public class MessageReward : IReward {
    [SerializeField] private string m_text = "Well done";

    public void Give() {
        Debug.Log(m_text);
    }
}
```

They are normal classes, not components. If they inherit from `MonoBehaviour`, they do not appear in the list.

### 3. Write the component that uses them

```csharp
// Chest.cs
using HarryTools.SerializeReferences;
using UnityEngine;

public class Chest : MonoBehaviour {
    [SerializeReference, TypeSelector] private IReward m_reward;

    // Connect it to a button
    public void Open() {
        if (m_reward != null) m_reward.Give();   // it can be empty
    }
}
```

The two attributes always go together: `[SerializeReference]` is Unity's and lets the variable keep any of the classes. `[TypeSelector]` is the one that draws the list. Do not add `[SerializeField]`.

### 4. Choose in the inspector

Add `Chest` to an object. In **Reward**, open the list and choose **Coins Reward**: its **Amount** appears below.

When you write a new class with `IReward`, it appears in the list on its own.

## Have several

With an array or a list, each element has its own class:

```csharp
// BigChest.cs
using HarryTools.SerializeReferences;
using UnityEngine;

public class BigChest : MonoBehaviour {
    [SerializeReference, TypeSelector] private IReward[] m_rewards;

    // Connect it to a button
    public void Open() {
        foreach (IReward _reward in m_rewards) {
            if (_reward != null) _reward.Give();
        }
    }
}
```

## Organize the list

These go above the class:

| Write this | What it does |
|---|---|
| `[TypeMenu("Player/Coins")]` | Shows it with the name `Coins`, inside a `Player` group |
| `[TypeMenu("Player/Coins", -10)]` | The same, and the number decides the position: the lowest go first |
| `[HideInTypeSelector]` | Does not show it |

For example: `[Serializable, TypeMenu("Player/Coins")]`.

And these go in the variable:

| Write this | What it does |
|---|---|
| `[TypeSelector(AllowNull = false)]` | The list does not have the option to leave it empty. It starts empty anyway until you choose |
| `[TypeSelector(UseToStringAsLabel = true)]` | The element shows the text of your `ToString()` method instead of its name. Useful in long lists |

## Rename a class without losing data

Unity saves the name of the class. If you rename it, the objects that used it lose it. To avoid this, write the old name above the class:

```csharp
// GoldReward.cs
using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

[Serializable, MovedFrom(false, sourceClassName: "CoinsReward")]   // before, it was called CoinsReward
public class GoldReward : IReward {
    [SerializeField] private int m_amount = 10;

    public void Give() {
        Debug.Log("Coins: " + m_amount);
    }
}
```

## Copy and paste

Right click on the variable and open **Type Selector**. The menu is in Spanish:

| Option | What it does |
|---|---|
| **Copiar** | Copies the class and its values |
| **Pegar** | Pastes both in another variable |
| **Pegar solo valores** | Pastes the values that have the same name, and keeps the class |
| **Hacer instancia independiente** | Separates it from another variable that shares the same object |
| **Resetear valores** | Goes back to the starting values |
| **Vaciar (null)** | Leaves it empty |

## See all of them in one window

**Tools > HarryTools > SerializeReference Explorer** shows all the components of the open scenes that use `[SerializeReference]`. If you are editing a prefab, it shows those of the prefab.

You can search, filter by class and edit the values there. The **Solo problemas** button shows only those that have something to fix.

## If something does not work

**My class is not in the list.** Check that it has `[Serializable]`, that it has the interface, and that it is not `abstract` or a `MonoBehaviour` or `ScriptableObject`.

**`El campo necesita el atributo [SerializeReference]` in the inspector.** You wrote `[SerializeField]` instead of `[SerializeReference]`.

**`NullReferenceException` when using the variable.** Nothing has been chosen in the inspector. Check `!= null` before using it.

**`Tipo perdido: ...` in red.** The class has been deleted or renamed. If you renamed it, add `MovedFrom`, as explained above, and the values come back. If you deleted it, press **Limpiar** to empty the variable.

**When I change one element of a list, another one changes too.** Both share the same object. Unity does this when it duplicates an element, and the package fixes it on its own when the variable has `[TypeSelector]`. If it was disabled, enable it in **Preferences > HarryTools > Serialize References**, or fix it with **Hacer instancia independiente**.
