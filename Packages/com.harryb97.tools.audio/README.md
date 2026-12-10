# Audio

Audio system for Unity:

- Catalog of audio assets (sounds, music, voices, conversations and spatial profiles) with a generated class to access them from code.
- Per-bus playback with pooling, instance limits, cooldown and priorities, with no GC on the normal path.
- Music with crossfade, intro plus loop and loop points, and music zones.
- Voices and conversations with emitters, effect presets and queues.
- Per-bus volume, mute, pause and ducking, with persistence.
- Pluggable acoustic modules (occlusion, reverb...) and WebGL support.
- Optional actions for `actions`, and a picker with search and preview in the inspector.
- Optional localized subtitles sample (requires Unity Localization), with events to draw them with your own UI.

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.audio/). The CLI also adds UniTask and the `com.harryb97.*` packages it depends on:

```sh
openupm add com.harryb97.tools.audio@1.0.0-beta.6
```

To install it from a git URL you also have to add its dependencies, because Unity does not resolve them in that case. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.audio": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.audio#audio/1.0.0-beta.6",
"com.harryb97.tools.gameloop": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.gameloop#gameloop/1.1.0",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.harryutils": "https://github.com/HarryB977/HarryUtils.git#2.1.0",
"com.cysharp.unitask": "2.5.10"
```

The actions (`Actions/` folder, `HarryTools.Audio.Actions` asmdef) only compile if the project has the `actions` and `conditions` packages.

## Getting started

1. Open **Edit > Project Settings > HarryTools > Audio** (or **Tools > HarryTools > Audio > Open Settings**). This creates the `AudioProjectSettings`, where you configure the mixer, the catalog, the buses, ducking, voice limits and the path of the generated ids file.
2. Create the `Assets/Audio` folder (it is the default **Category Root Folder**). Its subfolders become the groups of the generated class.
3. Create a sound with **Create > HarryTools > Audio > Sound** inside, for example, `Assets/Audio/Player/`, and assign one or more clips.
4. Play it:

```csharp
using HarryTools.Audio;

Audio.Play(Sounds.Player.Jump);                       // no position: follows the AudioListener (origin if there is none)
Audio.Play(Sounds.Player.Jump, transform.position);   // 3D at a point
Audio.Play(Sounds.Player.Footstep, transform);        // 3D following a transform
```

The mixer is optional: without one, the volume is multiplied on each `AudioSource`.

> In code inside a `HarryTools.*` namespace other than `HarryTools.Audio`, `Audio` may resolve to the namespace instead of the class. Use `HarryTools.Audio.Audio` or an alias (`using AudioSystem = HarryTools.Audio.Audio;`), the same as `UI` in the `ui` package.

## Asset types

| Asset | Menu | Purpose |
|---|---|---|
| **Sound** | Create > HarryTools > Audio > Sound | Effects. SFX bus by default |
| **Music** | Create > HarryTools > Audio > Music | Long tracks with intro and loop points. Music bus |
| **Voice** | Create > HarryTools > Audio > Voice | One line of dialogue with its `Speaker`. Voice bus |
| **Conversation** | Create > HarryTools > Audio > Conversation | List of voices with a pause between lines |
| **Speaker** | Create > HarryTools > Audio > Speaker | Who is speaking; can carry a default effect preset |
| **Effect Preset** | Create > HarryTools > Audio > Effect Preset | Low-pass/high-pass filters, distortion and echo, and an optional mixer output |
| **Spatial Profile** | Create > HarryTools > Audio > Spatial Profile | Reusable spatial settings; they replace the inline ones |
| **Catalog** | Create > HarryTools > Audio > Catalog | List of all assets; maintained by the editor |

Sounds, music and voices share these settings: clip selection (Random, RandomNoRepeat, Shuffle, Sequence), random volume and pitch ranges, delay, **Cooldown**, **Max Instances** with its policy (StealOldest, StealQuietest, Ignore), priority, bus, own mixer output, spatial settings, loop, FadeIn/FadeOut, *Ignore Pause* and *Follow Time Scale*.

When the pool is full, a new sound takes the least audible voice (priority × volume × estimated distance attenuation) among those with equal or lower priority than its own, and only if that voice is less audible than the new sound; otherwise the new sound does not play. A voice with higher priority is never taken, however far away it is.

### IDs and generated class

Each asset gets a stable ID. If you duplicate it with Ctrl+D, the duplicate gets a new one and the original does not change. The editor maintains the catalog and generates an ids file (by default `Assets/HarryTools/Audio/AudioIds.g.cs`) with the `Sounds`, `Music`, `Voices` and `Conversations` classes, grouped by subfolder:

```csharp
Audio.Play(Sounds.Player.Jump);
Audio.Music.Play(Music.Menu.Theme);
Audio.Voices.Play(Voices.Npc.Greeting);
```

- You can force regeneration with **Tools > HarryTools > Audio > Regenerate Ids**.
- The file location and the namespace of the classes (global by default) are changed in Project Settings. It compiles in the assembly of the folder it is in: if the game uses its own asmdefs, put it inside the folder of one of them.
- Renaming or deleting an asset makes the code that used it stop compiling. This is intentional: that way no references break silently.
- `SoundRef`, `MusicRef`, `VoiceRef` and `ConversationRef` fields store the ID, not the asset. A reference to an asset that is not yet in the catalog shows as "Missing" until the catalog is rebuilt.
- The inspector picker searches by name and has a ▶ button to preview the audio.

## Handles

`Audio.Play` returns an `AudioHandle`, a generation-checked struct: if the voice has already been reused for another sound, the old handle cannot stop or modify the new one.

```csharp
AudioHandle h = Audio.Play(Sounds.Ambience.Wind, transform)
    .WithVolume(0.6f, 0.8f)
    .WithPitch(0.95f, 1.05f);

