# Facial detail and speech timing in 1.23

[Watch both Unity models](videos/articulation.mp4) · [Full size MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-Articulation.mp4) · [Download measurements and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.23.0/Sengine-Articulation-Measurements.zip)

The opening shots show the same poses under the same lighting. Version 1.22 is on the left. From 0:27.5 the lower panels project the actual animated tongue surface, incisor hulls and lip edges from the side. From 0:39.5 the white line shows the recorded jaw input at 40% speed. The final plots compare the automatic animation with recorded motion. The video is silent and has German captions.

## Updating the face

Update the face mesh and palette together. Both profiles use the existing 42,644 vertices, 82 blend shapes, channel order and eye pivots. Check custom face paint or UV overlays on the eyelids, brows and lips. The [head and hair controls](contour.md#updating-a-character) still apply.

The female profile changes the cheek pads, jaw angle, chin, nasal bridge and lip volume. Both faces have a revised inner eye corner, eyelid folds, lashes, iris, brow shading, nostrils, philtrum and skin color variation. The inner lip lining bends toward the gums, allowing a clearer view of the incisors and tongue. At the stock scales the female lip span is 48.4 mm and the male span is 53.0 mm. See the [previous head measurements and reference populations](contour.md#head-measurements). These are stylized meshes. The motion tests measure timing and deformation.

## Choose a speech input

Use a human Base or Impact prefab with `FaceRig` and the `Axis75` namespace. Set Dialogue to 1 for the tested conversational range. Cues specify **onsets in seconds**. Times must increase and the last cue must be Rest. Keep input arrays unchanged until playback ends.

```csharp
var face = GetComponent<FaceRig>();
face.dialogue = 1f;
var line = new[] {
    new SpeechCue(0f, SpeechShape.Rest),
    new SpeechCue(.12f, SpeechShape.L),
    new SpeechCue(.19f, SpeechShape.AA),
    new SpeechCue(.31f, SpeechShape.MBP),
    new SpeechCue(.39f, SpeechShape.AA),
    new SpeechCue(.70f, SpeechShape.Rest)
};
face.PlaySpeech(line);
```

**From cues alone.** The jaw starts preparing for AA before its onset. A second movement varies with vowel duration and the preceding and following sounds. Long holds keep a plateau. The tongue blade and body move independently of the jaw. L, T/D/N and S have a short retraction as contact releases. A live single shape has no lookahead, so it uses a faster attack for consonants. Supply distinct `TDN`, `KG` and `R` labels if available.

**With measured jaw opening.** Replace the last call with `face.PlaySpeech(line, samples, 100f)` for a 100 Hz recording. Supply a float array covering the line from time zero to the final cue, at least two samples. Convert motion to the rig's opening range first. Zero is closed and one gives the full 22-degree speech rotation. For the example above, a 100 Hz track needs at least 70 samples. The last sample holds until the end cue if necessary. The track eases out over 75 ms.

The interpolator uses slope-limited cubic segments. Tangents vanish at local extrema so subframe interpolation cannot invent a larger opening. During lip closure the jaw can retain a small gap within the available compression of the lips. The measured track controls the jaw. The tongue and lip targets still come from the sound cues. An expression or gameplay control that forces a wider opening can override the speech motion.

**External clock.** Call `face.SeekSpeech(audioSource.time)` before the face update on each frame and `face.StopSpeech()` when playback ends. With automatic updates disabled, call `face.Step(dt)` after seeking. The rig takes supplied timing. It does not transcribe audio.

## Individual vowels

[PB2007](https://zenodo.org/records/6390598) provides French electromagnetic articulography and synchronized labels at 100 Hz. The [same split and cue groups](salon.md#speech-comparison) use 888 calibration recordings and 221 comparison recordings with 26,418 time points. The comparison set was also inspected while tuning. Results describe this development benchmark. Both default rigs use Dialogue 1 with a neutral expression. The probe evaluates skin weights, blend shapes and bone poses, then cross-checks against a baked Unity mesh every 607 frames. Tongue regions approximate the sensor positions.

**The two input modes answer different questions.** The automatic run uses labels alone. In the replay run the recorded lower incisor height is part of the input, so it tests fidelity to an available recording. For this speaker we used `Clamp(0.40 * (9.56 - LT_z), 0, 0.78)` in the source coordinate system. Recalibrate the rest position and gain for other performers. The video replays items 1084 and 1089. It shows the two modes in separate scenes.

The primary event window runs from 120 ms before to 200 ms after each AA onset, excluding recording boundaries. The group includes oral and nasal A. We compare the first maximum of jaw opening in each window at 10 ms resolution. A neighboring sound can dominate a short vowel's window.

| Absolute timing error across 87 A openings | 1.22 cues | 1.23 cues | 1.23 with recorded jaw |
|---|---:|---:|---:|
| Median | 40 ms | 30 ms | 0 ms |
| Mean | 51.72 ms | 45.75 ms | 1.49 ms |
| Within 10 ms | 18 | 23 | 84 |
| Over 50 ms | 30 | 22 | 1 |

**Checking only the labeled vowel** removes neighboring peaks. The mean shifts from 42.30 to 37.01 ms and the median stays at 30 ms. For the 29 vowels shorter than 160 ms, mean error falls from 19.66 to 18.28 ms but median error rises from 10 to 20 ms. For the 58 longer vowels it falls from 40 to 30 ms. The recorded path averages 0.92 ms inside the label. An average can be smaller than one sample interval when many errors are zero.

**Average curves** preserve timing without time warping. Each mean curve has its own minimum and maximum scaled to zero and one. The automatic AA curve reaches 90% at 50 ms and its maximum at 80 ms, matching the recording. The replay curve reaches its maximum at 70 ms. Individual peak timing and average curve shape can move in different directions.

| Signal | Events | Peak recorded / 1.22 / 1.23 cues | Individual mean absolute error | Mean curve absolute error |
|---|---:|---|---:|---:|
| AA jaw opening | 87 | 80 / 80 / 80 ms | 51.72 → 45.75 ms | 0.0411 → 0.0431 |
| L blade height | 38 | 20 / 30 / 20 ms | 48.42 → 39.21 ms | 0.1148 → 0.1353 |
| EE body height | 67 | 50 / 40 / 40 ms | 66.72 → 65.22 ms | 0.1189 → 0.1293 |
| Jaw opening near M/B/P | 74 | −40 / −60 / −50 ms | 94.86 → 92.57 ms | 0.2677 → 0.2443 |

## Tongue dynamics

The [BY2014 recordings](https://zenodo.org/records/154083) provide a second comparison of movement dynamics. We measured 3D distances to the moving upper lip over 672 usable utterances and compared them with the same distances in our 221 PB2007 replays from cues. These are different utterances. Each signal is Gaussian-smoothed with sigma of two samples. We divide the root mean square of second differences by that of first differences and take the median across utterances. Higher values indicate relatively faster changes. This statistic is sensitive to filtering and marker placement and cannot establish contact force, travel distance or exact trajectory agreement.

| Distance to upper lip, mean of both rig statistics | 1.22 | 1.23 | BY2014 |
|---|---:|---:|---:|
| Tongue blade | 0.178 | 0.240 | 0.244 |
| Tongue body | 0.220 | 0.250 | 0.256 |
| Lower incisor | 0.234 | 0.229 | 0.299 |
| Lower lip | 0.265 | 0.264 | 0.272 |

On the separate **vertical** PB2007 metric the blade moved from 0.205 to 0.198 against 0.190. The body moved from 0.175 to 0.180 against 0.174. The tongue therefore still differs by axis and recording. [Speech rate and jaw gestures](https://www.sciencedirect.com/science/article/abs/pii/S0167639321000856) and [articulatory coordination](https://pmc.ncbi.nlm.nih.gov/articles/PMC12173160/) give background on the timing problem.

### Complete recording correlations

Pearson correlation uses all ten-group PB2007 times, including pauses. The jaw correlation drops slightly. The three other signals improve.

| Vertical motion or gap | Male 1.22 | Male 1.23 | Female 1.22 | Female 1.23 |
|---|---:|---:|---:|---:|
| Lower incisor | 0.5307 | 0.5297 | 0.5307 | 0.5297 |
| Tongue blade | 0.7172 | 0.7184 | 0.7172 | 0.7184 |
| Tongue body | 0.5934 | 0.5959 | 0.5934 | 0.5959 |
| Lip opening | 0.6974 | 0.6994 | 0.6979 | 0.6997 |

With the 13-group mapping, jaw correlation improved from 0.506 to 0.515, blade from 0.762 to 0.765 and body from 0.668 to 0.672. See `timing.csv` for both mappings. The [RAVDESS](https://zenodo.org/records/3255102) six-feature calm-expression error over 101 phases on performers 13–24 changed from 0.8365 to 0.8337 normalized mm. This check compares expressions without speech alignment.

## Verification

Thirteen editor suites passed after a clean import of the complete package in Unity 6000.3.21f1 Built-in on macOS. Tests cover 4,278 head and expression combinations, recorded sample values, seeking, interpolation bounds, invalid tracks, lip closure and cue-dependent peak timing. The mouth probe saw zero tongue vertices inside the convex hulls of 20 teeth in 1,517 sampled poses per rig. The sampled gap between the blade and lower lip during a lick fell from 0.66 to 0.40 mm on the male rig and 0.22 to 0.18 mm on the female rig. The sweep itself is shorter. This nearest-vertex estimate can miss crossings between samples.

The [hair fit test](contour.md#hair-fit) also passed the 0.5 mm threshold for both default profiles and all 40 styles. Shoulder and garment tests checked 3,060 and 3,600 frames. These checks cover the sampled rigs, motions and outfits.

### Credits

The charts and jaw replays adapt [PB2007 by Badin and colleagues](https://zenodo.org/records/6390598) and the movement comparison adapts [BY2014 by Bocquelet and colleagues](https://zenodo.org/records/154083) under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The video and animated preview are shared under the same license. The RAVDESS comparison table is [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). The Unity package contains the MIT engine and authored assets. The separate ZIP includes the probes, credits and derived measurements. Source recordings and subject traces are excluded from both downloads.
