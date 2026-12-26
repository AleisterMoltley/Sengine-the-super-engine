# Human facial performance

This page records version 1.17. For the 30 additional head forms, revised jaw and tongue animation and new quiet speech results, see [version 1.18](head-forms.md).

[Watch both faces](videos/facial-performance.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.17.0/Sengine-Facial-Performance.mp4) · [Measurements and tools](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.17.0/Sengine-Facial-Performance-Measurements.zip) · [Runtime controls](../Assets/Axis75/People/Runtime/FacePerformance.cs)

Version 1.17.0 adds **68 acting cues plus Neutral** to both human rigs. The shared mesh has 39,592 vertices and 52 blend shapes. The first 17 channels retain their previous names and order. The new targets separate the inner and outer eyebrows, lids, cheeks, nostrils, lips, mouth corners and tongue. The jaw and eyeballs still use bones. The names describe choices an animator can make. They do not identify a person's mental state. In particular, LowMood is a downcast performance. There is no single facial sign that defines depression.

## Watch a specific movement

The silent reel shows original Unity renders with German captions. The left panel shows the male preset and the right panel the female preset. Camera angles vary to expose lip depth. Times are approximate. See [the frame index](face-catalog.csv) for each exact start at 24 fps.

| Time | Detail |
|---|---|
| 0:01 | Smile and laughter with rising cheeks |
| 0:07 | Sadness, lowered gaze, then sobbing |
| 0:17 | Scream, followed by tongue extension at 0:20 and a lateral sweep at 0:23 |
| 0:27 | Surprise, anger and disgust |
| 0:36 | Affection, amusement, hope and related reactions |
| 0:57 | Startle, fear, panic, shame and withdrawal |
| 1:18 | Rage, suspicion, curiosity, effort and pain |
| 1:51 | Single-sided actions, blink and squint |
| 2:02 | Calling out, gasping, tongue control, kiss, whistle, yawn and chewing |
| 2:29 | Four dialogue examples with a common viseme sequence |
| 2:42 | Comparison with tracked speech performances |

## Drive the face

1. Place an Axis75 human Base or Impact prefab in a scene. Select the root **FaceRig** and enable **Automatic**.
2. Enter Play mode and choose **Expression**. Change **Intensity** and **Duration** to suit the scene. The component menu includes **Replay human expression**.
3. Enable **Hold Expression** to stay at the central pose or **Loop Expression** to repeat. Hold takes priority. For a natural blink, leave **Autoblink** enabled. Switch it off for exact eyelid cues. An assigned gaze target overrides the preset gaze direction.
4. Use **Dialogue** to blend towards a less pronounced speaking reaction. The seven measured directions have specific dialogue targets. The other emotional reactions reduce their amplitude. Independent eye and mouth gestures remain available. Your game supplies audio and the timing of `viseme` changes.

```csharp
using Axis75;
using UnityEngine;

public sealed class Reaction : MonoBehaviour
{
    public FaceRig face;

    public void StartConversation()
    {
        face.dialogue = 1f;
        face.PlayExpression(Expression.Joy, 1.8f, 0.8f, true);
    }

    public void CallOut()
    {
        face.dialogue = 0f;
        face.viseme = SpeechShape.Rest;
        face.PlayExpression(Expression.Scream, 1.1f);
    }

    public void Relax()
    {
        face.PlayExpression(Expression.Neutral, 0.9f);
    }
}
```

For manual playback set `automatic = false` and call `face.Step(deltaTime)` after the body pose. To scrub a single cue, turn off automatic blink and saccades, use a resting viseme and call `face.SampleExpression(Expression.TongueOut, phase)` with phase from 0 to 1. Sampling applies the face immediately. A target object can still override the eyes.

### Mix a custom cue

```csharp
FacePose left = FaceRig.EvaluateExpression(Expression.Sadness, 0.52f);
FacePose right = FaceRig.EvaluateExpression(Expression.Relief, 0.30f);
face.performance = FacePose.Lerp(left, right, 0.35f);
face.performanceWeight = 1f;
```

Use `performanceWeight = 0` to return to the expression player. With a custom pose, positive eye values widen the aperture and negative ones close it. Positive corners rise and negative ones fall. Width ranges from purse to stretch. Tongue reach uses 0 to 1. Tip and side are signed controls. Keep the legacy manual controls at rest when evaluating a preset on its own. They are still active, as are body jaw input and visemes. An external character using a different head needs the matching shapes, bone bindings and calibration. The 52 names are Sengine-specific.

### Bring a recorded performance

The Unity package includes the `FacePose.FromTracking` API. The optional [FaceLab tools](../Tools/FaceLab) are in the repository and measurement ZIP. Use motion you have permission to process.