h.SetVolume(0.2f, 1.5f);   // to 0.2 over 1.5 s
h.At(otherPosition);
h.Follow(otherTransform);
h.Pause(); h.Resume();
h.Stop(0.5f);              // with fade; -1 uses the asset's FadeOut

h.OnEnded(_h => Debug.Log("end"));
await h.WaitForEnd(token);

Audio.Started += _h => { };  Audio.Ended += _h => { };
Audio.Stop(Sounds.Ambience.Wind);
Audio.StopAll(0.5f);      // sounds, voices and conversations; music keeps playing (Audio.Music.Stop)
```

`IsValid`, `IsPlaying`, `IsPaused` and `Asset` query the current state. `InDelay` is `true` until the asset's `Delay` has passed: the playback exists (and `Audio.Started` has already fired) but cannot be heard yet. If the transform a sound follows is destroyed, the sound continues at its last position and ends normally.

## Music

```csharp
Audio.Music.Play(Music.Menu.Theme);          // crossfade -1
Audio.Music.Play(Music.Level.Forest, 2f);    // 2 s crossfade
Audio.Music.Stop();                          // Stop(-1)
Audio.Music.Pause(); Audio.Music.Resume();
Audio.Music.Changed += _asset => { };
```

- Crossfade `-1`: uses the asset's `FadeIn` if nothing is playing; if something is already playing, uses `DefaultCrossfade` from the settings. `Stop(-1)` uses the asset's `FadeOut`.
- A track can have an **Intro** that plays once before the loop (`Clips[0]` is the loop), or **loop points** (LoopStart/LoopEnd) inside the clip. Loop points need a range of at least 0.5 s.
- Music pitch is always 1: neither the pitch range nor *Follow Time Scale* apply.

### Music zones

Add a **MusicZone** (Add Component > HarryTools > Audio > Music Zone) to an object with a collider (a trigger is recommended): Box, Sphere, Capsule or convex MeshCollider. While the listener is inside, its music plays; if zones overlap, the one with the highest `Priority` wins and, on a tie, the one entered last.

- `MeshCollider`s must be convex: the zone is checked with `ClosestPoint`.
- When leaving all zones, the music from before the first zone is restored, even if `Audio.Music.Play` was called while inside.

## Voices and conversations

```csharp
Audio.Voices.Play(Voices.Npc.Greeting, emitter);          // AudioHandle
ConversationHandle c = Audio.Voices.Play(Conversations.Shop.Intro);
await c.WaitForEnd(token);
c.Stop();
int line = c.CurrentLine;

Audio.Voices.LineStarted += _info => { };
Audio.Voices.LineEnded += (_info, _interrupted) => { };
Audio.Voices.StopAll();
```

- A conversation plays its lines in order, with the `PauseAfter` of each one. That pause does not count while the audio (or the line's bus) or `AudioListener.pause` is paused, unless the voice has *Ignore Pause*.
- Queued lines reserve a voice from the pool: size **Max Voices** taking into account the conversations that may be active at the same time.
- If a queued line has its voice stolen, it is discarded without firing events.
- The reservation counts towards `MaxInstances` and starts the asset's `Cooldown`.

### Emitters

The **AudioEmitter** component represents a character: it has a `Speaker`, an optional `Effect` (if empty, it uses the speaker's `DefaultEffect`) and a `BusyPolicy` (Queue: lines wait their turn; Interrupt: a new line cuts off the current one).

```csharp
emitter.Say(voice);       // VoiceAsset (e.g. assigned in the inspector)
emitter.Play(sound);      // SoundAsset, with the emitter's effect
bool speaking = emitter.IsSpeaking;
```

The emitter's `Say` and `Play` take assets (`VoiceAsset`, `SoundAsset`), not the generated references. With a reference, use `Audio.Voices.Play(Voices.Npc.Greeting, emitter)`.

If the emitter's GameObject is destroyed in the middle of a line, the conversation continues in 2D.

### Effect presets: the phone

1. Create an **Effect Preset** and enable *Low Pass* (cutoff 3000 Hz), *High Pass* (cutoff 500 Hz) and some *Distortion*.
2. Assign it as the `Effect` of the phone's emitter (or as the `DefaultEffect` of the "Phone" speaker).
3. Any line or sound that goes through that emitter sounds like a call.

## Buses, volume, pause and ducking

The buses are `Master`, `Music`, `SFX`, `Ambience`, `Voice` and `UI`. Each one is assigned to a mixer group and to an exposed volume parameter in dB (`MasterVolume`, `MusicVolume`...).

```csharp
Audio.SetVolume(AudioBus.Music, 0.5f);   // linear 0..1
Audio.SetMuted(AudioBus.SFX, true);
float v = Audio.GetVolume(AudioBus.Music);
```

Volume 0 maps to -80 dB (never `-Infinity`), and unmuting restores the previous volume.

**Pause**: it is explicit, only with `Audio.Pause()` and `Audio.Resume()`; it does not depend on `Time.timeScale`. `Audio.Pause(AudioBus.Master)` pauses all buses. Assets with *Ignore Pause* keep playing, and *Follow Time Scale* (optional per asset) scales the pitch with `Time.timeScale`.

**Ducking**: each rule specifies a trigger bus, a target bus, the attenuation in dB and the attack and release times. The attenuation is applied as a dB offset on the exposed volume parameter, and the trigger is the bus's voices that are playing and not paused. For example, lowering Music by -8 dB while Voice is playing.

### Persistence

Volumes and mute are saved to `PlayerPrefs` by default (key `PersistenceKey` in the settings), with a deferred save so it does not write on every change. For another save system, implement `IAudioSettingsStore` (for example, an adapter for `localdata`) and assign it with `Audio.SetStore`, which loads the data when assigned:

```csharp
public sealed class MyStore : IAudioSettingsStore {
    public async UniTask<AudioVolumeData?> Load() {
        // return null if nothing has been saved yet
        return null;
    }

