# Change Log:

## 2.1.1

    - README reescrito como guía para empezar, con código completo para copiar. El manual detallado pasa a `REFERENCE.md`

## 2.1.0

    - Nuevo sample **Interactions Sample**: el jugador detecta objetos con un raycast desde la cámara y los usa con clic izquierdo y derecho mediante `com.harryb97.tools.interactions`, con un texto en pantalla que muestra las interacciones disponibles. Solo compila si ese paquete está instalado

## 2.0.3

    - `displayName` de `FPS 3D Controller` a `HarryTools FPS 3D Controller`, para distinguirlo en la carpeta Packages y en el Package Manager. Los samples nuevos se importan en `Assets/Samples/HarryTools FPS 3D Controller/`

## 2.0.2

    - Añadido README con la instalación, el uso y la configuración

## 2.0.1

    - Publicado en OpenUPM: se instala con `openupm add com.harryb97.tools.fps3dcontroller` y el Package Manager avisa de las actualizaciones
    - `package.json`: añadido `repository` y el autor ya no incluye email
    - LICENSE: el titular pasa a ser HarryB97

## 2.0.0

### Cambios incompatibles

    - 'MovementController.Ticks' y 'CameraController.Ticks' reciben ahora el deltaTime. El movimiento debe llamarse desde 'FixedUpdate' con 'Time.fixedDeltaTime'
    - 'IMovementHandler': 'JumpInput', 'CrouchInput' y 'SprintInput' se sustituyen por 'JumpHeld', 'CrouchHeld', 'LastJumpPressTime', 'LastDashPressTime' y 'Orientation'
    - 'ICameraHandler': se eliminan 'Transform' y 'Rigidbody'. 'LookInput' es el delta del ratón en píxeles de ese frame
    - La sensibilidad del ratón ya no se escala por deltaTime (valor por defecto 0.1 en vez de 25). Se elimina 'snap'
    - La rotación horizontal se aplica a 'Head' en vez de al Transform del jugador
    - Se elimina el sprint ('canSprint', 'sprintSpeed', 'sprintFov', 'sprintBobMultiplier') y los flags 'canJump', 'canCrouch' y 'canSlide'
    - El ground check pasa de 'groundCheckRadius' y 'groundCheckOffset' a 'groundCheckDistance'

### Movimiento

    - Feat: Movimiento estilo Source (fricción, aceleración en suelo y en aire con air strafing) en la nueva clase estática 'SourceMovement'
    - Feat: Saltos en el aire ('airJumps'), buffer de salto ('jumpBufferTime'), bunnyhop automático opcional y salto por altura ('jumpHeight') en vez de fuerza
    - Feat: Dash con cargas ('dashes', 'dashSpeed')
    - Feat: Escalones ('stepHeight') y ángulo máximo de suelo ('maxGroundAngle')
    - Feat: El deslizamiento depende de la velocidad ('slideStartSpeed', 'slideFriction', 'slideStopSpeed') en vez de una duración fija
    - Feat: Agacharse en el aire recoge los pies en vez de bajar la cabeza
    - Fix: El ground check en bordes de plataformas ya no da falsos positivos ni negativos

### Cámara

    - Feat: El FOV aumenta con la velocidad por encima de la máxima ('maxSpeedFovBoost')
    - Feat: Inclinación lateral al moverse de lado ('strafeRollAngle', 'rollReturnSpeed')
    - Feat: El balanceo de cabeza sigue la velocidad y aparece y desaparece suavemente ('bobFadeSpeed')
    - Feat: Transición suave de altura al agacharse ('heightChangeSpeed')
    - Feat: Nuevo método 'AddLookOffset' para desplazar la vista, por ejemplo con el retroceso de un arma

### Otros

    - El Assembly Definition del Sample ahora referencia por GUID en vez de por nombre

## 1.0.0

    - Primera versión