# HarryTools Audio

Plays the sounds, the music and the voices of your game without placing an `AudioSource` on every object.

- One line to play a sound: `Audio.Play(sound)`.
- Random variations, so a repeated sound is not always the same.
- Music that changes smoothly from one track to another.
- Characters that speak, conversations, and effects like a phone call.
- Volume of the music, the effects and the voices for your options menu, saved automatically.

> **Beta:** the API may still change before 1.0.0.

## How it works

You do not play an `AudioClip` directly. For each sound you create a **Sound**, a file in your project that keeps the clips and how they have to be played: volume, pitch, whether it is 3D, how many can play at the same time...

Then a script plays that file. If you want to change how it sounds later, you change the file and not the code.

There is a kind of file for each thing:

| File | What it is for | How it is played |
|---|---|---|
| **Sound** | Effects: a jump, a door, a button. | `Audio.Play(sound)` |
| **Music** | Music tracks. | `Audio.Music.Play(music)` |
| **Voice** | One line said by a character. | `emitter.Say(voice)` |
| **Conversation** | Several voices, one after another. | `Audio.Voices.Play(conversation)` |

`Audio` starts on its own with the game. You do not have to add anything to the scene.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). This package is not in OpenUPM yet, so there are two steps, in this order:

1. Install the packages it depends on. From your project folder:

   ```sh
   openupm add com.cysharp.unitask@2.5.10 com.harryb97.harryutils@2.1.0 com.harryb97.tools.gameloop@1.1.0 com.harryb97.tools.logger@1.0.3 com.harryb97.tools.domainreload@1.0.3 com.harryb97.tools.serializereferences@1.0.3
   ```

2. In Unity, open **Window > Package Manager**, press **+ > Install package from git URL** and paste this:

   ```text
   https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.audio#audio/1.0.0-beta.7
   ```

If your scripts are inside an assembly definition, add `HarryTools.Audio` to its references.

## Getting started

At the end of these steps you will have a sound that plays when you press a key.

### 1. Create the settings

Open **Project Settings > HarryTools > Audio** once. Opening the page creates the settings, with an audio mixer already prepared. You do not have to change anything.

### 2. Create a sound

1. Create a folder called `Audio` inside `Assets`, and in it another one called `Player`.
2. In that folder, use **Create > HarryTools > Audio > Sound** and call it `Jump`.
3. Add one or more clips to **Clips**. With several, a different one plays each time.

The ▶ button of the inspector plays it without starting the game.

### 3. Play it

```csharp
// PlayerJump.cs
using HarryTools.Audio;
using UnityEngine;

public class PlayerJump : MonoBehaviour {
    [SerializeField] private SoundAsset m_jumpSound;

    // Call it when the player jumps
    public void Jump() {
        Audio.Play(m_jumpSound);
    }
}
```

Add it to an object and drag the `Jump` sound to the field.

### 4. Try it

Call `Jump()` from the script that moves your player, or from the **On Click** of a UI button, and press Play. The scene needs an Audio Listener; the camera that Unity creates already has one.

## Sounds that come from a place

By default a sound is 2D: it is heard the same from everywhere. To make it 3D, set **Spatial > Spatial Blend** to 1 in the Sound. Then say where it plays:

| Call | Where it is heard |
|---|---|
| `Audio.Play(sound)` | No place. For the interface, or for what the player does. |
| `Audio.Play(sound, transform.position)` | At a point. For something that stays there: an explosion, a hit. |
| `Audio.Play(sound, transform)` | It follows an object. For something that moves: a car, an enemy. |

```csharp
// Bomb.cs
using HarryTools.Audio;
using UnityEngine;

public class Bomb : MonoBehaviour {
    [SerializeField] private SoundAsset m_explosionSound;

    public void Explode() {
        Audio.Play(m_explosionSound, transform.position);
        Destroy(gameObject);   // the sound keeps playing
    }
}
```

**Min Distance** and **Max Distance** say how far it is heard. If you use the same values in many sounds, create a **Spatial Profile** (Create > HarryTools > Audio) and assign it to all of them.

## Make a repeated sound less boring

All of this is in the Sound, without code:

| Field | What it does |
|---|---|
| **Clips** and **Selection** | Choose a different clip each time. |
| **Volume Range**, **Pitch Range** | A random value between the two on each play. For footsteps, a pitch from 0.95 to 1.05 is enough. |
| **Cooldown** | Seconds that have to pass before it can play again. |
| **Max Instances** | How many can play at once. 0 is no limit. |
| **Loop** | Repeats until you stop it. |
| **Fade In**, **Fade Out** | Seconds to appear and disappear. |
| **Bus** | The group whose volume it uses: effects, ambience, interface... |

## Stop or change a sound that is playing