    public async UniTask Save(AudioVolumeData _data) {
        // save _data wherever appropriate
    }
}

Audio.SetStore(new MyStore());
```

## Components

- **SoundPlayer** (Add Component > HarryTools > Audio > Sound Player): plays a sound on enable, on start or manually (`Play`/`Stop`). It can follow the object and stop on disable.
- **AudioEmitter** and **MusicZone**: see above.

## Actions

If the project has `actions`, these actions appear in the **Audio** menu: *Play Sound*, *Stop Sound*, *Play Music*, *Stop Music*, *Play Voice*, *Play Conversation*, *Set Bus Volume*, *Pause Audio* and *Resume Audio*. The playback ones can wait for the audio to finish and, if the list is cancelled, they stop it.

## Acoustic modules

The core has no geometry code. Acoustic effects (occlusion, reverb...) are provided by modules that implement `IAcousticModule` and are registered with `Audio.RegisterModule(m)` / `Audio.UnregisterModule(m)`.

```csharp
public sealed class MyOcclusion : IAcousticModule {
    public int Order => 0;
    public float UpdateInterval => 0.1f;   // 0 = every tick

    public void Evaluate(ReadOnlySpan<AcousticQuery> _queries, Span<AcousticResult> _results) {
        for (int i = 0; i < _queries.Length; i++) {
            bool blocked = Physics.Linecast(_queries[i].ListenerPosition, _queries[i].SourcePosition);
            _results[i].VolumeMultiplier = blocked ? 0.4f : 1f;
            _results[i].LowPassCutoff = blocked ? 1500f : AcousticResult.NeutralLowPass;
        }
    }
}
```

Contract:

- Each module writes its own result starting from an `AcousticResult.Neutral`; it does not accumulate on top of other modules.
- The core combines the results of all modules in order: volumes are multiplied, the lowest low-pass and the highest high-pass win, and the perceived position is that of the last module that sets it.
- A module with an `UpdateInterval` keeps contributing its last result between evaluations.
- Only up to `MaxSimulated` voices are simulated per tick.
- A module can write reverb (`HasReverb` and `Reverb`). If several do, the last one by `Order` wins. Each voice carries a disabled `AudioReverbFilter` that turns on with that value and is smoothed like the rest. Without modules that write reverb, the filter stays off and there are no tails.
- A module that throws an exception is logged to the console and unregistered.
- `Evaluate` should not allocate memory if the game aims for zero GC.

## WebGL

WebGL has no mixer effects or parameters, so:

- Per-bus volume, mute and ducking are applied to `AudioSource.volume`.
- Effect presets, filters and acoustic modules are not applied.
- `PlayScheduled` is not used.

## Subtitles sample

Optional sample (Package Manager > HarryTools Audio > Samples > Subtitles) that adds localized subtitles to the sounds, voices and music in the catalog. It does not draw anything: it fires events and your UI decides how to show them. The core does not depend on the sample or on Unity Localization.

> **Beta:** the sample is part of `1.0.0-beta.2` and its API may change before 1.0.0.

### Installation

1. Install **Unity Localization** (`com.unity.localization`) **before** importing the sample; otherwise the sample does not compile.
2. Import the sample from the Package Manager.
3. The demo needs some localization settings that a sample cannot bring. Once: **Edit > Project Settings > Localization > Create** to create the *Localization Settings*, and in **Locale Generator** add `English (en)` and `Spanish (es)`. Without them the demo warns once in the console and shows no text.
4. Open `Demo/SubtitlesDemo.unity`. The demo reads the keyboard with the **Input System** (`com.unity.inputsystem`); without that package the demo scripts do not compile (the rest of the sample does) and the scene does nothing. If your scene already has an `AudioListener`, disable it: the demo brings its own.

### Usage

1. Add the **Subtitle Extension** to an audio asset (*Extensions* list, it is a `[SerializeReference]`). Speakers carry the **Speaker Subtitle Extension** with the localized name.
2. Each **entry** has a localized text (`LocalizedString`), a kind (**Dialogue**, spoken text, or **Caption**, description of a sound), a `Delay` from when the sound starts being heard and a `Duration` (0 lasts until the next entry of the same kind or until the end of the audio).
3. A **per-clip override** (`ClipOverrides`) replaces the asset's entries when that clip plays. It is useful with multi-clip assets (a shout, a footstep) whose text changes depending on the clip.
4. **Distance:** a 3D sound only shows its subtitles if the listener is within its hearing distance (15 m by default). It is changed per asset (*Override Hearing Distance*) or globally with a `SubtitleSettings` (`Subtitles.Settings`, which also holds the exit margin so it does not flicker at the edge).
5. Hook into the events:

```csharp
using HarryTools.Audio.Subtitles;

