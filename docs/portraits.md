# Portraits, speech and shoulder contact

[Unity video](videos/portraits.mp4) · [Before and after](images/profile-female.jpg) · [Both faces with matching hair](images/profile-both.jpg) · [Measurements and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.20.0/Sengine-Portraits-Measurements.zip)

## Using the controls

On a human Base or Impact instance, select **FaceRig**. Set **Softness** from 0 to 1. The male and female prefabs start at opposite ends of this continuous range. The existing **Head Form**, **Head Weight** and **Head Mix** controls still work. In the example below, `face` is the instance's FaceRig.

```csharp
face.SetHead(HeadForm.Original);
face.softness = 1f;
face.StopSpeech();
face.dialogue = 0f;
face.screamEyeRecovery = 0f;
face.PlayExpression(Expression.Scream, 4f);
```

Set `screamEyeRecovery` to 1 to reopen the eyes after the initial contraction. Intermediate values work on either model. Use the instance methods `PlayExpression` or `SampleExpression`. The static `EvaluateExpression` returns the base pose. For a quiet line, set Dialogue to 1, use Contentment and supply increasing `SpeechCue` times with a final Rest. [Timed speech and the hairstyle catalog](salon.md) include a complete example.

The side-by-side video is silent. It uses Unity mesh bakes, original timing for the spoken example, and a shirt material applied for the presentation. The before and after shots use the same camera, rig motion, cut, wind and lighting. The cut geometry itself changed for layered hair.

## Head geometry

![Previous and revised female face at three views](images/profile-female.jpg)

The new profile distributes the shape change over the brow ridge, forehead, nasal bridge, cheek pads, jaw angle and chin. Lip fullness tapers toward the oral seam. The upper lashes follow the eyelid through half and full closure. The shared mesh now has 42,644 vertices and 82 blend shapes. Existing blend-shape indices are unchanged. The new eyelash geometry was appended. Recheck custom masks that assume the previous total vertex count.

| Mesh measurement in the female profile | 1.19 | 1.20 |
|---|---:|---:|
| Lower face width at the sampled jaw row | 100.25 mm | 96.02 mm |
| Width at the sampled cheek row | 131.72 mm | 134.33 mm |
| Chin reference height above the rig origin | 1561.69 mm | 1567.26 mm |
| Nose reference depth along the forward axis | 112.16 mm | 108.45 mm |

