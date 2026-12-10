# Serialize References

Type selector for `[SerializeReference]` fields in the inspector, plus an explorer window for the references in the open scenes.

## Usage

```csharp
using HarryTools.SerializeReferences;

[SerializeReference, TypeSelector] private IMyInterface value;
[SerializeReference, TypeSelector] private IMyInterface[] values;
[SerializeReference, TypeSelector(AllowNull = false, UseToStringAsLabel = true)] private IMyInterface other;

[Serializable, TypeMenu("Category/My Type")] public class MyType : IMyInterface { }
[Serializable, HideInTypeSelector] public class HiddenType : IMyInterface { }
```

## Features

- **Duplicate references**: when an element is added to an array (or an element of a struct that contains references), Unity copies the previous element's *reference*, and both share the same instance. This is detected and turned into an independent copy automatically, including nested references. It only acts on fields with `[TypeSelector]`. It can be turned off in *Preferences > HarryTools > Serialize References*.
- **Copies with `EditorJsonUtility`**: changing the type, copy/paste and cloning keep references to Unity objects, including assets and scene objects.
- **Missing types**: if a class is renamed or deleted, the field shows it in red with a *Limpiar* button to clear it. To rename without losing data, use `[UnityEngine.Scripting.APIUpdating.MovedFrom]`.
- **Context menu** (right click > *Type Selector*): *Copiar* (copy), *Pegar* (paste, creates a new instance), *Pegar solo valores* (paste values only), *Hacer instancia independiente* (make an independent instance), *Resetear valores* (reset values) and *Vaciar (null)* (clear).
- Nested classes, non-public types and `[HideInInspector]` on child fields work correctly.

## SerializeReference Explorer

*Tools > HarryTools > SerializeReference Explorer*

Collects every component in the open scenes (or in the prefab being edited) that contains `[SerializeReference]`, regardless of the drawer it uses, and lets you:

- Edit them from a single place (with Undo).
- Filter by reference type, and search by object, component or type name.
- See and fix duplicate references (*Duplicados* button) and clear missing types.
- Select the object in the hierarchy.