Subtitles.Started += _info => Show(_info.Id, _info.SpeakerName, _info.Text, _info.Kind);
Subtitles.TextChanged += _info => Change(_info.Id, _info.Text);   // language change while the line is visible
Subtitles.Ended += _info => Remove(_info.Id);
```

Each `Started` gets exactly one `Ended` with the same `Id`. `SubtitleInfo` carries `Text`, `Kind`, `Speaker`, `SpeakerName`, `Asset`, `Handle`, `Duration`, `Position` and `Is3D`.

**The UI must rely on `Ended`, not on `Duration`.** `Duration` is the expected time (`-1` if it lasts until a looping sound stops) and may not be met: the audio can stop earlier, or distance or player options can hide the line.

### Things to keep in mind

- The text arrives exactly as it comes out of the table: no tags are interpreted. A `[wait=1]` in the table reaches the event literally (the demo includes one).
- Subtitles start when the sound starts being heard: if the asset has its own `Delay`, no line appears before it passes, and if the sound stops within that `Delay` none appears.
- A 3D sound decides whether it is within hearing distance on the first frame after `Play`, so a chained `.At()` or `.Follow()` already counts. That is why its lines with `Delay` 0 appear one frame after the sound; those of a 2D sound appear in the same `Play`.
- Two entries of the same kind with the same `Delay`: the earlier one never shows. Entries of different kinds can overlap.
- With *End On Stop* disabled, when the audio stops the lines keep their remaining time. That time runs in unscaled time, also during the global pause.
- For the speaker only `VoiceAsset.Speaker` is used; the speaker of an `AudioEmitter` does not count.
- With a hearing distance `<= 0`, a 3D sound never shows its subtitles.
- **Music:** a track with the extension always shows its subtitles (no distance filter). There is no `AudioHandle` (`Handle` is not valid). Going from the intro to the loop does not reset the timeline; when changing or stopping the track, the previous track's lines end as when stopping a sound: with *End On Stop* enabled they end at that moment (in a crossfade, when it starts); with *End On Stop* disabled they keep their remaining time.
- **Player options:** `Subtitles.ShowDialogue` and `Subtitles.ShowCaptions` (enabled by default) hide each kind. They are saved to `PlayerPrefs`; to save them elsewhere implement `ISubtitleSettingsStore` (`Load` and `Save`) and pass it to `Subtitles.SetStore`.
- A text source other than Unity Localization: implement `ISubtitleTextSource` and pass it to `Subtitles.SetTextSource`.

### Demo

`SubtitlesDemo.unity` has no UI: `SubtitleConsoleLogger` writes each `Started`, `TextChanged` and `Ended` to the console, for example `[Dialogue] Mara: Hey you! Over here. (2.2s) #2`. Move the listener with WASD or the arrow keys (towards the rain, 20 m away, to get within its 15 m distance) and use the keys:

| Key | Action |
|---|---|
| 1 | The NPC says a line of dialogue with two staggered entries |
| 2 | "attention call" sound with three clips and per-clip overrides |
| 3 | Switches language (en/es) |
| 4 | Toggles `ShowDialogue` |
| 5 | Toggles `ShowCaptions` |

## Acoustics sample

Optional sample (Package Manager > HarryTools Audio > Samples > Acoustics) that makes 3D sounds sound different depending on what is between the source and the listener. It is a module that plugs into the core (`IAcousticModule`); the core does not depend on the sample.

> **Beta:** the sample is part of `1.0.0-beta.6` and its API may change before 1.0.0.

### What it does

- **Occlusion:** casts rays from the source (the center and points on a sphere around it) to the listener. The more of them are blocked, the more the sound is dampened and the more the highs are filtered.
- **Transmission:** whatever blocks lets part of the sound through depending on the material and the measured thickness of what the ray goes through. A brick wall lets almost nothing through; a wooden door, quite a bit more.
- **Air absorption:** the greater the distance, the fewer highs.
- **Audibility floor:** a fully blocked sound does not drop below `FloorDb` (-30 dB by default), with a maximum low-pass and high-pass. It is never fully silenced.
- **Per-room echo:** each sound gets the reverb of the room it is in, not the listener's (see below).
- **Pathing:** a blocked sound also arrives through doors and openings, heard from where it comes in (see below).

