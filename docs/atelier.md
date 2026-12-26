# Face detail, speech timing and hair contact with clothing

[Watch both Unity models](videos/atelier.mp4) · [Full resolution video](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.21.0/Sengine-Atelier.mp4) · [Measurements and reproduction scripts](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.21.0/Sengine-Atelier-Measurements.zip)

The video has German captions and no audio. The comparison shots put 1.20 on the left and 1.21 on the right, with the same camera, poses and clothing. Shots of the two new rigs together label each model separately.

| Start | What to look for |
|---|---|
| 0:00 | Female base profile, from the front through the side view |
| 0:06 | Male base profile under the same lighting |
| 0:12 | Joy, gaze shifts and sadness |
| 0:20 | Both rigs playing a timed line |
| 0:26.5 | Male jaw and lips at half speed |
| 0:30.5 | Female jaw and lips at half speed |
| 0:34.5 | Waves and longer locks over the same moving jacket |
| 0:46.5 | Turns with wind, a ponytail and braids |
| 0:58.5 | Average lower incisor motion around the recorded sound boundaries |
| 1:05.5 | Results and comparison scope |

## Using the faces

Select an Axis human Base or Impact prefab. The female and male defaults use opposite ends of **FaceRig → Softness**. Blend with **Head Form**, **Second Head** and **Head Mix**. Both share the same face layout of 42,644 vertices and 82 blend shapes. The original facial channel order, eye pivots, jaw bone and lip indices are preserved. Recheck custom UV overlays at the lips. The new palette and face mesh belong together.