1. Export two single-face [OpenFace CSVs](https://github.com/TadasBaltrusaitis/OpenFace/wiki/Output-Format) with timestamps and 68 three-dimensional landmarks. Record a separate neutral clip of the same performer.
2. Run `python3 Tools/FaceLab/convert.py take.csv neutral.csv > face.json`. This standard-library converter keeps confident frames in time order and measures changes in a local eye and nose frame. Check for long tracking gaps. The player interpolates across missing samples.
3. Copy `FaceClipPlayer.cs` and the JSON into your Unity project's Assets folder. Add **FaceClipPlayer** to the human root, assign the JSON as **Clip**, leave the FaceRig automatic and press Play. The clip player drives `performanceWeight` until disabled. It suspends automatic blinks by default. Choose Loop to repeat or call `Seek(seconds)` to change position.
4. A live source can call `FacePose.FromTracking` directly. Provide paired inner brow heights, outer brow heights, lid openings and corner elevations, followed by mouth span, absolute lip opening and nose span. Apart from lip opening, values are changes from rest. Normalize distances to a 64 mm eye-center separation. Use the rig's local negative-X side first. Head pose, eyeball direction, tongue and sound require separate inputs.

## What was measured

[Swanson, Livingstone and Russo's RAVDESS Facial Landmark Tracking](https://zenodo.org/records/3255102) supplies OpenFace estimates from recorded video. We used the complete set of 1,440 speech tracks, 60 per performer, without the song recordings. We used performers 01–12 to adjust the controls and 13–24 for evaluation. Each half contains 720 clips. The 24 performers supplied 159,222 frames. We retained 159,015 at confidence ≥ 0.90 with finite measurements. These are markerless estimates and the reported distances are normalized model units.

For each frame we projected landmarks onto the axis between eye centers and the orthogonalized nose bridge. We interpolated 101 samples per whole clip and smoothed with a Gaussian of 1.35 samples. The neutral baseline uses the first ten normalized samples of that performer's neutral trials. Each comparison below asks a different question.

### Do the authored gestures match speaking behavior?

For each of seven directions, subtract the performer's median neutral-speech curve from their median expressive-speech curve. Then take the median across the 12 evaluation performers. Compare the full large-reaction and dialogue preset curves to those targets, with no supplied reference pose during playback. Six measurements have equal weight. They are inner and outer brow height, eyelid aperture, mouth width, corner elevation and nose width, with left and right averaged where applicable. Lip opening is excluded because speech content drives it. The comparison uses the expression in isolation, before adding visemes. The examples at the end of the video also show the speech layer.

| Recording label | Sengine cue | Large reaction | Dialogue |
|---|---|---:|---:|
| Calm | Contentment | 1.05 | 1.08 |
| Happy | Joy | 2.36 | 1.93 |
| Sad | Sadness | 2.02 | 0.85 |
| Angry | Anger | 1.66 | 0.98 |
| Fearful | Fear | 2.60 | 0.89 |
| Disgust | Disgust | 1.45 | 0.88 |
| Surprised | Surprise | 4.01 | 1.69 |
| **Mean absolute difference, normalized mm** | **Both rigs** | **2.16** | **1.19** |

Both prefabs round to the same group means. Dialogue improved six directions. The original Contentment cue stayed slightly closer for calm speech. This compares group movement patterns, and does not establish that viewers will read a particular emotion. The speech reference does not cover every authored gesture.

### Does the mesh reproduce a tracking input?

We then drove both versions directly from the 720 evaluation tracks. The old mesh used a comparison adapter for its shared smile, frown, blink, width, brow and jaw controls. The new mesh used `FromTracking`. Eleven scalar input distances were remeasured on the rig, splitting left and right for brows, eyelids and corners and including the absolute lip gap. The mean absolute **transfer residual** over 72,720 poses per rig fell from 0.576 to 0.070 normalized mm on the male rig and 0.576 to 0.071 on the female rig. Inner brow travel was the largest residual for the new mesh. This test measures how well the controls reproduce their inputs. The tracker itself and the realism of the rest of the face are outside that metric.

The probe used the skin weights, blend shape offsets, bind poses and bone transforms at 14 vertices. We compared it with Unity's baked mesh at the neutral pose and every 503rd sample. Maximum disagreement at these checks was below 0.001 normalized mm. Results for both meshes use the same normalized coordinate system.

### Tongue, jaw and animation checks

The cavity has a separate lining and curved upper and lower teeth. The tongue rises, travels over the lower incisors, extends and follows the same path back. The gesture tests sampled 61 phases each from 0.20 through 0.80 for straight, left, right and lip-sweep movements on the reference male mesh. We checked tongue surface vertices against convex hulls of the twenty individual teeth. The first pass reached about 2 mm inside a tooth. The final pass had zero sampled vertices inside. Discrete vertex tests do not rule out triangle crossings between samples, contact with lips or other control combinations. No matching tongue or scream motion capture was used.

Run **Tools → Sengine → Check human faces** in Unity. The check covers 6,969 poses and 414 mesh bakes per Impact rig. It also checks playback transitions, holding, a closed blink, lip opening, tongue reach, speech and the tracking API. The whole package was imported into a clean Unity 6000.3.21f1 Built-in project. See the [editor test](../Assets/Axis75/People/Editor/FaceChecks.cs) and run `python3 Tools/FaceLab/check.py Sengine-Facial-Performance-Measurements.zip` to verify the released tables.

## Evidence and reuse

- [Compound facial expressions](https://pmc.ncbi.nlm.nih.gov/articles/PMC3992629/) and [the role of facial movements](https://www.nature.com/articles/s44159-023-00172-1) informed the combinations and relative timing of the actions. These are custom animation controls, without certified FACS coding.
- [Tongue protrusion research](https://pmc.ncbi.nlm.nih.gov/articles/PMC2637026/) informed the separation of shape and forward travel. The implementation uses geometric targets.
- [Emotional Expressions Reconsidered](https://pmc.ncbi.nlm.nih.gov/articles/PMC6640856/) explains limits on inferring internal states from facial movements.
- [RAVDESS tracking](https://doi.org/10.5281/zenodo.3255102) is distributed under [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). The normalized comparison tables based on this material carry that attribution and license. No individual tracking files, actor videos, audio or recorded motion curves are bundled. The Unity package contains original geometry, procedural expressions and source code.