### Installation and usage

1. Import the sample from the Package Manager. It always needs the Physics (3D) module to compile. Physics 2D is an addition for 2D profiles (see *2D acoustics*), not an alternative.
2. Create a **profile** (**Create > HarryTools > Audio > Acoustics > Profile**) or use `Presets/DefaultProfile.asset` (`Presets/DefaultProfile2D.asset` in 2D).
3. Add the **Acoustics Bootstrap** component to an object in the scene and assign the profile to it. It simulates while the component is enabled. You can also call `Acoustics.Use(profile)` and `Acoustics.Stop()` from code.
4. Assign materials to the colliders (see below).

### Profile and per-platform overrides

`AcousticProfile` groups the toggles (`Occlusion`, `Transmission`, `AirAbsorption`, `Reverb`, `Pathing`), the budgets, the layers that block sound (`Geometry`, no triggers), the default material and the result limits (`FloorDb`, `MinLowPass`, `MaxHighPass`). The `PlatformOverrides` list replaces the whole profile on the specified platforms: for example, a cheaper profile for mobile with fewer rays and a longer interval.

### Materials

An `AcousticMaterial` stores, for three bands (low, mid, high), how much energy it absorbs and how much it lets through across 0.2 m. The sample includes eight examples in `Presets/` (brick, concrete, plaster, wood, glass, metal, carpet and fabric). For a collider, the first one that exists is used:

1. An **Acoustic Surface** component on the object itself or on a parent (the closest one to the collider).
2. The collider's `PhysicsMaterial`, if it is in the profile's `PhysicsMaterials` list.
3. The profile's `DefaultMaterial`. Without any, the surface lets nothing through.

One **Acoustic Surface** on the parent of a wall made of several pieces is enough. For 2D colliders, see *2D acoustics*.

### Per-sound extension

Add the **Acoustic Source Extension** to an audio asset (*Extensions* list) to tune that sound: `Radius` (radius in meters of the sphere that represents the source), `Exclude` (do not simulate it) and `ReverbSend` (how much echo that sound gets; 0 turns it off, 1 is normal). Without the extension the default values are used.

### Cost and budgets

Each simulated sound casts 2 central rays plus `OcclusionRays` (8 by default). With `Pathing`, each blocked sound adds up to 16 more rays per evaluation (in 2D, up to 12: 4 corners and 8 candidates), also from `RayBudgetPerFrame` (see Pathing). Work is limited per frame with `RayBudgetPerFrame` (256) and `MainThreadBudgetMs` (0.5 ms): whatever does not fit waits for the next frame and the sound keeps its last result. Each voice is re-evaluated every `UpdateInterval` (0.1 s). The core only simulates up to `MaxSimulated` voices per tick, the most audible ones. The module generates no garbage per tick; it only allocates memory when creating or growing buffers.

### Per-room echo

Each simulated sound plays with the echo of the room it is in. Rays are cast in all directions around the source; the reverb is computed from the average distance to the first surface (the mean free path), how much escapes without hitting anything and what the material of each surface absorbs: an empty concrete garage gives a long, pronounced echo, a carpeted living room gives almost none. The listener only decides which sounds are heard and with what filter, not what echo they have.

Rays are shared per space cell: sounds in the same cell use the same estimate. Each cell keeps a ring of samples that is renewed little by little, so if the geometry changes (a wall falling) the echo updates by itself without detecting anything.

**What a room needs to produce echo:** colliders that enclose it, that is walls, floor and ceiling. A ray that hits nothing counts as open space, so a room without a floor or ceiling collider sounds as if it were outdoors, with little echo even if it has four walls. A floor alone, without walls or ceiling, counts as outdoors and gives no echo. The colliders can be collider-only (invisible) objects with an **Acoustic Surface** to set their material. The demo does it this way: the floors have colliders and the living room and the garage have an invisible ceiling (`Ceilings (colliders only)`).

Profile parameters:

- `Reverb`: turns per-room echo on or off.
- `RoomMaxDistance` (30 m): how far the rays reach. A ray that hits nothing counts as open space.
- `RoomCellSize` (2 m): cell size. Smaller is more precise and more expensive.
- `RoomRays` (32): samples each cell keeps.
- `RoomRaysPerUpdate` (8): rays renewed per update of a cell.
- `ReverbWet`: echo volume for the whole profile. It is multiplied by each sound's `ReverbSend`.

With the default values a cell is fully renewed every 0.4 s (32 rays at 8 per update every `UpdateInterval` of 0.1 s). A newly created cell has no echo until half of its samples arrive; meanwhile the sound keeps whatever it had. A source that crosses cells quickly keeps the last estimate until the new cell is ready.

Echo rays share the budget with occlusion: when the ray or time budget is tight, the direct sound takes priority over the echo.

