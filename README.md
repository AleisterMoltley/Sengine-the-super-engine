# Sengine - the super engine

**Character animation and gameplay for Unity 6.** Animate a 75-bone human rig, give dogs and cats independent paw placement, or try the training range with 36 weapon profiles. Eleven playable scenes are included under the [MIT license](LICENSE).

**[Download Sengine v1.23.0 for Unity 6](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-v1.23.0-Unity6.unitypackage)** (`.unitypackage`, 187.8 MiB) · [Release notes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/tag/v1.23.0) · [SHA-256](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-v1.23.0-Unity6.unitypackage.sha256)

**New in v1.23.0** · [Faces and speech timing](#faces-and-speech-timing) · [Watch both models](docs/videos/articulation.mp4) · [Control the jaw and tongue](docs/articulation.md) · [40 hairstyles](docs/salon.md#choosing-hair) · [30 head forms](#head-forms-and-facial-motion)

**30-second overview** · 1080p · 60 fps

https://github.com/user-attachments/assets/8a64e568-836a-4f97-868d-60b299b98d9b

[Quick start](#quick-start) · [Human rigs](#human-rigs) · [Dogs and cats](#dogs-and-cats) · [Weapon motion and inventory](#weapon-motion-and-inventory) · [All scenes](#explore-the-project) · [Tests](#run-the-checks)

## Quick start

Use **Unity 6000.3.21f1** with **Built-in** for all eleven demos. URP and HDRP support covers the ten Axis75 demos only. The assets take about 1.3 GiB before Unity creates its cache.

### Import into your game

1. [Download the complete Unity package](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-v1.23.0-Unity6.unitypackage). If your project already contains `Assets/Axis75*` or `Assets/Wildlife`, back up your changes before importing.
2. In your Unity project choose **Assets → Import Package → Custom Package…** and select the downloaded file. Keep all six folders selected and click **Import**. The modules share scripts, meshes and prefabs. The package leaves your project settings and package manifest intact.
3. **URP or HDRP** — After compilation, choose **Tools → Axis 75 → Materialien an Render Pipeline anpassen**. [Check your pipeline settings](#render-pipelines) first. Skip this step for a fresh Built-in import.
4. For wildlife, open [Wildlife](Assets/Wildlife/Wildlife.unity) and press **Play**. For humans, open [`Assets/Axis75Impact/Demo/TerrainLab.unity`](Assets/Axis75Impact/Demo/TerrainLab.unity) and press **Play**. Select **Female** or **Male** and a course. Turn off **Auto cycle** to replay the same walk, run, fall and recovery.
5. To use a character in your own scene, drag `Axis_Female_Impact` or `Axis_Male_Impact` from [the prefab folder](Assets/Axis75Impact/Prefabs) onto ground with a 3D collider. Follow the [movement example](#walk-on-terrain) to connect your controller. For other modules, start with [dogs and cats](#walk-dogs-and-cats-on-terrain) or [inventory and weapons](#gameplay).

The package includes the C# source, meshes, materials, clips, prefabs, all eleven demo scenes, editor checks and the MIT license. Find the [offline quick start](Assets/Axis75/Sengine-Quickstart.txt) under `Assets/Axis75`. Some demo controls are in German.

### Render pipelines

These pipeline instructions apply to Axis75. The material converter does not configure Wildlife. Start in a project configured for the pipeline you want. Installing Sengine leaves the renderer, quality levels and global volume settings under your control.

| Active pipeline | Setup after import | Tested configuration |
|---|---|---|
| Built-in | Use the supplied Standard materials. | Unity 6000.3.21f1 |
| URP | Assign a Universal Render Pipeline Asset with a Universal Renderer, then run the material command. | URP 17.3.0, Linear, Metal |
| HDRP | Use a High Definition Render Pipeline Asset and Linear color space, then run the material command. | HDRP 17.3.0, Linear, Metal |

Check **Project Settings → Graphics** and the active **Quality** level. A quality override takes precedence. Run **Tools → Axis 75 → Materialien an Render Pipeline anpassen** again after reimporting or switching the active pipeline. Back up local edits first. The [converter](Assets/Axis75/Editor/AxisTools.cs) updates the 47 [listed materials](Assets/Axis75/Editor/SengineMaterials.txt) in place. It preserves their base textures, tints, metallic values, smoothness and emission. Projectile trails use a separate unlit shader. Keep `SengineAnimal.mat` in `Resources` for animals created at runtime without a template.

**HDRP lighting** — Open a supplied demo on its own and press **Play**. The [HDRP component](Assets/Axis75/HD/DemoExposure.cs) sets fixed exposure and directional lighting at runtime for the ten original scene paths. Renamed scenes, additive loads and your own levels use your lighting and exposure settings. The Scene view can look different before Play.

For v1.1.0 we built and launched all ten scenes in separate URP and HDRP macOS players. Both projects passed the [seven regression suites](#run-the-checks). Other graphics APIs, platforms and custom renderers have not been verified.

| URP · macOS player | HDRP · macOS player |
|---|---|
| ![Terrain Lab in URP](docs/images/urp-TerrainLab.png) | ![Terrain Lab in HDRP](docs/images/hdrp-TerrainLab.png) |
| ![Paw Lab in URP](docs/images/urp-PawLab.png) | ![Paw Lab in HDRP](docs/images/hdrp-PawLab.png) |

*Captured during playback in each build. The two players ran independently, so stride timing differs.*

### Open as a standalone project

Clone this repository or extract **Code → Download ZIP**. In Unity Hub choose **Add → Add project from disk**, select the directory containing `Assets`, `Packages` and `ProjectSettings`, then open any [demo scene](#explore-the-project). The checkout already contains all six modules.

## Faces and speech timing

[![Female and male Unity faces turning, speaking, moving the tongue and following an articulography recording](docs/images/articulation.gif)](docs/videos/articulation.mp4)

[Watch on GitHub](docs/videos/articulation.mp4) · [Full size MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-Articulation.mp4) · [Example and measurements](docs/articulation.md) · [Download the test probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-Articulation-Measurements.zip)

| Jump to | In the video |
|---|---|
| 0:00 | Female then male head, with version 1.22 on the left |
| 0:12 | Smile, eye movement and tongue contact with the lower lip |
| 0:21 | Both models speaking from timed cues |
| 0:27.5 | Jaw and tongue at quarter speed, including side views inside the mouth |
| 0:39.5 | Both models following recorded jaw motion at 40% speed |
| 0:51.5 | Worry and amusement in close-up |
| 1:03.5 | Recorded motion, automatic timing and test results |

The female face has a revised cheek and jaw contour, nasal bridge and lip shape. Both profiles have new eyelid, brow, iris and skin detail. The inside of the lips now turns towards the gums so the tongue and incisors are visible through an open mouth.

**Timed dialogue** adjusts each A to its duration and surrounding sounds. Across 87 [PB2007](https://zenodo.org/records/6390598) events the median absolute peak timing error fell from 40 to 30 ms. The tongue retracts as a consonant releases. Both the blade and body move closer to the [BY2014](https://zenodo.org/records/154083) reference for movement speed changes.

**Recorded dialogue** accepts an optional normalized jaw track. With measured jaw opening supplied, 84 of 87 peaks were within 10 ms of the input. [See the two modes, test limitations and setup](docs/articulation.md#choose-a-speech-input).

## Head proportions, hair fit and speech

[![Unity comparison of both heads, tongue and jaw motion and the hairline behind the ear](docs/images/contour.gif)](docs/videos/contour.mp4)

[Watch on GitHub](docs/videos/contour.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.22.0/Sengine-Contour.mp4) · [Setup and test methods](docs/contour.md) · [Measurements and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.22.0/Sengine-Contour-Measurements.zip)

| Jump to | In the video |
|---|---|
| 0:00 | Female and male profiles in 1.21 and 1.22 |
| 0:12 | Both faces smiling, looking around and moving the tongue across the lip |
| 0:21 | Timed speech on both rigs |
| 0:27.5 | Jaw and tongue at quarter speed, male then female, with side views of the animated mesh |
| 0:39.5 | Hair at the ear during a turn, then short hair, wind, a bun and braids |
| 1:03.5 | Motion capture plots and results |

The revised heads have less height and depth, larger ears and a higher hairline. The female profile also changes the eyelids, nose, cheeks, jaw and lips. [See the measured proportions and references](docs/contour.md#head-measurements).

Choose the head form first, then call `groom.SetStyle(...)` to fit the hair. After changing a head, call `groom.Rebuild()`. Across both default heads and 40 styles, zero of 14,400 sampled hairline vertices sat more than 0.5 mm above the scalp. The [ear check](docs/contour.md#hair-fit) also found no penetrations beyond that threshold in 960 samples. Check your own accessories and custom heads.

In 87 [PB2007](https://zenodo.org/records/6390598) A onsets, the mean jaw opening now peaks at 80 ms, matching the recording. The previous peak came at 50 ms. The median absolute error on individual peaks was 40 ms in 1.22. [See the 1.23 results](docs/articulation.md#individual-vowels). Across 221 recordings, the tongue blade and body tracked vertical motion more closely. [Some secondary distance measures still show excessive smoothing](docs/contour.md#cross-checks).

## Face detail and clothing contact

[![Unity comparison with both face profiles, timed speech and hair moving over a padded collar](docs/images/atelier.gif)](docs/videos/atelier.mp4)

[Watch on GitHub](docs/videos/atelier.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.21.0/Sengine-Atelier.mp4) · [Setup and test methods](docs/atelier.md) · [Measurements and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.21.0/Sengine-Atelier-Measurements.zip)

| Jump to | In the video |
|---|---|
| 0:00 | Female and male base faces from front to profile, with 1.20 on the left |
| 0:12 | Both new faces expressing joy and sadness |
| 0:20 | Timed speech and half-speed jaw close-ups |
| 0:34.5 | Long hair over a moving padded jacket, then turns with wind and braids |
| 0:58.5 | Recorded jaw motion against both Unity versions |

**Faces.** The female profile has a smoother cheek-to-jaw transition and revised chin and nose projection. Both rigs have new ear contours, eyelid folds, iris shading and lip textures. All 82 blend shapes keep their indices.

**Speech.** The live jaw reaches 90% of a vowel opening in 42 ms, down from 64 ms. Timed speech follows a separate curve. Across 221 [PB2007](https://zenodo.org/records/6390598) recordings, jaw correlation improved from 0.518 to 0.523. In 1.21 the average A peak came 30 ms early. [See the 1.22 update](docs/contour.md#timing-around-sound-onsets). [See the secondary comparisons and limitations](docs/atelier.md#motion-capture-comparison).

**Clothing.** Enable **Hair Contact** on [OutfitBinding](docs/atelier.md#clothing-setup) to keep draping hair outside a fitted top. Tests on both rigs flagged 1,192 of 1,800 jacket frames in 1.20 and zero in 1.21. The thinner top passed in both versions. Custom outfits and extreme poses need separate checks.

## Portraits and shoulder contact

[![Unity comparison of the female profile, both rigs screaming and speaking, and hair passing over moving shoulders](docs/images/portraits.gif)](docs/videos/portraits.mp4)

[Watch on GitHub](docs/videos/portraits.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.20.0/Sengine-Portraits.mp4) · [Female profile before and after](docs/images/profile-female.jpg) · [Both base heads](docs/images/profile-both.jpg) · [Setup, measurements and references](docs/portraits.md)

The female profile has a softer brow ridge, fuller cheeks, a shallower nose bridge and a shorter, tapered lower face. Both heads have revised eyelids, lashes that follow the blink, and refined ears and mouth contours. **FaceRig → Softness** adjusts the profile independently of the 30 head presets. **Scream Eye Recovery** controls whether the eyes open again during a scream.

| Video time | What changes |
|---|---|
| 0:00 | Female base profile before and after with identical hair and camera |
| 0:06 | Both new faces in motion |
| 0:12 | Two ways to perform a scream |
| 0:20 | Timed speech and slow-motion transitions on both rigs |
| 0:34.5 | Layered hair over moving shoulders, with the old version on the left |
| 0:46.5 | Long hair, a ponytail and braids in wind |
| 0:58.5 | Measurements and scope |

The chest now moves the shoulder collision surface. Across 3,060 tested frames, frames with detected hair penetration fell from 760 to zero. This covers 17 cuts on the two stock rigs. Custom clothing, body proportions and other motions need their own checks. [Download the test results and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.20.0/Sengine-Portraits-Measurements.zip).

## Hair dynamics and facial motion

[![Unity playback showing both faces, lip and tongue articulation, movement of loose hair and a braid](docs/images/salon.gif)](docs/videos/salon.mp4)

[Watch both models on GitHub](docs/videos/salon.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.19.0/Sengine-Salon.mp4) · [20 styles on the male rig](docs/images/salon-male.jpg) · [20 on the female rig](docs/images/salon-female.jpg) · [Setup and test results](docs/salon.md)

| Time | What to look for |
|---|---|
| 0:00 | Anticipation, jaw movement and release in a scream and a shout |
| 0:05.75 | Tongue extension in profile, lateral motion and a lower lip sweep |
| 0:17.5 | Quiet speech with timed mouth shapes |
| 0:24 | All 40 hairstyles in pairs, with head turns and wind |
| 1:24 | Speech motion compared with 221 recordings |

Choose **Style** in **Groom** on a human Base or Impact instance. Click **Frisur mit empfohlenen Einstellungen aufbauen** to load the preset. All 40 styles work on either rig. The four original styles remain available. Try this in a script with references to both components.

```csharp
groom.SetStyle(HairStyle.BeachWaves);
groom.wind = new Vector3(1.2f, 0, 0);
face.dialogue = 1;
face.PlaySpeech(new[] {
    new SpeechCue(0, SpeechShape.MBP),
    new SpeechCue(0.13f, SpeechShape.AA),
    new SpeechCue(0.36f, SpeechShape.Rest)
});
```

In 1.19 the face gained finer brows, skin shading, eyelid contours and mouth detail. Timed playback anticipates the next sound. Lip opening correlation rose from 0.582 to 0.696 on the [speech benchmark](docs/salon.md#speech-comparison). The silent video shows authored acting and speech cues. See the [1.20 shoulder test](docs/portraits.md#shoulder-contact) for the updated solver.

## Head forms and facial motion

[![Male and female human rigs opening the jaw, moving the tongue and speaking quietly in Unity](docs/images/head-forms.gif)](docs/videos/head-forms.mp4)

[Watch the comparison](docs/videos/head-forms.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.18.0/Sengine-Head-Forms.mp4) · [Male profiles](docs/images/head-forms-male.jpg) · [Female profiles](docs/images/head-forms-female.jpg) · [Setup and measurements](docs/head-forms.md)

Select **FaceRig → Head Form** on either human prefab in Play mode. Pick one of 30 profiles or keep Original. Set **Head Weight** for strength. Blend toward **Second Head** with **Head Mix**. Both rigs keep the same gaze, speech and expression controls.

```csharp
face.SetHead(HeadForm.SoftDiamond);
face.PlayExpression(Expression.Scream, 3.5f);
```

In 1.18 the jaw began to slide as it opens for a scream. The tongue bends and narrows as it extends. For quieter speech use **Contentment** with **Dialogue** at 1 and drive **Viseme** from your phoneme track. On the RAVDESS comparison, mean error for six calm facial measurements fell from 1.08 to 0.83 normalized mm. The separate [PB2007 comparison](docs/head-forms.md#speech-articulation) found better agreement for each of four speech movements. Scream timing is authored.

| Time | In the 1.18 video |
|---|---|
| 0:00 | Screaming and calling out |
| 0:06 | Forward and lateral tongue movement, then a lower lip sweep |
| 0:18.5 | Quiet speech |
| 0:25 | Before and after with matching cameras |
| 0:52.5 | All 30 new profiles on both rigs |
| 1:27.5 | Articulography results |

## Human facial performance

[![Both human heads smiling, showing sadness, screaming and extending the tongue in Unity](docs/images/facial-performance.gif)](docs/videos/facial-performance.mp4)

[Watch all 69 settings on both rigs](docs/videos/facial-performance.mp4) · [Full resolution MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.17.0/Sengine-Facial-Performance.mp4) · [Measurement tables and tools](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.17.0/Sengine-Facial-Performance-Measurements.zip) · [Setup and comparison](docs/facial-performance.md)

In Play mode select **FaceRig → Expression** on either human Base or Impact prefab. Try **Joy**, **LowMood**, **Scream** or **TongueOut**. Set intensity and duration, hold a pose, loop it, or blend toward a speaking reaction with **Dialogue**. The 1.17 reel above documents the first 52 channels. The current mesh has 82 blend shapes alongside the eye and jaw bones. You can also [drive it from your own OpenFace recordings](docs/facial-performance.md#bring-a-recorded-performance).

| Time | In the reel |
|---|---|
| 0:07 | Sadness, lowered gaze and sobbing |
| 0:17 | Scream, tongue extension and a lip sweep |
| 0:36 | Affection, fear, anger and other acting cues |
| 1:51 | Independent eyelids, brows and mouth gestures |
| 2:29 | Speaking examples and the tracking comparison |

In 1.17, Dialogue improved six of seven tested expressions. The [updated calm cue](docs/head-forms.md#calm-expression) also improves on the larger reaction. See [measurements and limitations](docs/facial-performance.md#what-was-measured). All ten test suites passed on a fresh Built-in import.

## Breaking, tennis and squirrel climbing

[![Two Unity models doing floorwork and hitting forehands, followed by a squirrel descending a tree](docs/images/motion-lab.gif)](docs/videos/motion-lab.mp4)

[Watch the 59-second comparison](docs/videos/motion-lab.mp4) · [Full resolution MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.16.0/Sengine-Motion-Lab.mp4) · [Measurements and tools](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.16.0/Sengine-Motion-Lab-Measurements.zip) · [Setup and sources](docs/motion-lab.md)

| Time | Try it in Unity |
|---|---|
| 0:00 | **AxisActivity → Breaking** plays a traveling floor rotation. Switch to Helicopter, HandstandKicks or Footwork. Select SupportDrill for the original loop. |
| 0:31 | **AxisActivity → Forehand** offers Drive, Topspin, Slice and Volley. Add AxisGripDemo to see the racket. [Fit a drive to your own recordings](docs/motion-lab.md#fit-an-individual-drive) with the optional Python tool. |
| 0:43 | **WildActor → BeginMotion** places the squirrel on a vertical trunk. Compare the old and new paw positions on ascent and headfirst descent. |

The four CMU sequences cleared the floor in 23,892 sampled poses across both rigs. Individual drives reduced mean elbow error from 13.01° to 9.01° over 75 test swings. The squirrel cleared the cylindrical trunk in 722 poses. Its climb uses a procedural solver informed by animal kinematics. See the [test conditions and limits](docs/motion-lab.md).

## Motion audit and sports grips

[![Two Unity rigs hitting a forehand, followed by close-ups of the thumb and fingers](docs/images/motion-audit.gif)](docs/videos/motion-audit.mp4)

[Watch the 48-second comparison](docs/videos/motion-audit.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.15.0/Sengine-Motion-Audit.mp4) · [Measurement ZIP](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.15.0/Sengine-Motion-Audit-Measurements.zip) · [Audit and references](docs/motion-audit.md)

Try **AxisActivity → Forehand** with **AxisGripDemo**. The hitting arm now loads, lags and drives through the contact region. Set compactForehand before the swing for a shorter return. Attach your own racket to RacketGrip. Cycle now exposes both pedal positions. The update also adjusts golf, steering, the boxing combination, jumping, reaching, high fives, two stunt clips and wildlife foot placement.

Across 142 detected swings the default right elbow error falls from 37.65° to 12.64°. Cycling knee error falls from 32.42° to 5.00° across nine recordings. These are calibration measurements on the same recordings used for tuning. Grip checks measure the rendered mesh against the handle. Many actions, including animal movement, have technical tests only. See the [48 human runs](docs/motion-audit.csv) and [verification script](Tools/MotionAudit/check.py).

## Tango grip and body alignment

[![Male and female Unity rigs dancing the eight-step tango](docs/images/tango-grip.gif)](docs/videos/tango-grip.mp4)

[Watch both roles and the test summary](docs/videos/tango-grip.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.14.0/Sengine-Tango-Grip-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.14.0/Sengine-Tango-Grip-Measurements.zip)

For STG2 imports, the palms turn toward each other before the fingers close. Finger flexion follows hand size and palm rotation. In 24,642 matched closed poses the median gap between the nearest hand vertices fell from **7.77 to 2.73 mm**. The grip scan found zero crossing frames over 44,246 paired poses. Mean error across 14 body landmarks fell from **29.85 to 28.81 mm**. The root, legs and 896 full support intervals matched v1.13.

The public reel shows the included choreography. The measurements use a separate local motion capture import. [Setup, measurements and limits](docs/tango-grip.md) · [Verify the exported data](Tools/check_tango_grip.py)

## Tango wrist and body tracking

[![Stock rigs dancing the original tango](docs/images/tango-reach.gif)](docs/videos/tango-reach.mp4)

[Watch both roles and the results card](docs/videos/tango-reach.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.13.0/Sengine-Tango-Reach-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.13.0/Sengine-Tango-Reach-Measurements.zip)

For STG2 imports, both palms can pivot around the shared grip. On the local VISGRAF test, mean right wrist error fell from 65.08 to 56.52 mm for the male leader and from 37.07 to 34.52 mm for the female follower. Mean error across 14 landmarks fell from 33.18 to 29.85 mm. Sampled leg transforms and all 896 support intervals matched v1.12. The video shows the authored choreography and results from the separate import test. [Setup, measurements and limitations](docs/tango-reach.md)

## Tango support and elbows

[![Both stock rigs in the authored tango](docs/images/tango-support.gif)](docs/videos/tango-support.mp4)

[Watch both roles and the results card](docs/videos/tango-support.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.12.0/Sengine-Tango-Support-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.12.0/Sengine-Tango-Support-Measurements.zip)

For STG2 imports, fitted arm lengths now update the Body mesh binding at the elbow. Heel or forefoot pivots stay fixed during inferred support. Across 896 support intervals on the local VISGRAF test, maximum horizontal pivot drift was below 0.01 mm. Male leader left wrist error fell from 43.53 to 39.94 mm and male follower right wrist error from 88.29 to 73.27 mm. The ground constraints increased overall landmark error slightly. The public clip shows the original choreography. [Integration, results and limits](docs/tango-support.md)

## Tango wrist and toe contacts

[![Both stock rigs in the authored tango](docs/images/tango-wrists.gif)](docs/videos/tango-contact.mp4)

[Watch both role assignments](docs/videos/tango-contact.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.11.0/Sengine-Tango-Contact-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.11.0/Sengine-Tango-Contact-Measurements.zip)

For STG2 imports, the grip now accounts for the dancers’ relative sizes. The leg solver separates close forefeet. On the local VISGRAF test, female wrist error fell from 51.90 to 45.27 mm and mean elbow error across both rigs fell from 70.15 to 51.79 mm. The toe scan found zero crossing poses, down from 210. The public clip shows the original choreography. [Setup, tradeoffs and test coverage](docs/tango-contact.md)

## Tango arm tracking

![Tango in Unity with both stock rigs](docs/images/arms.gif)

[Watch both role assignments](docs/videos/arm-motion.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.10.0/Sengine-Arm-Motion.mp4) · [Measurements](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.10.0/Sengine-Arm-Measurements.zip)

For imported STG2 pairs the leader now follows the recorded shoulders. Both dancers use fitted arm lengths and a shared grip. On the full local VISGRAF recording, the leader's mean error over 14 landmarks fell from 51.28 to 33.63 mm. Across both roles elbow error fell from 115.39 to 70.15 mm and wrist error from 67.19 to 50.89 mm. The public video shows the included original dance. [Setup, per-rig results and contact limits](docs/arms.md)

## Dance alignment

![Both rigs dancing salsa with support markers](docs/images/alignment.gif)

[Watch both role orders in Unity](docs/videos/alignment-motion.mp4) · [Download MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.9.0/Sengine-Alignment-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.9.0/Sengine-Alignment-Measurements.zip)

Salsa now averages 36.47 mm over 14 landmarks, down from 58.31 mm. The stock pair uses shorter spine offsets and revised arm rotations. The same 225 planted heel and forefoot windows retain 0.065 mm mean drift. With **Fit Tango Follower** enabled, imported STG2 shoulder targets drive the second role directly. Hip-relative shoulder error fell from 117.49 to 0.12 mm on the local VISGRAF test. This changes body proportions. The public video shows the included original tango choreography. [Setup, measurements and limitations](docs/alignment.md)

## Salsa footwork and tango

[![Salsa with rings marking the planted foot points](docs/images/salsa-step.gif)](docs/videos/flow-motion.mp4)

**[Watch the 54-second Unity reel](docs/videos/flow-motion.mp4)** · [MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.8.0/Sengine-Flow-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.8.0/Sengine-Flow-Measurements.zip)

Watch both salsa roles at 0:00 and 0:19. Rings mark fixed support points. The authored tango starts at 0:37 with a close-up at 0:45. The video has German captions.

Across 225 inferred stance windows, mean horizontal drift fell from 25.9 mm to 0.065 mm. The second imported tango role follows the captured shoulder tilt closely, while torso proportions still affect absolute shoulder position. See [playback, measurements and limits](docs/flow.md).

## Full partner sequences

[![Handshake with the two roles reversed and a wrist close-up](docs/images/hand-contact.gif)](docs/videos/partner-motion.mp4)

**[Watch the 67-second Unity reel](docs/videos/partner-motion.mp4)** · [MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.7.0/Sengine-Partner-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.7.0/Sengine-Partner-Measurements.zip)

Watch the handshake at 0:00, both full salsa performances at 0:05, the authored tango at 0:43 and the backward fall at 0:59. The video has German captions.

With the two stock rigs, the mesh test found no body triangle crossings across 5,090 handshake and salsa pair frames at 120 Hz. Some foot sliding and gaps remain possible. In a separate local tango import, mean shoulder error fell from 124 to 107 mm. See the [setup, limitations and per-track comparison](docs/partner-checks.md).

## Contact and landing

[![A closer look at the new tango grip](docs/images/tango-contact.gif)](docs/videos/contact-motion.mp4)

**[Watch the 41-second Unity reel](docs/videos/contact-motion.mp4)** · [MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.6.0/Sengine-Contact-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.6.0/Sengine-Contact-Measurements.zip)

Watch the tango at 0:00, the reversed grip close-up at 0:08, handshake at 0:16, salsa at 0:19 and backward fall in slow motion at 0:33. German captions flag mesh crossings in amber. The render check found no body triangle crossings in 386 authored tango samples. Some crossings remain in handshake and salsa.

[Set up the two actors and read the comparison](docs/contacts.md). On a separate local tango import, mean wrist position error fell from 149 to 66 mm. Reconvert local tracks to use the shoulder and wrist targets. The source recordings are excluded.

## Partner motion

[![Two Axis75 characters performing an eight-count tango](docs/images/paired-tango.gif)](docs/videos/body-motion.mp4)

**[Watch the 79-second Unity reel](docs/videos/body-motion.mp4)** · [MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.5.0/Sengine-Body-Motion.mp4) · [Measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.5.0/Sengine-Body-Measurements.zip)

Watch both roles in the authored tango at 0:00, partner interactions at 0:16, breaking and falls at 0:35, acted restrictions at 0:51 and four procedural load demonstrations at 1:03. The video uses German captions.

[Set up the two actors](docs/paired-motion.md) or inspect the [14-landmark comparison](docs/whole-body.csv). The motion capture comparison covers 112,074 actor frames across CMU recordings and a separate local tango import. The second imported role still shows substantial wrist and shoulder errors. The authored tango and procedural restrictions are evaluated separately.

## Grips and motion capture

[![Tennis grip, wheel contact, handshake and breaking on the two Unity rigs](docs/images/performance.gif)](docs/videos/performance.mp4)

**[Watch the 2:08 Unity reel](docs/videos/performance.mp4)** · [Original MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.4.0/Sengine-Performance.mp4) · [Frame-by-frame CSVs](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.4.0/Sengine-Performance-Measurements.zip)

| Start | What to inspect |
|---|---|
| 0:00 | Golf, tennis, steering wheel, motorcycle and bicycle. Each view cuts to both grips in close-up. |
| 0:30 | Handshake with both role assignments |
| 0:35 | Two full salsa takes with swapped roles |
| 1:12 | Modern dance and breaking |
| 1:28 | Partner stumble, backward slip and forward fall |
| 1:43 | Performed limp and abdominal guarding |

Add **AxisGripDemo** with **AxisActivity** to see the equipment guides. Use **AxisPerformance** on its own for the recorded sequences. The lower plots show a selected elbow or knee over time. Gold is the CMU source. The second trace is the indicated Unity actor. [Read the setup and measurement limits](docs/performance.md).

## Human activities

[![Golf swing, jump and restricted shoulder movement on the two Impact rigs](docs/images/activities.gif)](docs/videos/activities.mp4)

**Earlier v1.3.0 footage, before grip calibration.** [Watch all 21 chapters · 1:24](docs/videos/activities.mp4) · [Full MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.3.0/Sengine-Human-Activities.mp4) · [Motion capture measurements](docs/angle-comparison.csv)

Add **AxisActivity** to either human Impact prefab, press Play and choose an action. Enable Loop for repeated movement. [See the setup and limits](docs/human-activities.md) before combining it with a movement controller.

| Start | Four seconds per example |
|---|---|
| 0:00 | Golf, tennis forehand, steering, motorcycle lean, pedalling |
| 0:20 | Jump, underwater kick, airborne pose, head scratch, high five |
| 0:40 | Tango weight shift, breaking support, jab and cross, bow stance, reach, guarded walk |
| 1:04 | Paired comparisons for shoulder reach, grip loss, knee loading, ankle loading and blocked jumping |

Both rigs use the same camera. Amber marks the affected side in the last five chapters. The controls and sports equipment are visual guides. These are isolated movements, with no ball, vehicle, partner or high-impact landing simulation in the reel.

## Wildlife

[![Wildlife highlights from the Unity demo](docs/images/wildlife.gif)](docs/videos/wildlife.mp4)

**[Watch the full reel on GitHub · 2:08](docs/videos/wildlife.mp4)** · [Original MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.2.0/Sengine-Wildlife-Habitat.mp4) · [Still gallery](docs/images/wildlife.jpg)

The reel shows 32 examples with German captions. Use the chapter times below to find each animal.

| Start | Animal | What to watch |
|---|---|---|
| 00:00 | Horse | Grazing, walking up a 24° slope, trotting on uneven ground and left-lead canter |
| 00:16 | Red squirrel | Stairs, a high step, climbing a trunk and descending headfirst |
| 00:32 | Gorilla | Facial motion, uphill knuckle walking and stair descent |
| 00:44 | Olive baboon | Facial motion, steep descent, stair ascent and running over uneven ground |
| 01:00 | Orangutan | Facial motion, stairs and alternating handholds overhead |
| 01:12 | Herring gull | Takeoff, wingbeats and a gliding turn |
| 01:20 | Scarlet macaw | Beak-assisted climbing and feather spread in flight |
| 01:28 | Emperor penguin | Waddling, belly sliding, underwater strokes and porpoising |
| 01:44 | Great white shark | Ascent from depth |
| 01:48 | Minnow | C-shaped escape turn |
| 01:52 | Orca | Diving, spyhopping, breaching and landing on its side |
| 02:04 | Bottlenose dolphin | Porpoising |

### Horse mane close-up

[![Horse in motion with a synchronized close-up of the mane](docs/images/horse.gif)](docs/videos/horse.mp4)

[Watch the synchronized views · 0:16](docs/videos/horse.mp4) · [Original MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.2.0/Sengine-Horse-Mane.mp4)

The mane roots follow the deforming neck mesh. Compare the crest behind the ears with the movement of the free ends as the horse changes gait.

### Try an animal in Unity

Open `Assets/Wildlife/Wildlife.unity` and press **Play**. Pick a species in the top row, then choose an action in the bottom row. **Reset** returns to ordinary locomotion. Try the squirrel on a trunk or the orca at the waterline.

For your own scene, drag a [prefab](Assets/Wildlife/Models) onto a surface with a 3D collider. Set **Environment** to the ground layers. Keep the scale uniform. Check `CanPlay` before calling `BeginMotion`. Each action takes a scene anchor, such as the trunk axis for climbing.

These are procedural prototypes. The water surface is a visual effect. Muscle deformation, fur and feathers use simplified motion. See the [integration guide and anatomical references](Assets/Wildlife/Guide.md) for action anchors and limits.

## Motion studies

Play each demo here or open the [original MP4 files](docs/videos). These studies use the animated Unity meshes and physics data with a separate camera and lighting setup.

### Human rigs

**34 seconds** · A hit interrupts a stride. Watch the character fall on stairs and regain balance, then compare the back and side recoveries with their collision volumes.

https://github.com/user-attachments/assets/2189fd9c-f22a-4bd2-b254-ad839e2000c7

[Terrain setup](#walk-on-terrain) · [Fall and recovery API](#add-a-fall-and-recovery-to-your-game)

### Dogs and cats

**32 seconds** · Follow the paws from takeoff to landing. The last two sequences show a Chihuahua and a miniature cat on compact stairs at normal speed.

https://github.com/user-attachments/assets/215d5c93-d7f2-431a-a8a0-705dad459e71

[Paw placement](#walk-dogs-and-cats-on-terrain) · [Step jumps](#jump-up-and-down-steps) · [Coat contact](#fit-dense-coats-to-the-ground) · [Stair profiles](#test-different-builds-on-stairs) · [Animal recovery](#recover-from-a-fall-on-four-legs)

### Weapon motion and inventory

**29 seconds** · Compare two grip and reload sequences. In the range, follow the magazine count as the player switches weapons and returns to the first one.

https://github.com/user-attachments/assets/bf824262-5531-4e86-8569-7870e213f370

[Range setup and inventory](#gameplay)

## Explore the project

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/motion.jpg">
  <img src="docs/images/motion.gif" width="1080" alt="A person descends stairs, a Pomeranian jumps up a step and a tabby cat changes gait on uneven ground.">
</picture>

| Open this scene | Try this first |
|---|---|
| [Wildlife](Assets/Wildlife/Wildlife.unity) | Choose a species, course and action. Trigger an impact to test recovery. |
| [Terrain lab](Assets/Axis75Impact/Demo/TerrainLab.unity) | Compare uneven ground, uphill, downhill and both stair directions on each human rig. |
| [Paw lab](Assets/Axis75Impact/Demo/PawLab.unity) | Switch between the dog and cat. Watch each animal walk, trot and gallop across all five courses. |
| [Step jump lab](Assets/Axis75Impact/Demo/AnimalJumpLab.unity) | Choose a profile, switch direction and watch three successive landings. Compare full and half speed with the standard or maximum coat. |
| [Animal recovery lab](Assets/Axis75Impact/Demo/AnimalFallLab.unity) | Watch a dog or cat fall from a trot, roll onto its chest and push back to standing. Replay the landing from another angle. |
| [Recovery lab](Assets/Axis75Impact/Demo/RecoveryLab.unity) | Compare the four starting poses on both bodies. |
| [Impact lab](Assets/Axis75Impact/Demo/ImpactLab.unity) | Pick a body zone, then **Reaktion** for a local response or **Ragdoll** for a fall. Once settled, use **Wiederbeleben & aufstehen** to recover from the actual landing pose. |
| [Character studio](Assets/Axis75/Studio/Axis75_Studio.unity) | Change proportions, gaze, facial expression, hair and fur. Switch to **Hund** or **Katze** to inspect quadruped gaits. |
| [Locomotion](Assets/Axis75/Demo/Axis75_Demo.unity) | Choose **Freies Spiel**, focus the Game view, then use WASD, Shift, Space and C. |
| [Weapon animation](Assets/Axis75Motion/Demo/Arsenal.unity) | Inspect hold, aim, fire and reload poses. The project also includes 144 authored Unity weapon clips. |
| [Gameplay range](Assets/Axis75Gameplay/Demo/Range.unity) | Use **Inventar** to switch profiles. Try **Gehen**, **Laufen** and **Hocke** to compare movement, dispersion and reloads. |

### Ground contact and recovery

<picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/recovery.jpg">
  <img src="docs/images/stand-up.gif" width="800" alt="The male rig rolls from its back, plants a hand, comes up to one knee and stands. The collision volumes follow the movement on the right.">
</picture>

*From the back to standing. Compare the mesh on the left with its collision volumes on the right. [Inspect hand and knee contact in a still frame](docs/images/kneel.jpg).*

A hit can briefly redirect a limb while locomotion continues. A full fall transfers the current pose and velocity to 16 rigidbodies linked by 15 constrained joints. Nineteen hit volumes share one health component.

For recovery, the rig reads chest and pelvis orientation relative to the supporting surface. It rolls from the back or side, plants the hands, tucks the legs and transfers weight to the leading foot. The final pose hands control back to animation. The pose previews in Recovery Lab start from controlled positions. Use Impact Lab to test the transition from a freely simulated fall.

[AxisGroundPass](Assets/Axis75Impact/Runtime/AxisGroundPass.cs) checks the skinned mesh after the body, face and hair updates. In terrain mode it samples local heights under the mesh and casts extra rays near discontinuities. It corrects contacting hair strands separately. The default mode retains the single support plane used in existing scenes.

### Terrain study

| Uneven ground | Uphill |
|---|---|
| ![A stride over the crests of the triangle mesh](docs/images/terrain.jpg) | ![A running stride on the inclined track](docs/images/incline.jpg) |
| **Climbing stairs** | **Recovery on stairs** |
| ![One leg in support while the other clears the next step](docs/images/stairs.jpg) | ![Transferring weight from the hands after a stair fall](docs/images/steps-recovery.jpg) |

The study renders the deformed Unity meshes and the same course geometry used by the physics simulation. The slopes have a 23.5% grade (about 13.2°). The stairs use separate box colliders with a 13.7 cm rise and a 42 cm tread. [TerrainTrial](Assets/Axis75Impact/Runtime/TerrainLab.cs) sets the speeds, cadence and trip time. Landing poses vary with the physics timestep.

### Contact during a stair fall

![A human rig supporting its weight across adjacent treads](docs/images/stair-fall.jpg)

In terrain mode the final pass separates a small, damped pelvis adjustment from local corrections to the visible skin. [ContactOffsets](Assets/Axis75/Runtime/ContactOffsets.cs) distributes support across nearby joints in the rendering skeleton. Points still in contact can move out toward a nearby riser or up to the tread. The physical fall follows the original rigidbodies. The corrections use temporary, per-character render data.

For diagnostics, `LastLift` measures common vertical displacement and `LocalCorrection(0)` measures the additional pelvis skin offset, both in metres. The change in their sum is the correction measured by the stair test. The actual pelvis also moves with the fall and the get-up animation. The test allows up to 7.5 mm of correction change per 60 Hz tick during the four stair falls and recoveries.

### Characters

| Dog in a trot | Cat walking |
|---|---|
| ![Dog with a dark saddle and short tan coat in the character studio](docs/images/dog.jpg) | ![Striped cat with a curved tail in the character studio](docs/images/cat.jpg) |

Open **Tools → Axis 75 → Charakterstudio** to combine breed presets, change proportions and save a new prefab. On a human, `BodyProfile` controls height, mass and shape. `FaceRig` handles [expressions, gaze, blinking and speech shapes](docs/facial-performance.md). `Groom` switches hair or coat detail. Rebuild a groom after changing its style or length, outside your frame loop.

<details>
<summary>View the face rig and jump to its implementation</summary>

![Close view of the head, eyes and swept hair](docs/images/face.jpg)

[FaceRig.cs](Assets/Axis75/People/Runtime/FaceRig.cs) · [Groom.cs](Assets/Axis75/People/Runtime/Groom.cs) · [AnimalRig.cs](Assets/Axis75/Animals/Runtime/AnimalRig.cs)

</details>

### Gameplay

![A running player firing at a shielded training drone in the Unity range scene](docs/images/range.jpg)

[GameArsenal.asset](Assets/Axis75Gameplay/GameArsenal.asset) stores the 36 editable profiles. [ArsenalPlayer](Assets/Axis75Gameplay/Runtime/ArsenalPlayer.cs) owns the per-character inventory. A weapon switch preserves the magazine and reserve and cancels an unfinished reload. `SaveInventory()` and `RestoreInventory(json)` integrate with your save system.

The [gameplay video](#weapon-motion-and-inventory) shows the inventory in the lower right. The in-game labels are in German.

The range uses game-tuned projectile values, swept collision checks, shields, direct and area damage and an assisted training target. To use the component in your own scene, assign the catalog, set the teams, and send press and release events through `SetTrigger(true)` and `SetTrigger(false)`. Use `Reload()` and `Equip(id)` for the other actions.

## Walk on terrain

Start with either human **Impact** prefab from [the prefab folder](Assets/Axis75Impact/Prefabs). Use uniform scale, a Y-up world and solid 3D colliders. Include the ground and solid obstacles in **Environment**. Leave **Ground IK** on `AxisRig` off when using **Terrain Contacts** on `AxisImpactRig`. Keep both automatic updates enabled for this example.

Save this as `TerrainWalk.cs` and attach it to the prefab root. Set **Speed** in metres per second. The example owns root translation, so disable other movement scripts on that character.

```csharp
using Axis75.Gameplay;
using UnityEngine;

[RequireComponent(typeof(AxisImpactRig))]
public sealed class TerrainWalk : MonoBehaviour
{
    [Range(0, 4)] public float speed = 1.35f;
    AxisImpactRig actor;

    void Start()
    {
        actor = GetComponent<AxisImpactRig>();
        actor.terrainContacts = true;
        actor.Rig.groundIK = false;
    }

    void Update()
    {
        if (actor.Busy) return;
        var step = transform.forward * (speed * Time.deltaTime);
        var result = actor.AdvanceOnGround(step, Time.deltaTime);
        actor.Rig.speed = result == AxisImpactRig.MoveResult.Clear ? speed : 0f;
    }
}
```

[TerrainFooting](Assets/Axis75Impact/Runtime/TerrainFooting.cs) checks the heel, sides, ball and toe, searches for a supported tread, anchors the stance foot in surface space and predicts the next landing. The ankle follows the local normal. The pelvis adapts to leg reach and the heel rises before toe-off. During recovery the rig checks both footholds and overhead space and adjusts the limbs against local surfaces.

| Control or result | Use |
|---|---|
| `maxStep`, `maxSlope` | Defaults are 0.215 m at master scale and 38°. Step height scales with the character. Recovery uses a stricter slope limit of about 24°. |
| `AdvanceOnGround(delta, dt)` | Pass horizontal world displacement once per tick, including zero when riding a platform. Update the platform first and synchronize colliders before querying manually moved transforms. |
| `GroundState` | Handle `Edge`, `Step`, `Slope` and `Obstacle` in gameplay. The ground driver stops at the last accepted sample. `Busy` defers control during falls, recovery and airborne poses. |
| `strideRate` | Zero follows the procedural gait. For custom samples supply the same cycles per second used to advance the gait phase. |
| `LeftPlanted`, `RightPlanted`, `LastLift` | Inspect stance flags and the last vertical skin correction in metres. Call `ReleaseGround()` after teleporting. |

If your own controller moves the root, skip `AdvanceOnGround` and keep the terrain pose pass. Face the rig along its direction of travel. Use your controller for jumps and free falls. Platform carry applies to supported movement. A loose ragdoll follows Unity physics.

The solver uses vertical probes and an upright clearance capsule. Thin ledges, overhangs, moving stairs, slippery surfaces and extreme body shapes need scene-specific tests. Use readable, four-weight skinned meshes for local corrections. Sharp edges can still compress the skin locally. Unreadable custom skins can require a larger whole-body correction. CPU skinning and additional raycasts have a cost. Profile on target hardware and disable **Mesh Contacts** on distant characters if appropriate.

## Walk dogs and cats on terrain

| Dog climbing stairs | Cat descending stairs |
|---|---|
| ![Dog with front and rear paws on separate treads](docs/images/dog-steps.jpg) | ![Cat lowering its forepaws to the next tread](docs/images/cat-steps.jpg) |

Open [PawLab.unity](Assets/Axis75Impact/Demo/PawLab.unity) and press **Play**. Pick **Dog** or **Cat**, then select a surface. Each six-second trial moves through walk, trot and gallop. Turn off **Auto cycle** to inspect the last pose, or use **Replay** to repeat the run.

To drive the [dog](Assets/Axis75/Studio/Axis_Dog/Axis_Dog.prefab) or [cat](Assets/Axis75/Studio/Axis_Cat/Axis_Cat.prefab) in another scene, add this script as `PawWalk.cs` to the prefab root.

```csharp
using Axis75.Animals;
using UnityEngine;

[RequireComponent(typeof(AnimalRig))]
public sealed class PawWalk : MonoBehaviour
{
    public LayerMask surfaces = 1;

    void Start()
    {
        var rig = GetComponent<AnimalRig>();
        rig.terrain = surfaces;
        rig.terrainIK = true;
        rig.meshContacts = true;
        rig.automatic = true;
        rig.advanceWithGait = true;
        rig.gait = AnimalGait.Walk;
    }
}
```

- **Paw placement** samples the pad, toes and both sides of each paw. Stance anchors use collider space. During a gait change, phase offsets converge while the paw swings. The spine follows the longitudinal grade and cross slope. Reach calculations use the current animal profile.
- **Movement** uses a Y-up world and forward travel along local +Z. Select solid terrain layers and exclude characters. `stepFraction` limits step height as a fraction of withers height. `GroundState` reports a ledge, a high step, a slope limit or an obstruction. Call `ReleaseGround()` after teleporting.
- **Your controller** can own root motion. Leave `advanceWithGait` off and supply the root position or call `AdvanceOnGround(delta, dt)` once per tick. When fully sampling manually, disable `automatic`, call `Sample(gait, phase, dt)` or `Step(dt)`, update the face and coat, then call `FinishPose()`. `PawPlanted(i)` and `Paw(i)` use front left, front right, rear left, rear right order.
- **Mesh contact** requires readable skin and coat meshes. Fur tips compress locally against the surface. Check step height, leg reach and fur clearance for custom breeds. For high risers on static stairs, enable `autoStepJumps` or call `TryJumpStep()` from your own movement controller.

[AnimalTerrain](Assets/Axis75/Animals/Runtime/AnimalTerrain.cs) · [PawGroundPass](Assets/Axis75/Animals/Runtime/PawGroundPass.cs) · [PawLab](Assets/Axis75Impact/Runtime/PawLab.cs)

## Jump up and down steps

| Chihuahua pushing off | Persian cat descending |
|---|---|
| ![A Chihuahua pulling the hind legs up over the step](docs/images/chihuahua-jump.jpg) | ![Persian cat reaching for the lower tread](docs/images/persian-down.jpg) |
| **Compact ascent · 17 cm rise** | **Compact descent · 13.7 cm drop** |
| ![Long-haired Chihuahua landing on a tread 28 cm deep](docs/images/compact-up.jpg) | ![Mini cat jumping down towards a tread 35 cm deep](docs/images/compact-down.jpg) |

The last two chapters of the [animal demo](#dogs-and-cats) show both compact courses at normal speed. Watch the front paws touch down before the hind paws.

Open [AnimalJumpLab](Assets/Axis75Impact/Demo/AnimalJumpLab.unity), press **Play** and switch off **Auto cycle**. Choose a profile and **Up** or **Down**. Each run covers three steps. Use **Replay**, **Rotate L**, **Rotate R**, **Closer** and **Wider** to inspect the front paws and the following hind paws. Switch between 0.5× and 1× speed. The coat button switches between the profile setting and maximum density, volume and requested length.

| Profile | Standard rise × tread | Compact rise × tread |
|---|---|---|
| Chihuahua | 13.7 × 42 cm | 17 × 28 cm |
| Mini cat (synthetic) | 13.7 × 42 cm | 13.7 × 35 cm |
| Zwergspitz | 18.5 × 42 cm | — |
| Perserkatze | 20.5 × 58 cm | — |
| Europäisch Kurzhaar | 19 × 54 cm | — |

The first two profiles support **Compact stairs**. Dimensions are test cases for the supplied rigs. The planner uses the colliders in your scene.

In the `PawWalk` example, `autoStepJumps` defaults to true. The built-in gait driver can start a jump when a rise or drop exceeds `stepFraction * Withers`. It checks the takeoff, the landing area under all four paws, and room along the arc for the torso and head. An unsupported drop, a high wall, a blocked arc or a narrow landing can stop the run. Set `autoStepJumps = false` for games where a player decides when to jump.

If your controller owns movement, set `advanceWithGait = false`, keep `terrainIK` enabled and call this on a jump request.

```csharp
bool RequestStepJump(Axis75.Animals.AnimalRig rig)
{
    if (rig.Busy) return false;
    return rig.TryJumpStep();
}
```

- Let the rig own its transform while `Busy` is true. With `automatic = false`, keep calling `Step(dt)`, then the face, coat and `FinishPose()`. `JumpStarted` fires on acceptance. `Landed` fires once the rig finishes absorbing the impact. `CancelJump()` returns the rig to its takeoff position.
- Read `JumpStage` for Gather, Push, Flight, Land and Recover. `JumpProgress` runs from zero toward one during traversal. `StepRiseMetres` is signed. `Grounded` and all four `PawPlanted(i)` flags are false during flight. The forepaws take weight before the hind paws.
- `maxJumpUp` and `maxJumpDown` scale with height at the withers. The defaults are 1.42 and 1.55 for cats. Dogs apply factors of 0.86 and 0.91 to those limits. Leg reach, headroom and the footprint can reduce the usable range.
- [AnimalJump](Assets/Axis75/Animals/Runtime/AnimalJump.cs) drives a kinematic arc using the vertical component of Unity gravity. Use stationary, solid stairs, a Y-up world and a uniform rig scale. Face the riser directly. The clearance tests sample the route before launch. Moving platforms, obstacles entering the path after takeoff and arbitrary gaps need a separate traversal policy.

## Fit dense coats to the ground

| Samoyed on the descent | Maine Coon getting up |
|---|---|
| ![Long white fur around the Samoyed’s legs on separate treads](docs/images/samoyed-coat.jpg) | ![Maine Coon bracing the front paws with its tail on a higher tread](docs/images/coon-coat.jpg) |

[CoatContact](Assets/Axis75/Animals/Runtime/CoatContact.cs) attaches each generated strip to a triangle of the posed skin. The two sides move together. Each section can bend or compress against the tread or riser, then ease back towards its wind-driven shape. The solver limits added length along the centre of each strip. It works on a private mesh and leaves the shared asset intact.

```csharp
void ApplyDenseCoat(Axis75.Animals.AnimalRig rig)
{
    rig.meshContacts = true;
    var coat = rig.GetComponent<Axis75.Groom>();
    coat.density = 1.5f;
    coat.volume = 1f;
    coat.SetLength(14f);
}
```

Call this once on a customization change. `SetLength` rebuilds the two visible detail levels. The requested 14 cm is capped by body scale and shortened around the face and paws. The supplied legacy studio variants regenerate their guide data on first contact. Use `Groom.Rebuild()` once for older procedural coats you authored yourself. Preserve UV channels 1 and 2 (zero-based) on saved generated meshes. Custom meshes without this data keep the vertex contact path.

For nearby animals, use readable skin and coat meshes with four bone influences. Near detail has the highest CPU and memory cost. Leave `automaticLOD` on for distance switching, or use `SetDetail(1)` for the medium coat and `SetDetail(2)` to hide the coat. Profile the intended number of animals on your target device. The solver handles contact with the environment and does not simulate collisions between individual hairs.

On `PawGroundPass`, inspect `CoatContacts` for the count of constrained ribbon sections in the current pass. `MaxCoatDeflection` reports tip or section movement and `MaxCoatStretch` reports added segment length in metres. A lock can move substantially while keeping its length.

## Test different builds on stairs

| Short legs and a long back | Large paws and a dense coat |
|---|---|
| ![Dachshund descending steps](docs/images/dachshund-down.jpg) | ![Maine Coon on the stair course](docs/images/maine-coon-up.jpg) |

Open [AnimalFallLab](Assets/Axis75Impact/Demo/AnimalFallLab.unity), press **Play**, switch off **Auto cycle** and choose **Dog** or **Cat**. Use **Previous** and **Next** to browse the profiles. The number beside the profile is the height at the withers. Choose **Stairs up** or **Stairs down**. Use **Replay** to repeat the run.

- The standard staircase has 13.7 cm risers and 42 cm treads. **Use lower pet stairs** caps the rise at 32% of the current animal's height. This changes the demo staircase only.
- Each paw checks the centre, outer toes, sides and heel of its footprint. The rig selects a landing at toe-off, delays the toes on ascent and waits until the heel has cleared the edge before lowering the paw on descent. A rapid speed increase can extend the planned swing.
- In your own scene, handle `GroundState` after `AdvanceOnGround`. A step above `stepFraction * Withers` can stop the approach. The recovery demo disables automatic jumps so it can trigger a scheduled fall after 2.2 seconds. Use AnimalJumpLab for step traversal.
- The [profile list](Assets/Axis75Impact/Runtime/AnimalStairProfiles.cs) includes the 24 dog and 16 cat presets and four synthetic stress tests. These are rig parameters, not measurements of real breeds.

| Synthetic profile | Withers | Parameters under test |
|---|---:|---|
| Low long dog | 23 cm | Minimum leg ratio and maximum back length |
| Giant dog | 110 cm | Maximum leg length, body build, paw size and coat setting |
| Mini cat | 14 cm | Minimum height with short legs |
| Long-legged cat | 43 cm | Minimum build with maximum leg and tail length |

## Recover from a fall on four legs

| Dog on a stairway | Cat on uneven ground |
|---|---|
| ![Dog bracing with the front paws on a stair tread](docs/images/dog-recovery.jpg) | ![Cat rolling from its side to place its paws under the chest](docs/images/cat-recovery.jpg) |

Open [AnimalFallLab.unity](Assets/Axis75Impact/Demo/AnimalFallLab.unity) and press **Play**. Pick a species and one of the five courses. Use **Rotate L**, **Rotate R** and **Replay** to inspect the fall, then turn off **Auto cycle** to stay on that course. Physics can produce a different landing each time.

For a game, use either animal prefab with a solid 3D floor collider. Use uniform scale, include the floor in **Terrain**, and enable collisions between the animal and floor layers. Attach the following as `AnimalFallExample.cs` and choose **Test fall** in its component menu during Play.

```csharp
using Axis75.Animals;
using UnityEngine;

[RequireComponent(typeof(AnimalRig))]
public sealed class AnimalFallExample : MonoBehaviour
{
    [ContextMenu("Test fall")]
    public void TestFall()
    {
        if (!Application.isPlaying) return;
        var rig = GetComponent<AnimalRig>();
        if (rig.Busy) return;
        rig.terrainIK = rig.meshContacts = rig.autoGetUp = true;
        rig.gait = AnimalGait.Idle;
        rig.Collapse(transform.right * 0.8f, -transform.forward * 3f);
    }
}
```

- **Fall.** `Collapse(velocityChange, spin)` adds world-space velocity in m/s and angular velocity in rad/s to the current gait. Twenty rigid bodies and nineteen constrained joints drive the trunk, neck, head, legs and tail. The return value reports whether a fall started.
- **Landing.** The pelvis and chest must settle before recovery. The rig estimates the resting side from the local ground normal, looks for four supporting paw targets and checks head and body clearance. Set `autoGetUp` to false for manual control. `TryGetUp()` returns false while the animal is moving too fast or the stance is blocked.
- **Recovery.** The rig blends out of the landing pose, lifts the head, rotates the chest, braces the forelegs and extends the hind legs. Each paw follows a planned arc over the terrain. The cat uses a faster push. `restDelay` sets the pause before automatic recovery and `riseSpeed` scales the movement.
- **Integration.** Observe `Fell`, `StartedRising` and `StoodUp`. Stop writing to the root while `Busy` is true or add your controller to `pauseOnFall`. During a fall, follow `Joint(0)` and `Joint(3)` with the camera. The gameplay root moves to the new stance when recovery begins. `CancelFall()` releases physics and resets the pose for a respawn. Manual drivers must keep calling `Step(dt)` and `FinishPose()`.
- **Limits.** Physics drives the fall. The stand-up is procedural and assumes the selected footholds remain available during the rise. The reference courses use fixed surfaces, a 23.5% grade and 13.7 cm steps with 42 cm treads. Check contact and joint motion again for unusual proportions, moving terrain or larger drops.

[AnimalRagdoll](Assets/Axis75/Animals/Runtime/AnimalRagdoll.cs) · [AnimalRise](Assets/Axis75/Animals/Runtime/AnimalRise.cs) · [Trial controller](Assets/Axis75Impact/Runtime/AnimalFallTrial.cs)

## Add a fall and recovery to your game

1. Drag [Axis_Female_Impact](Assets/Axis75Impact/Prefabs/Axis_Female_Impact.prefab) or [Axis_Male_Impact](Assets/Axis75Impact/Prefabs/Axis_Male_Impact.prefab) into a scene. Add a solid 3D floor collider. Use uniform scale and make sure the floor layer is in **Environment**.
2. Attach the following script as `RecoveryExample.cs` to that prefab instance. While playing, open its component menu and choose **Test fall**.
3. Keep your movement code from writing to the root while `Busy` is true. Add third-party motion controllers to **Pause On Fall**. Use `StartedRising` and `StoodUp` to drive UI or gameplay events.

```csharp
using Axis75.Gameplay;
using UnityEngine;

[RequireComponent(typeof(AxisImpactRig))]
public sealed class RecoveryExample : MonoBehaviour
{
    [ContextMenu("Test fall")]
    public void TestFall()
    {
        if (!Application.isPlaying) return;
        var body = GetComponent<AxisImpactRig>();
        if (body.Busy) return;

        body.autoGetUp = true;
        body.Collapse(BodyZone.Pelvis, transform.right, 0.8f);
    }
}
```

Automatic recovery waits for the body to settle and checks for standing room. Characters at zero health stay down. When your game explicitly grants a revive, call `TryGetUp(revive: true)`. A false result means the transition could not start. If you drive the simulation manually, turn off `automatic`, sample the rig, call `AxisImpactRig.Sample(dt)`, update body, face and hair and call `FinishPose()` last.

## Run the checks

**Human hair and faces** — Under **Tools → Sengine** run **Check human hair**, **Check hair at shoulders**, **Check hair against clothing** and **Check human faces**. The two Impact rigs cover 80 hair and rig combinations, 3,060 shoulder frames, 3,600 clothing frames and 4,278 head and expression combinations. All thirteen suites passed after importing the full 1.23 package into a clean Unity 6000.3.21f1 Built-in project on macOS. See the [test scope](docs/articulation.md#verification) and [measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-Articulation-Measurements.zip).

**Wildlife** — In a disposable project, run Unity with `-batchmode -nographics -quit -executeMethod Sengine.Wildlife.ImportWild.Test`. Look for `RESULT 84 incomplete=0`. The suite covers eight land animals across ten courses each and four underwater cases. Completion checks do not measure anatomical accuracy. [Download the test data](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.2.0/Sengine-Wildlife-Checks.zip) or [inspect the generation and capture sources](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.2.0/Sengine-Wildlife-Sources.zip).

**Axis75**

Set `UNITY` to your editor executable and run this command from the project root with the project closed in the editor.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.RecoveryChecks.Run -logFile -
```

Look for **SENGINE PASS**. [The check](Assets/Axis75Impact/Editor/RecoveryChecks.cs) opens the shipped scenes, detects missing scripts, checks the weapon catalog and samples skinned vertices through all eight recovery sequences.

Run the terrain suite in a separate editor process.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.TerrainChecks.Run -logFile -
```

Look for **TERRAIN PASS**. [TerrainChecks](Assets/Axis75Impact/Editor/TerrainChecks.cs) exercises ten walk–run–fall–recovery trials with 60 Hz animation and 120 Hz ragdoll physics. It samples skinned geometry every sixth tick, on every stair fall and recovery tick, and on return to standing. It compares skin vertices against the course height. Additional cases cover edges, curbs, excessive steps, cross slopes, steep slopes, low ceilings, platform translation and rotation, and release of foot locks while airborne.

Run the quadruped checks in a separate editor process.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.PawChecks.Run -logFile -
```

Look for **PAWS PASS**. [PawChecks](Assets/Axis75Impact/Editor/PawChecks.cs) exercises both animals on all five courses at three gaits. It checks planted paw movement, skin and coat clearance, transitions through the three gaits, moving and rotating supports, and ledge detection.

Run the animal fall checks in a separate editor process.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.AnimalFallChecks.Run -logFile -
```

Look for **ANIMAL FALL PASS**. [AnimalFallChecks](Assets/Axis75Impact/Editor/AnimalFallChecks.cs) runs ten scenarios at both 50 and 120 physics steps per second. It checks joint connections, recovery events, hip movement, sampled skin and fur clearance, and the final four paw contacts. It also checks a blocked ceiling, manual recovery, cancellation and cleanup.

Run the stair profile suite in its own editor process.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.BreedStairChecks.Run -logFile -
```

Look for **BREED STAIRS PASS**. [BreedStairChecks](Assets/Axis75Impact/Editor/BreedStairChecks.cs) runs all 44 profiles in both directions. With automatic jumps disabled, the Chihuahua and Mini cat stop before the standard riser and repeat both directions at 6.08 cm and 4.48 cm respectively. These four additional runs bring the total to 92. The suite measures planted paw drift, swing height changes, tail continuity at the transition out of physics and return to a four-paw stance. It samples skin and coat vertices every 16 frames, at the handoff and in the final stance. Check custom meshes, diagonal approaches and moving stairs separately.

[Download the 92 recorded trials](docs/stair-results.csv). This run used 60 Hz animation, 120 Hz physics and the medium coat detail setting. The drift column measures consecutive stance frames. The last three columns report shared bone adjustment, the remaining local mesh correction and the tail tip movement at handoff as a fraction of withers height. The vertex column measures residual skin correction. The separate coat test below measures strand deformation. Physics results can differ between machines.

### Step jumps and coat contact

Run each check in its own editor process.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.JumpChecks.Run -logFile -

"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.CoatChecks.Run -logFile -
```

**JUMPS PASS** covers 102 landings. [JumpChecks](Assets/Axis75Impact/Editor/JumpChecks.cs) exercises five profiles in both directions at 30, 60 and 120 Hz, plus four compact stair runs at 60 Hz with maximum coat settings. It checks gravity during flight, paw release, front-first landing, head correction, mesh clearance, rejected paths and cancellation. The standard runs sample meshes at 10 Hz and at the finish. The compact runs sample every frame. [Download the jump measurements](docs/step-jumps.csv).

**COAT PASS** covers a Persian cat, Maine Coon, Samoyed and the synthetic giant dog at both visible detail levels. [CoatChecks](Assets/Axis75Impact/Editor/CoatChecks.cs) compares the rendered coat with a second skinning of the undeformed coat using the same pose and wind. It samples every eighth frame and the final standing pose during a stair fall and recovery. The suite also switches the saved dog and cat variants.

[Compare the coat measurements](docs/coat-contact.csv). The previous revision (`3071c13`) recorded 9,041 segment samples with more than 1 mm of added length in 8,740,250 measurements. The updated solver recorded zero in 13,468,522 measurements. The difference in sample count comes from the added sections in long coats. These numbers measure added centreline length on the tested poses. Total fur movement is a separate quantity.

## License

[MIT](LICENSE) covers the Sengine source and original assets in this repository. Unity is installed separately and has its own license.