The female profile redistributes cheek volume towards the lower orbit, softens the transition into the jaw and changes the chin and nose projection. Both faces have a cupped outer ear, a folded inner rim, eyelid folds, a shaded inner corner, a darker iris rim, finer brows and a separate upper and lower lip texture with a softer border. These are authored surfaces. The same profile control works on either body. References include [adult facial shape variation](https://pmc.ncbi.nlm.nih.gov/articles/PMC9529307/), [ETH Zürich on eye capture](https://cgl.ethz.ch/publications/papers/paperPas14a.php) and [animatable eyelids](https://doi.org/10.1145/3680528.3687583). The models remain stylized. The capture comparisons measure movement, not likeness.

## Speech controls

For live input set `face.dialogue = 1`, `face.voice = 1` and change `face.viseme` as the player speaks. Stop any active timed line first. In automatic mode FaceRig advances once per frame. The opening, ordinary return and lip closure use separate exponential responses. A step from rest to AA and then to MBP gave the following joint response on both rigs. These are control timings measured with 1 ms simulation steps. The visible response also depends on frame rate.

| Jaw rotation | 1.20 | 1.21 |
|---|---:|---:|
| Reach 90% of the AA plateau | 64 ms | 42 ms |
| Return to 10% during MBP | 64 ms | 29 ms |
| AA plateau after 250 ms | 8.64° | 8.65° |

For prerecorded dialogue use `PlaySpeech` once and `SeekSpeech` with the audio clock each frame. Supply your own ordered times and finish with Rest.

```csharp
face.dialogue = 1f;
face.PlaySpeech(new[] {
    new SpeechCue(0f, SpeechShape.Rest),
    new SpeechCue(.12f, SpeechShape.MBP),
    new SpeechCue(.19f, SpeechShape.AA),
    new SpeechCue(.28f, SpeechShape.TDN),
    new SpeechCue(.36f, SpeechShape.Rest)
});
```

On the timed path a short AA, OH or IH gets extra excursion. The jaw prepares separately from the lips and tongue. A separate closure window keeps the lips together during short bilabials. The peak and acceleration are distinct issues. Speeding every transition up made brief movements less like the measured jaw trajectory. See [speech movement variability at different rates](https://pmc.ncbi.nlm.nih.gov/articles/PMC6469995/).

## Motion capture comparison

The [PB2007 articulatory recordings](https://zenodo.org/records/6390598) supply sound labels and measured movements. We used the [same ten-label mapping and split](salon.md#speech-comparison) with 888 calibration recordings and 221 comparison recordings at 100 Hz, 26,418 comparison samples. This is a development benchmark reused during tuning. Both stock rigs replayed the same boundaries at Dialogue 1 with a neutral expression. We sampled positions from the actual mesh weights, blend shapes and bone transforms and checked them against a Unity mesh bake every 607 samples. There was no fitted time shift. Correlations use all comparison samples and are rounded to four decimals below.

| Pearson correlation | 1.20 male | 1.21 male | 1.20 female | 1.21 female |
|---|---:|---:|---:|---:|
| Lower incisor | 0.5176 | 0.5230 | 0.5176 | 0.5230 |
| Tongue blade | 0.6964 | 0.7005 | 0.6964 | 0.7005 |
| Tongue body | 0.5766 | 0.5775 | 0.5766 | 0.5775 |
| Lip opening | 0.6968 | 0.6970 | 0.6972 | 0.6974 |

We measured vertical movement at a lower incisor independently of the upper lip. Within each recording we smoothed the signal with a Gaussian of two samples and divided the RMS second difference by the RMS first difference. We excluded stationary traces from this ratio and took the median. On both rigs the jaw ratio moved from **0.267 to 0.189** against **0.186** in the recordings. That measures changes in speed. Overall correlation is still moderate.

The two plots show the mean downward displacement from 120 ms before to 200 ms after each complete label onset, averaged across both rigs. Each mean curve spans its own minimum to maximum. The plotted values show relative timing and shape only. The A group includes the nasal vowel in the mapping. The 87 A onsets peaked at 30 ms in 1.20, 50 ms in 1.21 and 80 ms in the recordings. For 74 M, B and P onsets, closure still comes early. The mean absolute curve error on this zero-to-one scale changed from 0.097 to 0.078 for A and from 0.312 to 0.267 for MBP.

**Other checks show mixed results.** We also compared distance to a moving upper lip with 672 [BY2014](https://zenodo.org/records/154083) recordings of different utterances. Using the same ratio, jaw distance is still about 0.235 against 0.299. The tongue blade and body distances are smoother and further from this secondary reference. The blade moved from 0.213 to 0.189 against 0.244, and the body from 0.238 to 0.221 against 0.256. The lip distance moved from 0.262 to 0.267 against 0.272. Values here average the two rigs. The six-feature [RAVDESS](https://zenodo.org/records/3255102) calm-expression error rose slightly from 0.8360 to 0.8365 normalized mm over 101 phases on performers 13–24. This compares expressions without speech alignment. The mouth probe recorded no tongue vertex inside a tooth convex hull across 1,517 sampled poses per rig.

## Clothing setup

1. Use a skinned top authored for the same rest skeleton. Add `OutfitBinding` and assign **Wearer** to BodyProfile and **Outfit** to its SkinnedMeshRenderer.
2. Keep **Bind On Start** and **Hair Contact** enabled. When equipping at runtime, assign both references and call `Bind()`. Check its return value. Use `Sync()` before `Groom.Step(dt)` if you drive the pose yourself. The default component order already does this.
3. Start with **Hair Padding** at zero. Increase it in rig metres only for extra space around the surface. Disable **Hair Contact** for shoes, trousers and other unrelated layers. Rebind after changing a mesh's topology in place.
4. Test with the actual movement and body settings you ship. The two test garments are generated inside the editor check. They are fixtures, not wardrobe assets.

The solver samples visible bound layers when a human style has draping guides. It uses a baked mesh per participating layer and a shared 17 × 20 rear depth grid in chest space. Only indexed vertices contribute. Guide segments turn around their parent to preserve length. Extra CPU skinning costs scale with the number and density of garments. For dense meshes, profile your scene. This is a rear contact approximation for the neck, shoulders and back. Front strands, hoods, hats, loose cloth, arbitrary obstacles and hair-to-hair contact need separate handling.

## Verification

Run **Tools → Sengine → Check hair against clothing**. It tests a knit top and padded jacket with a rolled edge on both Impact rigs, ten cuts each and 90 poses per cut. Each pose combines head turns, arm motion and wind at a 60 Hz simulation step. A separate test rasterizes the posed garment triangles at 2 mm in rig space, from 1.14 to 1.61 m in height. A frame fails if any sampled hair vertex lies more than 0.5 mm inside the front-to-back envelope at the nearest grid point. A gap between surfaces can be counted as filled, and the test can miss intersections between samples.

| Garment | Frames | Frames flagged in 1.20 | Frames flagged in 1.21 |
|---|---:|---:|---:|
| Knit, both rigs | 1,800 | 0 | 0 |
| Padded jacket, female | 900 | 583 | 0 |
| Padded jacket, male | 900 | 609 | 0 |

The new clothing check sampled 55,535,351 vertices. The original bare shoulder check also passed all 3,060 frames. The 13 editor suites ran after a fresh package import into Unity 6000.3.21f1 Built-in on macOS. Facial checks include 4,278 head and expression combinations across both rigs. Other render pipelines and operating systems were outside this run. The measurement archive contains source credits and licenses for the comparison data. No participant tracks or recordings are bundled with the Unity package.