These distances describe fixed vertices in the unscaled rig. The dimensions are design choices. The regional changes draw on [Bannister et al. on adult 3D facial shape](https://pmc.ncbi.nlm.nih.gov/articles/PMC9529307/) and [frontal bone morphometry](https://pubmed.ncbi.nlm.nih.gov/26921984/). Population averages vary and individual faces overlap. The forehead and brow have separate contours to preserve that flexibility.

## Scream capture

We used markerless 2D landmark tracking on filmed performances. The quantitative reference is [Tima Miroshnichenko's scream performance](https://www.pexels.com/video/mad-woman-screaming-8724305/), frames 172–272 inclusive at 25 fps, starting at 6.88 seconds. All 101 frames in this interval were tracked. A [sustained scream](https://www.pexels.com/video/a-woman-screaming-8724361/) and [a man shouting](https://www.pexels.com/video/a-close-up-of-a-man-shouting-8724359/) informed the two eye behaviors. The male clip had tracking gaps during the turn. It was excluded from the error calculation. There is no synchronized marker-based 3D capture of the jaw joint in these clips.

For each reference frame, Apple Vision estimated inner and outer lips, both eyes and brows. We removed image roll using the eye centers, normalized their distance to 64 mm and smoothed each feature with a five-frame median filter followed by a Gaussian filter with a two-frame standard deviation. The Unity probe measured the matching changes on the baked face in local coordinates at 101 evenly spaced phases. We subtracted the initial pose in each sequence. No time warping or best-frame selection was applied.

| Mean absolute change error, normalized mm | 1.19 | 1.20 |
|---|---:|---:|
| Inner lip opening | 4.74 | 2.32 |
| Mouth width | 15.41 | 3.93 |
| Mean eye opening | 3.85 | 0.46 |
| Mean brow height | 3.41 | 1.15 |
| Equal-weight mean over features and rigs | 6.85 | 1.96 |

We used the same clip to tune and evaluate the default scream. The result measures fit to this take. Foreshortening, occluded eyelids, landmark definitions and automatic tracking affect the estimate. Mouth width still has the largest error. The optional eye recovery is an authored variation.

## Speech

Timed playback gives the fast component of each sound a shorter transition and different weights for jaw, tongue and lips. Rounded vowels lower the front of the tongue as it retracts. A 60 ms bilabial surrounded by open vowels is included in the editor test.

The [PB2007](https://zenodo.org/records/6390598) development comparison uses 26,418 samples in 221 French recordings at 100 Hz, with 888 other recordings used in calibration. Both versions use the same ordered sound boundaries, ten mapped labels and a neutral expression at Dialogue 1. The earlier [method and split](salon.md#speech-comparison) are unchanged.

| Movement | 1.19 Pearson r | 1.20 Pearson r |
|---|---:|---:|
| Jaw | 0.517 | 0.518 |
| Front of tongue | 0.661 | 0.696 |
| Tongue body | 0.574 | 0.577 |
| Lip separation | 0.696 | 0.697 |

A second check compares how quickly motion changes with 672 [BY2014](https://zenodo.org/records/154083) recordings. Each signal is a 3D distance to the upper lip. After Gaussian smoothing at two samples, the metric is the ratio of RMS second differences to RMS first differences, taking the median across recordings. Higher values indicate sharper changes. These are different utterances from the playback set. Noise, speaker and marker placement also affect this statistic.

| Median ratio | BY2014 | 1.19 | 1.20 male | 1.20 female |
|---|---:|---:|---:|---:|
| Jaw | 0.299 | 0.209 | 0.235 | 0.235 |
| Tongue blade | 0.244 | 0.191 | 0.211 | 0.214 |
| Tongue body | 0.256 | 0.208 | 0.238 | 0.237 |
| Lips | 0.272 | 0.242 | 0.263 | 0.262 |

All four signals are closer to the reference median. Jaw transitions in particular remain smoother. The separate [RAVDESS calm-expression comparison](https://zenodo.org/records/3255102) moved slightly in the other direction, from 0.834 to 0.836 normalized mm. This comparison uses six expression features across 101 phases on performers 13–24 and excludes phoneme timing. The mouth probe recorded no tongue vertex inside a tooth hull at any of the 1,517 sampled poses per rig. Thin intersections between samples are still possible.

## Shoulder contact

The moving upper chest defines the collision frame. Hair above the neck follows the head closely. Longer locks progressively follow the torso. Each constrained link moves along an arc about its parent to keep its length while clearing the shoulder surface. Skin weights account for the actual length of each layer. The Shag and Wolf Cut have less extreme variation in the length of the ends.

Choose **Tools → Sengine → Check hair at shoulders** in a disposable Unity project, or run `-executeMethod Sengine.Editor.ShoulderChecks.Run` in batch mode. Optionally set `SENGINE_SHOULDER_CSV` to a writable file path. The probe bakes the body mesh and hair mesh independently at 60 Hz. It checks 17 cuts, two Impact prefabs and 90 frames each, including 52 degrees of head rotation to either side, pitch, roll, arm movement and changing wind.

| Test | 1.19 | 1.20 |
|---|---:|---:|
| Frames checked | 3,060 | 3,060 |
| Hair vertices sampled within the torso band | 24,484,674 | 22,983,697 |
| Frames with at least one penetration over 0.5 mm | 760 | 0 |

The test projects the body triangles into a 2 mm depth grid and compares hair vertices with the front and back depths in each occupied cell between 1.14 and 1.56 m of rig height. Sample counts vary because the hair moves into or out of this region. The envelope can bridge gaps between overlapping surfaces. This check can miss collisions smaller than its resolution or between vertices. It covers the stock body at close detail. Clothing, hand contact, extreme custom builds, arbitrary poses and collisions between individual strands remain outside this test.

## Verification

The full package was imported into a clean Unity 6000.3.21f1 Built-in project on macOS. The twelve suites include shoulder contact, all 80 rig and hairstyle combinations, and 4,278 head and expression combinations. The tests sample representative phases. This release has no new URP, HDRP or cross-platform test run. The measurement archive contains the probe sources, credits and summary tables. No reference footage, speech recordings or participant tracks are distributed.
