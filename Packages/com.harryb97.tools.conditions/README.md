# HarryTools Conditions

Lets you build conditions in the inspector, like "the object has the tag `Player` and the lamp is on", and check them with one line of code.

Instead of writing a different `if` in each script, your component has a list. You add conditions to it and choose their values in the inspector, differently for each object.

> **Beta:** the API may still change before 1.0.0.

## How it works

A **condition** is a question whose answer is yes or no. You put them in a **condition list**, which has two modes:

| Mode | The list is met when |
|---|---|
| **All** | All the conditions are met |
| **Any** | At least one is met |

Your script asks the list, with `Check`, and decides what to do.

**What the package does not include:** a condition only looks, it does not do anything or wait for anything to happen. To do things from the inspector too, use [HarryTools Actions](https://github.com/HarryB977/HarryTools/tree/main/Packages/com.harryb97.tools.actions), which works with these same conditions.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.conditions@2.0.0-beta.2
```

This also installs the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.Conditions` and `HarryTools.SerializeReferences` to its references.

## Getting started

You will make a door that only opens when its conditions are met.

### 1. Put a list in your component

```csharp
// Door.cs
using HarryTools.Conditions;
using UnityEngine;

public class Door : MonoBehaviour {
    [SerializeField] private ConditionList m_conditions;

    // Connect it to a button
    public void TryOpen() {
        if (m_conditions.Check(LogicContext.From(this))) {
            Debug.Log("Open");
        } else {
            Debug.Log("Closed");
        }
    }
}
```

`LogicContext.From(this)` tells the conditions which object is asking. Write it as it is for now; it is explained below.

### 2. Choose the conditions in the inspector

1. Add `Door` to an object and create another object called `Lamp`.
2. In **Conditions**, press **+** and choose **GameObject > Is Active** from the list.
3. In **Target**, drag `Lamp`.

### 3. Try it

Press Play and the button: the console shows `Open`. Turn off the `Lamp` object and press it again: `Closed`.

With an empty list, the door always opens.

## Ask about the object that enters

In a trigger there are two objects: the one with the script, and the one that enters. Give both to the list:

```csharp
// TriggerZone.cs
using HarryTools.Conditions;
using UnityEngine;

public class TriggerZone : MonoBehaviour {
    [SerializeField] private ConditionList m_conditions;

    private void OnTriggerEnter(Collider _other) {
        if (m_conditions.Check(LogicContext.From(this, _other.gameObject))) {
            Debug.Log("It can enter");
        }
    }
}
```

In the inspector, the conditions that need an object let you choose where it comes from:

| Option | Which object it is |
|---|---|
| **Self** | The one with your script: the first value of `From` |
| **Target** | The other one: the second value of `From` |
| **Custom** | The one you drag in the inspector |

For example, with **GameObject > Compare Tag**, **Target** and the tag `Player`, only the player can enter.

## Conditions that come with the package

| In the list | It is met when |
|---|---|
| **GameObject > Is Active** | The object is active |
| **GameObject > Compare Tag** | The object has that tag. The text is one of the tags of Unity |
| **GameObject > Object Is Assigned** | The object exists and has not been destroyed |
| **Components > Behaviour Is Enabled** | The component is enabled |
| **Components > Animator Is In State** | The animator is in that state. The text is the name of the state in the Animator window |
| **Components > Audio Source Is Playing** | The sound is playing |
| **Transform > Distance** | The distance between two objects is less, greater or equal to a value |
| **Random > Chance** | By luck, with the probability you choose |
| **Application > Is Platform** | The game is running on one of those platforms |
| **Application > Is Debug Build** | You are in the Editor or in a development build |
| **Logic > All / Any** | A group of conditions inside another one |
| **Logic > Not** | The condition inside is not met |
| **Logic > Constant** | Always or never. Useful for testing |

Almost all of them have an **Invert** box, which changes yes for no: **Is Active** with **Invert** means "is not active".

To mix modes, use groups. For example, "has the key, and it is the player or a friend": a list in **All** mode, with one condition and a **Logic > Any** that contains the other two.

## Write your own condition

Most of the questions of your game are about your own scripts. Write a class, and it appears in the list with the rest:

```csharp
// Lamp.cs
using UnityEngine;

public class Lamp : MonoBehaviour {
    [SerializeField] private bool m_isOn;

    public bool IsOn => m_isOn;
}
```

```csharp
// LampIsOn.cs
using System;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;
using UnityEngine;

[Serializable, TypeMenu("Lamp/Is On")]   // where it appears in the list
public class LampIsOn : Condition {
    [SerializeField] private Lamp m_lamp;

    protected override bool Evaluate(LogicContext _context) {
        return m_lamp != null && m_lamp.IsOn;
    }
}
```

It is a normal class, not a component. It inherits from `Condition`, which adds the **Invert** box.

### With Self, Target and Custom

To let the inspector choose between the three options, use `TargetComponent` instead of the component:

```csharp
// AnyLampIsOn.cs
using System;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;
using UnityEngine;

[Serializable, TypeMenu("Lamp/Any Is On")]
public class AnyLampIsOn : Condition {
    [SerializeField] private TargetComponent<Lamp> m_lamp = new();

    protected override bool Evaluate(LogicContext _context) {
        Lamp _lamp = m_lamp.Resolve(_context);   // the one of Self, Target or Custom
        return _lamp != null && _lamp.IsOn;
    }
}
```

For a whole object instead of a component, use `TargetGameObject`.

## If something does not work

**The list is always met.** It is empty. An empty list is met in both modes.

**My condition is not in the list.** It needs `[Serializable]`, it has to inherit from `Condition` and it cannot be `abstract`.

**A condition with Target is never met.** Your script only gives one object: `LogicContext.From(this)`. Pass the second one, as in `TriggerZone`.

**A condition does not find its object.** If the object is in another scene, that scene has to be loaded.

**`Tag: ... is not defined` in the console.** The tag does not exist. Create it in **Project Settings > Tags and Layers**.

## More

The [reference](REFERENCE.md) has the fields of each condition, the exact rules of the lists and how to use conditions without an inspector.
