# Change Log:

## 1.0.4

    - Añadido el assembly definition que faltaba (`HarryTools.StateMachine`): sin él, Unity no compilaba el código del paquete al instalarlo. Si tus scripts están en un assembly definition, añádelo a sus referencias
    - Las transiciones se comprueban en el orden en que se añaden; antes el orden no estaba garantizado
    - README reescrito como guía para empezar, con código completo para copiar

## 1.0.3

    - `displayName` de `State Machine` a `HarryTools State Machine`, para distinguirlo en la carpeta Packages y en el Package Manager. Los samples nuevos se importan en `Assets/Samples/HarryTools State Machine/`

## 1.0.2

    - Añadido README con la instalación, el uso y la configuración

## 1.0.1

    - Publicado en OpenUPM: se instala con `openupm add com.harryb97.tools.statemachine` y el Package Manager avisa de las actualizaciones
    - `package.json`: añadido `repository` y el autor ya no incluye email
    - LICENSE: el titular pasa a ser HarryB97

## 1.0.0

    - Primera versión