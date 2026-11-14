# Acceleration-Coupled Audio Panning

Couples a soundscape to self-motion in VR. As a rig moves along a spline, the soundscape's
left/right gain is **ducked in proportion to the rig's forward and lateral acceleration**,
driven through **Wwise** RTPCs:

- **Forward** (speeding-up) acceleration ducks **both** channels. (Not used in validation experiment)
- **Sideways** acceleration ducks the **same-side** channel (under the `Inertia` condition).

It is intended as an **audio-based cybersickness-mitigation** technique for VR locomotion research.

- **`WwiseController`** — reads a mover's velocity/acceleration each frame and drives the
  `Soundscape_L_Gain` / `Soundscape_R_Gain` RTPCs (0–100, 100 = at rest); posts and stops the
  soundscape events.
- **`SpeedControlledSplineMoverTangential`** — moves and orients a transform along a spline, with a
  linear speed ramp over the session and a per-position speed-shaping curve.

## Requirements

- Unity **6000.0** or newer
- Universal Render Pipeline **17.x** (`com.unity.render-pipelines.universal`) — dependency
- Splines **2.7.x** (`com.unity.splines`) — dependency

### Manual prerequisites (cannot be resolved by UPM)

- **Wwise** (Audiokinetic Unity integration) must be installed in the project. The runtime code
  calls `AkSoundEngine` and references the `AK.Wwise.Unity.API` assembly, so **the package will not
  compile without Wwise present.** Your Wwise project / SoundBanks must provide:
  - **RTPCs:** `Soundscape_L_Gain`, `Soundscape_R_Gain` — map each to the corresponding
    left/right soundscape bus (or voice) gain.
  - **Events:** `Play_Birds`, `Play_Birds2`, `Play_Birds3`, `Play_Birds4`, `Play_Insects`,
    `Play_Cicadas`, `Play_CicadasHigh`, `Play_CicadasLow`, `Play_Wind`.
- **For the Demo sample only:**
  - **XR Interaction Toolkit 3.0.7** + its **Starter Assets** sample (the scene uses the XR Origin
    rig from it): *Package Manager > XR Interaction Toolkit > Samples > Starter Assets > Import*.
  - **TextMesh Pro** essentials: *Window > TextMeshPro > Import TMP Essential Resources*.
  - **Cinemachine 3.x** (`com.unity.cinemachine`, tested with 3.1.6): the scene's camera uses
    `CinemachineBrain` and the spline uses `CinemachineSplineSmoother`.
  - The project must use **URP** (a Universal Render Pipeline asset assigned in *Graphics* and
    *Quality* settings); the demo materials and Shader Graph are URP-only.

## Installation

**Package Manager > + > Install package from git URL…**

```
https://github.com/<your-username>/acceleration-coupled-audio-panning.git
```

or **Install package from disk…** and select this package's `package.json`.

## Usage

1. Add **`SpeedControlledSplineMoverTangential`** to the transform you want to move (e.g. your XR
   rig), assign a `SplineContainer`, and set the min/max speed, session duration and shaping curve.
2. Add **`WwiseController`** (anywhere in the scene) and assign the mover in its inspector. On Play
   it posts the soundscape; every frame the mover is moving it ducks `Soundscape_L/R_Gain` from the
   acceleration. Set **Condition** to `Inertia` for lateral ducking, or `Base` for no ducking.
3. Make sure a Wwise SoundBank with the events/RTPCs above is loaded (`AkInitializer` + `AkBank`),
   and that the soundscape emitter GameObjects exist with an `AkGameObj`. `WwiseController` posts
   each event on a GameObject found by name (`Wwise_Birds`, `Wwise_Wind`, …).
4. Call `mover.StartMovement()` to begin the run (`StopMovement()` / `ResetMovement()` to control it).

## Demo

**Package Manager > Acceleration-Coupled Audio Panning > Samples > Import "Demo"**, then
open the imported `SampleScene` and press **Play**. The rig rides the spline and the soundscape
ducks with acceleration. `DemoDriver` starts the movement automatically — it stands in for the
experiment's session controllers, which are not part of this package.

**Notes on the sample**
- The demo's `WwiseController` is set to the **`Inertia`** condition, so lateral acceleration ducks
  the soundscape out of the box. Switch it to `Base` to compare against no ducking.
- The scene uses the standard Wwise Unity integration components (`AkInitializer`, `AkBank`,
  `AkAmbient`, `AkGameObj`, `AkAudioListener`). The event and bank references they need ship with the
  sample under `WwiseReferences/`, so the `AkAmbient` emitters load each event's auto-defined
  SoundBank without a connected Wwise project.
- The bundled SoundBanks are built for **Android (Quest)**. To use them, copy the sample's
  `StreamingAssets/Audio` folder into your project's `Assets/StreamingAssets/` (Unity only treats the
  top-level `Assets/StreamingAssets` folder as streaming assets). In the Windows/Mac **Editor** the demo
  is **silent** until you generate desktop banks from a Wwise project exposing the events/RTPCs above.
- **Terrain layers are not included**: the `GROUND` terrain references three `.terrainlayer` assets that
  are not part of the sample, so it renders with URP's default untextured terrain look. Assign your
  own layers under *Terrain > Paint Texture > Edit Terrain Layers* if you want a textured ground.
- **Baked lightmaps are not included** (to keep the download small). Re-bake with
  *Window > Rendering > Lighting > Generate Lighting* for baked GI.
- Demo **textures are down-res'd to 1K** for size.

## License

MIT — see [LICENSE.md](LICENSE.md).