**Tails:** when a sound with echo ends, its reverb keeps ringing for a few moments so it does not cut off abruptly.

- `Stop()` without fade leaves the echo; `Stop(0f)` cuts it; `Audio.StopAll` also cuts the tails.
- A tail lasts at most 5 s.
- `Ended`, `WaitForEnd`, conversations and subtitles happen when the clip ends, not when the tail ends.
- A voice in its tail takes up a pool slot and is the first one stolen when the pool fills up, so it never prevents a new `Play`. An old handle does not touch it. `Audio.Pause` freezes it.

**Cost:** each voice with echo carries an `AudioReverbFilter`; the mixer cost grows with the number of simulated voices, which the core limits with `MaxSimulated`; echo tails have the same cap and, when it is exceeded, the oldest one is cut. The module generates no garbage per tick.

**WebGL:** there is no reverb and no tails (no mixer or filters), like the rest of the acoustics.

### Pathing

With `Pathing` on, a sound blocked by a wall is also heard through wherever it can arrive: the open door, the arch, the corridor. Instead of hearing it go through the wall, the listener hears it coming from the opening, and it sounds louder the shorter the detour.

**How it works:** a grid of probes is spread around the listener, fixed to the world, with coordinates `(k + 0.5) · ProbeSpacing` on all three axes. The region is a cylinder: `ProbeRadius` horizontally and `ProbeVerticalExtent` up and down, capped at `MaxProbes`. The flood advances from the listener, so in the initial flood with the listener standing still, when the cap is reached the far probes are missing, never the near ones. Each probe connects to its neighbors (+x, +z, the two horizontal diagonals and +y) by casting rays in both directions; a connection is open if the center line between the two probes, or one of the two parallel lines at ±`ProbeSpacing / 3`, is clear in both directions. A single Dijkstra from the listener, time-sliced, gives the shortest path to each probe, and its cost does not grow with the number of voices.

Only voices whose open fraction is below `PathMaxOpen` use a path: a sound with direct line of sight pays nothing. The path sound is energy-mixed with the direct sound and is heard from the point where the path reaches the listener (`PerceivedPosition`). The core applies that position instantly and smooths the volume over 0.1 s, so the module smooths the position with the same filter and gives the volume of the final position: both arrive at the same time and the level goes from one to the other without jumps or spikes. The path volume never exceeds what it would have with a clear line. The audibility floor is applied at the end, also with a path.

Profile parameters:

- `Pathing`: turns everything on or off. When off, no probe rays are cast and each voice's result is the same as in beta.4, except for the `MaxWallThickness` cap: a wall thicker than 0.6 m now lets more sound through than before.
- `ProbeRadius` (32 m) and `ProbeVerticalExtent` (6 m): size of the region. In 2D `ProbeVerticalExtent` is ignored.
- `ProbeSpacing` (1.5 m): spacing between probes. Smaller detects narrower gaps and costs more probes.
- `MaxProbes` (4096): probe cap. All arrays are sized on setup.
- `PathRaysPerFrame` (96): rays per frame for the field. It uses at most half of what remains of the budget, to leave rays for the room echo, which runs afterwards.
- `PathMaxOpen` (0.75): open fraction from which a voice no longer uses a path.
- `PathMidDbPerMeter` (0.03) and `PathHighDbPerMeter` (0.12): loss per meter of detour in mids and highs.
- `MaxWallThickness` (0.6 m): maximum measured thickness for transmission. A mesh that forms several walls does not count everything between them as thickness.

**Scene changes:** connections react to colliders that move, appear, are disabled or are destroyed within about 0.5 s (a door opening, a wall falling). A blocked connection watches the collider that blocks it. Open connections are only rechecked, every 0.25 s, when some path uses them.

**Cost:** the field spends at most `min(PathRaysPerFrame, remaining rays / 2)` per frame, taken from the same budget as occlusion. It advances whenever there is some simulated voice, even if none is blocked. A connection with a clear center line costs two rays. If the center line hits, the parallel lines are tried, and each one costs up to six (the line and the check from the free point at each end): a blocked connection costs up to 14 rays (2 + 6 + 6) and one that opens a parallel line, usually 8. In addition, each blocked voice casts up to 16 rays per evaluation (to the 8 corners of its cell, and from the listener to 8 probes of its path; in 2D, cells have 4 corners and the voice adds up to 12), which come out of `RayBudgetPerFrame` and not `PathRaysPerFrame`. No GC per tick: memory is allocated on setup. With the demo profile the whole house is ready in under 0.3 s; filling the 4096 probes of the cylinder in an open outdoor area takes about 13 s, without affecting the nearby probes, which are ready first.

**Requirements:**

- It needs `Occlusion` or `Transmission` on: without them there are no blocked voices to route.
- The field only casts rays in a frame if `min(PathRaysPerFrame, remaining rays / 2)` reaches 10, that is, if at least 20 rays remain after the voices. With fewer it does not advance and there is no pathing (the module continues with direct and transmission).
- A blocked voice only traces its path if 2 + `OcclusionRays` + up to 16 rays fit in the frame. If they do not fit, it goes first next time; if they do not fit even going first, it keeps its last path for at most 0.5 s and then falls back to direct and transmission.
- On startup or after a listener teleport the region is rebuilt, and for roughly the first second there is no path. Meanwhile the voice plays with direct and transmission. Right after a teleport the previous path tree may be used for a few frames.

