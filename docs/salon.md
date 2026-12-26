# Hair dynamics and facial motion

[Watch the 90-second Unity capture](videos/salon.mp4) · [Measurements and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.19.0/Sengine-Salon-Measurements.zip)

Use a human Base or Impact prefab. The video places the male and female rigs side by side, with the original head profiles. The camera moves independently of the head. Hair reacts to the head motion and a varying wind. Faces and hair were baked from the animated Unity renderers for capture. The shirts are a presentation material on the body mesh.

## Choosing hair

Select a human instance in a scene or open a prefab in Prefab Mode. In **Groom**, set **Style** and use **Frisur mit empfohlenen Einstellungen aufbauen**. This applies length, volume, flexibility and parting. Use **Haare oder Fell neu aufbauen** after changing length, seed, density, color or volume. Change wind and flexibility during playback. Set length to zero to hide the hair. In the studio scene use the arrows to cycle the new styles.

The columns list the two sets in video order. All 40 values of `HairStyle` below work on both rigs. Existing serialized values for Straight, Wavy, Curly and SweptBack retain their indices.

| Start | Male showcase | Female showcase |
|---|---|---|
| 0:24 | `BuzzCut` | `Pixie` |
| 0:27 | `CrewCut` | `SidePixie` |
| 0:30 | `CaesarCrop` | `Bixie` |
| 0:33 | `TexturedCrop` | `FrenchBob` |
| 0:36 | `IvyLeague` | `BluntBob` |
| 0:39 | `SidePartFade` | `AngledBob` |
| 0:42 | `Quiff` | `LongBob` |
| 0:45 | `Pompadour` | `Shag` |
| 0:48 | `SlickUndercut` | `WolfCut` |
| 0:51 | `FauxHawk` | `LongLayers` |
| 0:54 | `SpikedTop` | `BeachWaves` |
| 0:57 | `Curtains` | `Ringlets` |
| 1:00 | `CurlyFade` | `RoundAfro` |
| 1:03 | `HighTop` | `HighPony` |
| 1:06 | `ShortCoils` | `LowPony` |
| 1:09 | `Mullet` | `TwinTails` |
| 1:12 | `SurferFlow` | `CrownBun` |
| 1:15 | `ManBun` | `DoubleBuns` |
| 1:18 | `TopKnot` | `LongBraid` |
| 1:21 | `BraidedRows` | `TwinBraids` |

[Male gallery](images/salon-male.jpg) · [Female gallery](images/salon-female.jpg)

```csharp
using Axis75;
using UnityEngine;

public sealed class Portrait : MonoBehaviour
{
    void Start()
    {
        var hair = GetComponent<Groom>();
        hair.SetStyle(HairStyle.LongBraid);
        hair.wind = new Vector3(1.5f, 0, 0);
        hair.flexibility = 0.7f;

        var face = GetComponent<FaceRig>();
        face.dialogue = 1;
        face.PlayExpression(Expression.Contentment, 1.5f, 0.6f);
        face.PlaySpeech(new[] {
            new SpeechCue(0, SpeechShape.Rest),
            new SpeechCue(0.15f, SpeechShape.MBP),
            new SpeechCue(0.25f, SpeechShape.AA),
            new SpeechCue(0.48f, SpeechShape.MBP),
            new SpeechCue(0.57f, SpeechShape.AA),
            new SpeechCue(0.82f, SpeechShape.Rest)
        });
    }
}
```

Add this script to the same object as Groom and FaceRig. Call `SetStyle` once on selection. It generates two meshes, a texture and a material. Rebuilding each frame is expensive. For frequently used looks, build in the editor and save the mesh as a variant using **Aktuelles Mesh als Variante merken**. `UseVariant(index)` reuses saved assets on the matching source mesh.

## Motion and cost

