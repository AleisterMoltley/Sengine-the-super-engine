# Head proportions, hair fit and speech in 1.22

[Watch both Unity models](videos/contour.mp4) · [Full size MP4](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.22.0/Sengine-Contour.mp4) · [Measurement tables and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.22.0/Sengine-Contour-Measurements.zip)

The video compares the two releases with the same lighting, hairstyles and animation inputs. In the slow segments the lower panels project the animated tongue, incisors and lip rims from the side. The incisor outlines are hulls. These panels show Unity geometry. The measured motion appears in the plots at 1:03.5. The video is silent with German captions.

## Updating a character

Import the complete package. Keep the face, palette and generated hair assets together. Both profiles use 42,644 face vertices and 82 blend shapes with the existing channel order. The new crown, temples and ears change the fit of custom helmets, glasses and saved hairstyles. Check their offsets after importing.

1. Choose a Base or Impact character. On **FaceRig**, set **Softness**, the head form and any mixing with a second head.
2. On **Groom**, choose a [hairstyle](salon.md#choosing-hair) and rebuild it. Update custom saved meshes as well. The supplied near and mid hair meshes have been rebuilt.
3. At runtime, set the shape before the hairstyle. Changing head parameters after this step requires `groom.Rebuild()`. Run it once when customization ends. It reads the neutral identity mesh and allocates geometry. Avoid rebuilding every frame.
4. To play a timed line use increasing seconds, leave the array unchanged and finish with `Rest`. For an external audio clock use `face.SeekSpeech(audioSource.time)` before the face update, then call `face.StopSpeech()`. The caller supplies phoneme timing. The live single-shape input has no knowledge of the next sound.

```csharp
// On a human prefab with Axis75 imported, after initialization
var face = GetComponent<FaceRig>();
var groom = GetComponent<Groom>();
face.SetHead(HeadForm.SoftDiamond, 0.6f);
groom.SetStyle(HairStyle.LongBraid);
face.dialogue = 1f;
face.PlaySpeech(new[] {
    new SpeechCue(0f, SpeechShape.Rest),
    new SpeechCue(0.20f, SpeechShape.L),
    new SpeechCue(0.29f, SpeechShape.AA),
    new SpeechCue(0.44f, SpeechShape.TDN),
    new SpeechCue(0.51f, SpeechShape.EE),
    new SpeechCue(0.73f, SpeechShape.Rest)
});
```

## Head measurements

Both heads have a lower crown, less depth at the back and a longer outer ear. The female profile also changes the cheeks, jaw taper, eyelids, brow, nose and lip contour. The profiles are artistic choices and share the same controls. [3D facial shape research](https://pmc.ncbi.nlm.nih.gov/articles/PMC9529307/) documents variation within populations. The averages provide scale checks while the head controls allow individual variation.

The table shows millimetres at the stock prefab scales with a neutral expression. Each pair of values runs from 1.21 to 1.22. The last column gives published means for women and men respectively.

| Dimension | Female | Male | Reference |
|---|---:|---:|---:|
| Chin to crown | 226.0 → 213.2 | 249.0 → 237.0 | 213.1 / 224.7 |
| Maximum head width, excluding ears | 146.8 → 146.8 | 158.1 → 158.1 | 148.0 / 154.6 |
| Forehead to back of head | 196.5 → 183.4 | 212.4 → 198.4 | 185.6 / 191.8 |
| Cheek span | 137.2 → 134.5 | 147.7 → 144.8 | 135.0 / 143.5 |
| Lip span | 46.8 → 47.7 | 53.0 → 53.0 | 48.0 / 51.1 |
| Outer ear height | 51.3 → 58.7 | 55.2 → 63.2 | 59.7 / 63.1 |

- [Dutch head dimensions, Appendix 1](https://pure.tue.nl/ws/portalfiles/portal/46870687/380597-1.pdf#page=30) reports 89 women and 150 men, mean age about 60. The male head remains 12.3 mm taller than this mean, within the reported 18.4 mm standard deviation. Our depth starts at the brow region on ring 104. The study measured greatest head length.
- [NIOSH survey, Table 4-8](https://www.nationalacademies.org/read/11815/chapter/6) supplies face breadth and mouth width. Mesh ring 72 and the lip edge approximate those landmarks. [External ear measurements](https://pubmed.ncbi.nlm.nih.gov/16418881/) supply the young adult ear heights.
- The vertical gap from the middle of the eyebrows to the central hair mesh edge grew from 32.4 to 47.1 mm on the female profile and 37.6 to 51.5 mm on the male profile. [A study of female hairlines](https://pubmed.ncbi.nlm.nih.gov/19397668/) reported 55 mm from mid-eyebrow to the frontal midpoint. A projected height omits depth and scalp curvature. The archive also gives the inner-brow measurement.

## Hair fit

The builder samples the neutral skull after applying softness and the active identity channels. The hairline dips at the temples and rises over the ear. Long strands have room to move over the outside of the ear. Expression and speech weights are excluded from the scalp fit. The fit assumes a readable Sengine head with its original ring order. Unsupported heads can fall back to an approximate surface.

| Check on both default heads and all 40 salon styles | 1.21 | 1.22 |
|---|---:|---:|
| Hairline vertices more than 0.5 mm above the scalp, out of 14,400 | 12,387 | 0 |
| Hair vertices more than 0.5 mm inside the ear hull across 960 pose and detail samples | 9,515 | 0 |

Distances here use unscaled rig millimetres. Each style contributes 120 unique near and 60 mid rim samples per rig. A separate Python probe interpolates skull radius over angle and height and compares each rim vertex with that surface. The rim may sit just inside the skin to hide the seam. The test only measures the cap boundary. Raised locks, fringe and volume are intentional.

For each cut and rig we simulated 36 steps of head tilt, rotation and wind at 60 Hz. We sampled every third step, six per detail level, transformed posed hair into head space and mirrored both sides onto one symmetric outer ear. The convex hull of 1,202 ear vertices bridges the folds. Counts include repeated vertices across frames. The check cannot exclude triangle intersections between samples, every custom mesh, every pose or all combinations of head forms.

## Motion capture comparison

[PB2007](https://zenodo.org/records/6390598) provides French speech with electromagnetic articulography and synchronized labels. We reused the [existing split and ten cue groups](salon.md#speech-comparison) of 888 calibration and 221 comparison recordings at 100 Hz, with 26,418 comparison samples. This is a development benchmark used during tuning. Both Impact rigs replayed identical timings at Dialogue 1 with neutral expression. We sampled the lower incisors, blade and body of the tongue and lip gap using skin weights, blend shapes and bone poses. The sampler checks against a baked Unity mesh every 607 frames. Tongue regions approximate sensor locations.

The lower jaw now has a separate opening curve for AA. The tongue blade, body and retraction each have their own timing. The blade can lift briefly while the body prepares the next vowel. [Speech motor coordination research](https://pmc.ncbi.nlm.nih.gov/articles/PMC5992088/) provides context for using overlapping movements.

| Pearson correlation with recorded motion | Male 1.21 | Male 1.22 | Female 1.21 | Female 1.22 |
|---|---:|---:|---:|---:|
| Lower incisor | 0.5230 | 0.5307 | 0.5230 | 0.5307 |
| Tongue blade | 0.7005 | 0.7172 | 0.7005 | 0.7172 |
| Tongue body | 0.5775 | 0.5934 | 0.5775 | 0.5934 |
| Lip opening | 0.6970 | 0.6974 | 0.6974 | 0.6979 |

A second replay retained T/D/N, K/G and R as distinct groups within the original S group. With these 13 cues, correlations changed from 0.481 to 0.506 for the jaw, 0.718 to 0.762 for the blade and 0.640 to 0.668 for the tongue body. Lip correlation stayed near 0.696. Compare versions within each mapping.

### Timing around sound onsets

For each label we average from 120 ms before to 200 ms after onset, excluding windows that cross a recording boundary. We average both rigs, scale each mean curve to its own range and compare without shifting time. Error is the mean absolute difference between normalized curves. The plots measure timing and shape. They cannot establish agreement in millimetres.

| Group and signal | Events | Peak in capture | Peak in 1.21 | Peak in 1.22 | Mean curve error, 1.21 → 1.22 |
|---|---:|---:|---:|---:|---:|
| AA including nasal A, jaw opening | 87 | 80 ms | 50 ms | 80 ms | 0.0784 → 0.0411 |
| L, blade height | 38 | 20 ms | 10 ms | 30 ms | 0.1875 → 0.1148 |
| EE, tongue body height | 67 | 50 ms | 50 ms | 40 ms | 0.1806 → 0.1189 |
| M/B/P, jaw opening around closure | 74 | −40 ms | −60 ms | −60 ms | 0.2667 → 0.2677 |

AA reaches 90% of the average opening at 50 ms, matching the recording at 10 ms resolution. In 1.21 it reached this point at 30 ms. The median absolute timing error of **individual** AA peaks is still 40 ms. A window may include a stronger adjacent sound. The median individual error for L dropped from 30 to 25 ms. The EE mean peak moved one sample early. The M/B/P opening curve remains early and its error increased slightly. See `events.csv` for per-group peak statistics.

### Cross-checks

After Gaussian smoothing with a two-sample standard deviation, we divided the root mean square (RMS) of second differences by the RMS of first differences and took the median over utterances. For vertical tongue movement the blade ratio moved from 0.243 to 0.205 against 0.190 in PB2007 and the body from 0.262 to 0.175 against 0.174. The jaw moved from 0.189 to 0.180 against 0.186.

The separate [BY2014](https://zenodo.org/records/154083) comparison uses 672 different utterances and 3D distances to the moving upper lip. On this measure motion is still too smooth. The blade ratio fell from 0.189 to 0.178 against 0.244, and the body from 0.221 to 0.220 against 0.256. Jaw distance was 0.234 against 0.299. The [RAVDESS](https://zenodo.org/records/3255102) calm-expression check on performers 13–24 stayed near 0.837 normalized mm of absolute error across six features. It has no phoneme alignment. Neither secondary comparison validates an entire conversation.

## Verification

Thirteen suites passed after importing the full 1.22.0 package into a clean Unity 6000.3.21f1 Built-in project on macOS. The human checks covered 4,278 head and expression combinations, 40 styles on each rig while cycling through the head forms, 3,060 shoulder frames and 3,600 clothing frames. The mouth probe found no tongue vertex inside any of 20 tooth hulls in 1,517 sampled poses per rig. The meshes remain stylized. Check custom clothes, heads and dialogue under production lighting.

Credits and terms for the comparison data are included in the measurement ZIP. PB2007 and BY2014 comparison data use CC BY-SA 4.0. The RAVDESS comparison uses CC BY-NC-SA 4.0. The MIT package contains the engine and authored assets. The recordings are distributed separately by their respective publishers.