**Limitations:**

- The grid only connects in 8 horizontal directions (plus vertical), so a detour can measure up to 8% longer.
- Probes can end up to `ProbeSpacing / 3` inside a wall, so that doors and corridors narrower than the spacing are found. Even so, gaps under ~0.5 m may not be detected.
- A narrow passage next to a wall made with a non-convex `MeshCollider` may not be found: the sound does not go through it, but it does not leak either. A non-convex mesh counts as a single wall.
- There is no real diffraction: the sound arrives along the shortest open path, it does not bend around edges.
- An open connection that no path uses can be stale until some path puts it through a recheck.
- If `MaxProbes` is reached the far probes are missing, and the sounds that depend on them have no path.
- The rays from the listener to the probes and from the source to the corners of its cell go in one direction only, and a ray does not hit a face from behind. With a single-sided wall (a plane or an open mesh), a listener or a source less than one cell from its back side can see probes on the other side, and the path leaks.
- A collider that rotates without its bounding box (AABB) changing does not count as a change.
- A new voice traces its path from its second evaluation on, so a blocked sound shorter than about 0.2 s never uses a path.
- The field only advances while there is some simulated voice.
- A wide opening that closes can take several 0.25 s rounds to stop being used, one for each open connection the next path tries.
- The field's memory is around 2.5 MB with 4096 probes.
- Probe gizmos are heavy with many probes.
- Moving colliders on the acoustic layers cause their connections to be retraced and the path to be searched again every 0.25 s.

### 2D acoustics

The profile's `Space` field chooses which physics is traced: `Physics3D` (default) or `Physics2D`. With `Physics2D` the geometry is the 2D colliders on the world XY plane, and Z is depth. `Presets/DefaultProfile2D.asset` is the default profile with `Space = Physics2D` and `RayBudgetPerFrame = 128`. Occlusion, transmission, air absorption, per-room echo and pathing work the same as in 3D, traced on the plane: the points of the occlusion sphere and the directions of the echo rays are spread on a circle on the plane.

**Requirements:**

- The Physics 2D module (`com.unity.modules.physics2d`). Without it, a profile with `Space = Physics2D` writes a warning to the console and acoustics do not start: sounds play with the core's standard 3D. The rest of the sample compiles without the Physics 2D module, but it always needs the Physics (3D) module.
- Sounds with *spatial blend* greater than 0, as in 3D.

**Materials:** an **Acoustic Surface** works the same on 2D objects. Instead of `PhysicsMaterials`, the profile's `PhysicsMaterials2D` table is used (`PhysicsMaterial2D` → `AcousticMaterial`). For a 2D collider, the first one that exists is used:

1. An **Acoustic Surface** on the object itself or on a parent.
2. The collider's `PhysicsMaterial2D`, or that of its `Rigidbody2D` if the collider has none, if it is in `PhysicsMaterials2D`.
3. The profile's `DefaultMaterial`.

**Cost:** `Physics2D` has no job-based queries, so 2D rays are cast on the main thread while the module evaluates: each ray is a call to `Physics2D.Raycast`. `MainThreadBudgetMs` does not limit the time of those rays: a frame's rays are cast in full and synchronously, even if they go over the limit. What limits how many calls there are per frame is `RayBudgetPerFrame`, which is why the 2D preset uses half the rays of the 3D one. The millisecond budget only defers reading results, the pathing search and the other module. Results are read on the next frame, as in 3D. The sample does not change `Physics2D.queriesStartInColliders` or `Physics2D.queriesHitTriggers`.

**Colliders:** any non-trigger `Collider2D` on the `Geometry` layers counts. Collider depth does not count: `Physics2D` treats them all on the same plane. An `EdgeCollider2D`, or a `CompositeCollider2D` in outline mode, without `edgeRadius` has no interior: the ray crosses it at a single point and it counts as a wall of its material with the reference thickness (0.2 m). With `edgeRadius` greater than 0 it has an interior and is measured like any other collider. A genuinely thin wall keeps its measured thickness: the reference thickness only replaces the measured one when the ray's entry and exit coincide.

**Listener depth:** occlusion, echo and pathing trace on the plane, so with the listener at a different depth than the sources they give the same occlusion, the same echo and the same path. The core's rolloff uses 3D distance: the depth difference between the listener and the source adds distance and lowers the volume. The pathing path length also includes depth, and the perceived position keeps the source's depth.

**Pathing probes:** in 2D there is a single layer of probes on the plane, each cell has 4 corners instead of 8, there are no vertical connections and the region is a circle of `ProbeRadius` around the listener. `ProbeVerticalExtent` is ignored.

**Per-room echo:** on the plane there is no floor or ceiling, so a room enclosed by walls already gives echo.