`Audio.Play` returns an `AudioHandle`: it represents that sound while it plays. Save it if you have to do something with it later, for example with a sound that loops:

```csharp
// Engine.cs
using HarryTools.Audio;
using UnityEngine;

public class Engine : MonoBehaviour {
    [SerializeField] private SoundAsset m_engineSound;   // with Loop active

    private AudioHandle m_engine;

    private void OnEnable() {
        m_engine = Audio.Play(m_engineSound, transform);
    }

    private void OnDisable() {
        m_engine.Stop();   // uses the Fade Out of the sound
    }

    // Call it when the car enters a tunnel, for example
    public void Muffle() {
        m_engine.SetVolume(0.3f, 1f);   // volume, seconds to get there
    }
}
```

If the sound already ended, using its handle does nothing. You do not have to check it.

To know when a sound ends:

```csharp
// Alarm.cs
using HarryTools.Audio;
using UnityEngine;

public class Alarm : MonoBehaviour {
    [SerializeField] private SoundAsset m_alarmSound;

    public void Ring() {
        Audio.Play(m_alarmSound).OnEnded(Finish);
    }

    private void Finish(AudioHandle _handle) {
        Debug.Log("The alarm has ended");
    }
}
```

## Play a sound without code

Add a **Sound Player** component to an object and choose the sound. **Play On** says when it plays:

| Play On | Use it for |
|---|---|
| `OnEnable`, `OnStart` | Sounds that are there when the scene starts: a fountain, the wind. |
| `Manual` | Sounds that something else starts. For a UI button, drag the component to its **On Click** and choose `SoundPlayer.Play`. |

## Music

Create a track with **Create > HarryTools > Audio > Music** and put the clip in **Clips**. It loops by default.

Put this in each scene, with its music:

```csharp
// SceneMusic.cs
using HarryTools.Audio;
using UnityEngine;

public class SceneMusic : MonoBehaviour {
    [SerializeField] private MusicAsset m_music;

    private void Start() {
        Audio.Music.Play(m_music);
    }
}
```

Only one track plays at a time. If another one was playing, it fades out while the new one fades in. If the same one was playing, it continues without a cut, so two scenes can share their music.

`Audio.Music.Stop()` stops it.

If the track has a beginning that must not repeat, put that part in **Intro** and the part that repeats in **Clips**.

### Music that depends on where the player is

Add a collider and a **Music Zone** component to an object, and choose the music. It plays while the Audio Listener is inside, and the previous music comes back when it leaves. Activate **Is Trigger** in the collider so the player does not bump into it.

## Volume for the options menu

Each sound belongs to a **bus**, a group with its own volume: `Music`, `SFX`, `Ambience`, `Voice` and `UI`. `Master` changes all of them.

```csharp
// VolumeSlider.cs
using HarryTools.Audio;
using UnityEngine;
using UnityEngine.UI;

public class VolumeSlider : MonoBehaviour {
    [SerializeField] private AudioBus m_bus;     // one slider for each bus
    [SerializeField] private Slider m_slider;    // from 0 to 1

    private void OnEnable() {
        m_slider.value = Audio.GetVolume(m_bus);
        m_slider.onValueChanged.AddListener(SetVolume);
    }

    private void OnDisable() {
        m_slider.onValueChanged.RemoveListener(SetVolume);
    }

    private void SetVolume(float _value) {
        Audio.SetVolume(m_bus, _value);
    }
}
```

The volume is saved automatically and loaded when the game starts. `Audio.SetMuted(bus, true)` mutes a bus and keeps its volume for later.

## Pause

Setting `Time.timeScale` to 0 does not stop the audio. Pause it yourself:

```csharp
// GamePause.cs
using HarryTools.Audio;
using UnityEngine;

public class GamePause : MonoBehaviour {
    // Connect it to the pause button
    public void Pause() {
        Time.timeScale = 0f;
        Audio.Pause();
    }

    // Connect it to the resume button
    public void Resume() {
        Time.timeScale = 1f;
        Audio.Resume();
    }
}
```

The sounds of the pause menu have to be heard anyway: activate **Ignore Pause** in them. To pause only one bus, use `Audio.Pause(AudioBus.SFX)`.

## Characters that speak

1. Create a **Speaker** for each character: Create > HarryTools > Audio > Speaker.
2. Create a **Voice** for each line, with its clip and its **Speaker**.
3. Add an **Audio Emitter** component to the character in the scene and choose the same **Speaker**.
4. To hear the voice from where the character is, set **Spatial Blend** to 1 in the Voice.

```csharp
// Greeter.cs
using HarryTools.Audio;
using UnityEngine;

public class Greeter : MonoBehaviour {
    [SerializeField] private AudioEmitter m_emitter;
    [SerializeField] private VoiceAsset m_greeting;

    // Call it when the player gets close
    public void Greet() {
        m_emitter.Say(m_greeting);
    }
}
```