Each style uses 1–23 guide chains with six nodes each. The root follows the head. World-space inertia, gravity, wind and a restoring force move the remaining five points. The solver projects segment lengths back to their rest values and uses ellipsoids around the head, neck and upper torso. Hair renderer helpers live outside the 75-joint body hierarchy. A large teleport or a frame longer than 120 ms resets the chains. With simulation disabled, the hairstyle follows the head rigidly.

Automatic LOD uses camera distance. To manage detail yourself set `automaticLOD = false` and call `SetDetail(0)` for close shots, `SetDetail(1)` for a lighter mesh with dynamics or `SetDetail(2)` for the lighter mesh with dynamics paused. At the tested prefab density the new cuts range from 19,249 to 99,271 vertices up close and 2,917 to 11,917 at medium distance. Profile your target device, especially with several characters in view.

There is no strand-to-strand, hand, garment or prop collision solver. Guide lengths constrain centerlines. Thick locks may cross, and individual tips can pass through shoulders or custom head shapes. Close cuts can look similar in profile. The meshes use grouped, shaded locks. Long hair and tight curls remain stylized.

The cut silhouettes and construction were informed by the [Republic of Barbers cut guide](https://www.republicofbarbers.com.au/blogs/news/mens-haircut-types-guide), [Luxe Digital style guide](https://luxe.digital/style/women-hairstyles/), [SOUL on layering](https://www.soulhavenco.com/journal/layered-haircuts/), [braided updos](https://www.hair.com/braided-updo-hairstyles.html) and [coily hair](https://www.hair.com/4c-hair.html). For simulation principles see [Sánchez-Banderas et al.](https://hecbarcab.github.io/uploads/papers/sanchez2015real.pdf) and [TressFX](https://github.com/GPUOpen-Effects/TressFX/blob/master/src/Shaders/TressFXSimulation.hlsl). Sengine implements its own C# solver.

## Face controls

The shared head contains 41,496 vertices and 82 blend shapes. The new skin map adds color around the cheeks, nose and eyes. Eyebrow hairs follow the existing expression controls. Eye contours, nose, cheeks, ear rims, teeth and tongue have revised geometry. The [30 head forms](head-forms.md) remain available alongside Original.

- For a scream, reset Dialogue to 0, call `face.StopSpeech()` and then `face.PlayExpression(Expression.Scream, 3.5f)`. The breath, opening, cheek effort and release overlap. Jaw movement includes a small lateral shift. The timing is authored. The [fluoroscopy reference](https://pmc.ncbi.nlm.nih.gov/articles/PMC7860955/) measures voluntary opening, so it only informs the range of motion.
- Use `TongueOut`, `TongueLeft`, `TongueRight` and `LipLick` to see the revised curl and tip path. Motion directions are relative to the character. The corners follow the lower lip sweep.
- Use `PlaySpeech` with a strictly increasing array of seconds ending with `Rest`. Keep the array unchanged until playback ends. The default clock advances with FaceRig. Call `SeekSpeech(audioSource.time)` from Update each frame for external synchronization. `StopSpeech()` returns control to `viseme`. With `automatic` disabled, call `Step(deltaTime)` after updating controls. The engine consumes caller-provided timing. It does not transcribe audio.
- For real-time speech without future timings, drive `viseme` directly. The timed path can move the lips before a sound begins and blends a faster onset into the slower jaw and tongue motion. See [JALI](https://dgp.toronto.edu/`elf/JALISIG16.pdf), [speech animation timing](https://pubmed.ncbi.nlm.nih.gov/15868833/) and [oromotor tracking with blend shapes](https://link.springer.com/article/10.1007/s12553-026-01053-2).

## Speech comparison

We evaluated the two rigs with [PB2007](https://zenodo.org/records/6390598), French electromagnetic articulography at 100 Hz. The same ten mouth-shape labels drive all paths. The scheduled path knows each next boundary. The split uses 888 recordings for calibration and 221 for comparison, with zero-based recording indices congruent to 4 modulo 5 in the comparison set. This set was inspected during development. Correlations use all 26,418 time points including pauses, with a neutral expression and Dialogue at 1. Both rigs round to the same values below.

| Pearson r | 1.18 live | 1.19 live | 1.19 timed |
|---|---:|---:|---:|
| Lower incisor height | 0.481 | 0.494 | 0.517 |
| Tongue blade height | 0.629 | 0.630 | 0.661 |
| Tongue body height | 0.554 | 0.558 | 0.574 |
| Lip separation | 0.582 | 0.583 | 0.696 |

Correlation measures timing and variation. It can remain high despite incorrect travel distances. These are within-corpus comparisons. Both models share one facial topology. The video uses an original, silent demonstration sequence.

We separately examined all 672 [BY2014](https://zenodo.org/records/154083) motion tracks. For jaw, tongue tip, tongue dorsum and lower lip we measured 3D distance to the upper lip. We used corresponding rig proxies from the 221 PB2007 playbacks. After Gaussian smoothing at a two-sample standard deviation we divided the RMS second difference by the RMS first difference and took the median over recordings. This compares how abruptly the signals change across different material. Sensor noise, speaker identity, marker placement and phonemes affect the result.

| Median ratio | Jaw | Front of tongue | Tongue body | Lips |
|---|---:|---:|---:|---:|
| BY2014 | 0.299 | 0.244 | 0.256 | 0.272 |
| 1.18 live | 0.276 | 0.273 | 0.273 | 0.307 |
| 1.19 timed | 0.209 | 0.191 | 0.208 | 0.242 |

The timed signal is smoother than the reference on all four channels. The old live path is closer on three of them. The new path still softens some rapid consonants.

We repeated the [RAVDESS facial tracking comparison](https://zenodo.org/records/3255102) with performers 13–24 and 101 phases of Contentment at Dialogue 1. Mean absolute error across the six expression features remained at 0.834 normalized mm on both rigs. This comparison excludes tongue motion and phoneme timing. The [previous method](head-forms.md) normalizes eye spacing to 64 mm.

## Mouth geometry and validation

On the original unscaled heads, the distance from the upper central incisor gum line proxy to the extended tongue tip fell from 39.13 to 35.66 mm. The lateral maxima rose from 48.21 to 48.28 mm. [Van Dijk et al.](https://ris.utwente.nl/ws/portalfiles/portal/233043514/VanDijk2015new.pdf) reported 36.1 mm forward and 49.0 and 48.6 mm laterally. The sample and marker placement differ from the rig. The lower lip sweep had a median nearest blade gap of 0.59 and 0.61 mm versus 0.53 and 0.55 mm before. A tiny gap remains. At peak scream the lower incisors descended 32.18 mm and retracted 7.62 mm. The lips opened about 46 mm.

After a clean import of the complete package into Unity 6000.3.21f1 Built-in, all eleven suites passed. Use **Tools → Sengine → Check human faces** and **Check human hair** in a disposable project. The face suite checks 4,278 head and expression combinations at representative phases, plus transitions, speech controls and additional poses. The hair suite checks 40 cuts on each rig with one rotating choice of head form per cut. Each runs 90 frames of head rotation and wind. It checks root drift, length error, mesh validity, switching detail, teleport resets, legacy hair and zero length. Root drift and segment error stayed below 0.001 mm in the tested setup. These are numerical checks. They do not measure perceived realism or prove collision-free rendering.

A separate mouth probe sampled six actions at 101 phases each, 13 live speech settings at 20 samples each and the demonstrated 6.5-second speech sequence at 651 points. Of the 1,517 samples per rig, none contained a tongue vertex inside a convex hull of any of the 20 teeth. Surface crossings between vertices or samples remain possible. Extreme mixes, different audio timing and custom heads need their own checks. This release's validation used Built-in on macOS.

The measurements archive includes source credits, aggregate statistics and reproduction tools. No third-party recordings, audio, hairstyle photos or reference code are included in the Unity package.