**Changing profile at runtime:** switching from a 3D profile to a 2D one, or the other way round, stops the simulation and recreates it with the other geometry. Sounds keep playing, but voices are left without acoustic effects for at least one or two frames; the echo cells and the probe region take longer to fill again.

**Limitations:**

- A source and a listener at the same XY point on the plane, even if at different depths, get no occlusion, transmission or path, and the direct sound only gets air absorption. Room echo is still applied.
- 2D rays cost main-thread time and are not limited by `MainThreadBudgetMs`: the per-frame cap is `RayBudgetPerFrame`.
- A `TilemapCollider2D` or a `CompositeCollider2D` that forms several walls counts as a single wall, with the thickness capped at `MaxWallThickness`, because `Physics2D` returns one hit per collider.
- 2D colliders moved through the `Transform` are only seen by rays after physics sync (the next `FixedUpdate` or `Physics2D.SyncTransforms`), so not while the game is paused with `Time.timeScale` at 0.

### What is and is not simulated

- Only sounds with *spatial blend* greater than 0 are simulated. A 2D sound does not change.
- It does not work on WebGL (no mixer or filters).
- A sound that is actually buried inside a solid collider does not register as blocked: that collider does not count as an obstacle.
- The check for whether an end point is inside a collider is only done on convex colliders: non-convex `MeshCollider`s and terrain are not checked.
- An open mesh has no defined interior, so a nominal thickness is assumed.
- The material and profile presets are starting values that are best tuned by ear.
- Pathing has its own limitations (see its section).
- A room without floor or ceiling colliders is estimated as open space and gives hardly any echo.
- Reverb is an estimate of the space around the source with a few dozen rays: a room with small gaps or a very irregular shape can give an approximate value.

### Debugging in the Scene view

Check **Debug Gizmos** on the Acoustics Bootstrap and enter Play: in the Scene view (with *Gizmos* enabled) each simulated sound draws the line to the listener (green clear, red blocked), the clear or blocked occlusion rays, the points where it goes through surfaces with the name of their material, and the volume and filters it gets. For echo it draws the room cell of each sound, a sphere with its mean free path and a color that goes from cyan (dry) to magenta (lots of echo) according to `Wet`, with the decay time. For pathing it draws the probes as blue dots, the open connections as faint lines, and for each voice with a path the chosen route in orange, the anchor (orange circle) and the perceived position (magenta sphere). It only exists in the Scene view, there is no in-game UI. Enabling it copies some per-voice data; leave it off in builds.

### Demo

`Demo/AcousticsHouse.unity` is a house seen from above with a living room (the radio plays on a loop), a corridor, a kitchen connected by an arch, and an empty garage. There is a wooden door between the living room and the corridor and a concrete wall between the living room and the garage. The living room has carpet and the garage has metal walls and ceiling with a concrete floor, so the same radio sounds with much more echo in the garage. The green sphere is the listener. It reads the keyboard with the **Input System** (`com.unity.inputsystem`); without that package the demo scripts do not compile. The scene materials use the URP Lit shader: in another pipeline, reassign them. If your scene already has an `AudioListener`, disable it: the demo brings its own.

| Key | Action |
|---|---|
| WASD or arrows | Moves the listener (goes through walls) |
| E | Picks up the radio if you are within 2.5 m, or drops it on the floor |
| F | Opens or closes the door |
| G | Destroys the concrete wall |
| R | Plays a short click on the radio: the room's echo tail is heard after it ends |
| T | Turns the radio off or on, to hear the click's echo without the loop on top |

Each action writes a line to the console. Activate the Scene tab during Play to see the gizmos. The demo adds no keys for pathing: with the door closed the radio is only heard through transmission from the corridor; open it with F and it is heard coming from the door. The living room and the garage have a ceiling, so the region does not escape upwards from them; the kitchen and the corridor have no ceiling, so the region extends outwards up to `MaxProbes`. Destroy the wall with G so the region reaches the garage.

`Demo2D/AcousticsTopDown.unity` is the same house in 2D, seen from above: 2D sprites and colliders on the XY plane, with the `DefaultProfile2D` profile and gizmos enabled. The `AudioListener` is on the player, at z = 0, and the camera follows it without a listener. The keys are the same as in the table above; WASD and the arrows move the player on the plane. On the plane there is no floor or ceiling: the floors are only sprites and each room's echo depends on its walls. The sprites use the built-in `Sprites-Default` material. Its scripts need the **Input System** and the Physics 2D module; without either of them they do not compile.

## Limitations

- Audio does not pause just with `Time.timeScale`; you have to call `Audio.Pause()`.
- Music zones do not support concave `MeshCollider`s.
- Loop points need a range of at least 0.5 s and music does not support pitch.
- A conversation needs free voices in the pool for queued lines.
- There is no integration yet with Timeline, collisions, particles, UI sounds or the `signals` bridge, and no registration in `serviceprovider`.

## Manual checks

Some things tests cannot judge and are worth listening to: a music track with intro plus loop (the jump to the loop should not be noticeable) and one with loop points (the cut should land in the right place).

## Tests

The EditMode and PlayMode tests are in `Tests/`. To run them, add the package to `testables` in the project manifest.