A character does not talk over itself. If it is already speaking, the new line waits. To cut the current one instead, change **Busy Policy** to `Interrupt`.

While someone speaks, the music gets quieter. You can change how much in **Ducking**, in Project Settings.

### Conversations

A **Conversation** is a list of voices with a pause after each one. Each line comes out of the character that has the same Speaker.

```csharp
// ConversationStarter.cs
using HarryTools.Audio;
using UnityEngine;

public class ConversationStarter : MonoBehaviour {
    [SerializeField] private ConversationAsset m_conversation;

    private ConversationHandle m_playing;

    public void Begin() {
        m_playing = Audio.Voices.Play(m_conversation);
    }

    // Connect it to a "Skip" button
    public void Skip() {
        m_playing.Stop();
    }
}
```

### Voices through a phone or a radio

1. Create an **Effect Preset** (Create > HarryTools > Audio). For a phone, activate **Low Pass** with 3000 Hz, **High Pass** with 500 Hz and a little **Distortion**.
2. Assign it to **Effect** in the Audio Emitter.

Everything that comes out of that emitter has the effect.

## Play without a field in the inspector

The package also writes a class with the names of all your sounds, so you can use them directly. The folders inside `Assets/Audio` are the groups: the `Jump` sound in the `Player` folder is `Sounds.Player.Jump`.

```csharp
// Coin.cs
using HarryTools.Audio;
using UnityEngine;

public class Coin : MonoBehaviour {
    public void Collect() {
        Audio.Play(Sounds.Player.Jump, transform.position);
        Destroy(gameObject);
    }
}
```

They are not strings: the editor completes them while you write. If you rename or delete a sound, the code that used it stops compiling, so you find out at once.

There is one class for each kind: `Sounds`, `Music`, `Voices` and `Conversations`. Use the one you find more comfortable, fields or names. Both play the same files.

> If your scripts are inside an assembly definition, the generated file has to be in its folder. Change **Generated File Path** in Project Settings.

## What you will use most

| Member | What it does |
|---|---|
| `Audio.Play(sound)` | Plays a sound. Add a position or a transform to place it. |
| `Audio.Stop(sound)` | Stops all the copies of a sound. |
| `Audio.StopAll()` | Stops all the sounds and voices. The music continues. |
| `handle.Stop()` | Stops one sound that you saved. |
| `handle.SetVolume(volume, seconds)` | Changes its volume. |
| `handle.IsPlaying` | `true` while it plays. |
| `handle.OnEnded(method)` | Calls a method when it ends. |
| `Audio.Music.Play(music)` / `Stop()` | Changes or stops the music. |
| `emitter.Say(voice)` | A character says a line. |
| `Audio.Voices.Play(conversation)` | Starts a conversation. |
| `Audio.SetVolume(bus, volume)` / `GetVolume(bus)` | Volume of a bus, from 0 to 1. |
| `Audio.SetMuted(bus, muted)` | Mutes a bus. |
| `Audio.Pause()` / `Resume()` | Pauses everything. |

## Samples

In **Package Manager > HarryTools Audio > Samples**:

- **Subtitles:** subtitles in several languages for your sounds and voices. Install Unity Localization before importing it. See [how to use it](REFERENCE.md#subtitles-sample).
- **Acoustics:** walls that muffle the sound, echo depending on the room, and sounds that arrive through the open door. It works in 3D and 2D. See [how to use it](REFERENCE.md#acoustics-sample).

## If something does not work

**A 3D sound is heard the same from everywhere.** Its **Spatial Blend** is 0. Set it to 1.

**A sound does not play.** Check that it has a clip in **Clips**, that the scene has an Audio Listener, and that the volume of its bus is not 0: the package remembers the last volume that was set. If it has a **Cooldown** or **Max Instances** with the `Ignore` policy, some plays are skipped.

**`is not in the audio catalog` in the console.** The list of sounds is out of date. Press **Rebuild Catalog and Ids** in **Project Settings > HarryTools > Audio**.

**`Sounds` does not exist in my code.** Open the settings page once so the class is created. If your scripts are in an assembly definition, see the note in [Play without a field](#play-without-a-field-in-the-inspector).

**The audio continues while the game is paused.** Call `Audio.Pause()`.

**The voice does not come out of the character.** The Audio Emitter and the Voice must have the same **Speaker**, and the Voice needs **Spatial Blend** at 1.

**In WebGL the effects are not heard.** WebGL does not support them. The volumes work.

## More

The [reference](REFERENCE.md) has every detail: the rules when too many sounds play, loop points in the music, saving the volumes in your own system, the actions for the Actions package, and how to write your own acoustic effects.
