# Head forms and facial motion

[Unity video](videos/head-forms.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.18.0/Sengine-Head-Forms.mp4) · [Measurements and probes](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.18.0/Sengine-Head-Forms-Measurements.zip) · [Male contact sheet](images/head-forms-male.jpg) · [Female contact sheet](images/head-forms-female.jpg)

## Select a head

1. Place an Axis75 human Base or Impact prefab in your scene. Select its root **FaceRig** and enable **Automatic**.
2. Enter Play mode. Under **Human Head Proportions**, choose **Head Form**. Original preserves the stock proportions. Each of the 30 additional forms works on both rigs.
3. Set **Head Weight** between 0 and 1 to control the amount of shaping. Choose **Second Head** and set **Head Mix** to interpolate between profiles. A mix of 0 uses the first profile and 1 uses the second. Store the settings on a prefab variant to keep them across sessions.
4. Choose **Expression**. Try **Scream**, **Shout**, **TongueOut**, **TongueLeft**, **TongueRight** and **LipLick**. Set **Loop Expression** for repeated playback. For frame-by-frame inspection with Automatic disabled, call `SampleExpression` with a phase between 0 and 1.

```csharp
using Axis75;
using UnityEngine;

public sealed class HeadExample : MonoBehaviour
{
    public FaceRig face;

    void Start()
    {
        face.SetHead(HeadForm.HighOval);
        face.secondHead = HeadForm.SoftSquare;
        face.headMix = 0.3f;
        face.PlayExpression(Expression.Scream, 3.5f);
    }

    public void StartLine()
    {
        face.dialogue = 1f;
        face.PlayExpression(Expression.Contentment, 3f, 1f, true);
    }

    public void SetSound(SpeechShape sound)
    {
        face.viseme = sound;
    }

    public void EndLine()
    {
        face.viseme = SpeechShape.Rest;
        face.dialogue = 0f;
        face.PlayExpression(Expression.Neutral);
    }
}
```

SetHead selects the first form, assigns its weight and clears Head Mix. Changes take effect on the next FaceRig step. When using your own animation clock, disable Automatic and call Step once per frame after body animation. No individual mesh assets or extra skeletons are required for these profiles.

**Quiet speech** uses smaller jaw excursions, separate lip parting, tongue blade lift, tongue body lift and retraction. Drive `viseme` with your own phoneme timing. For example, send MBP, AA, L, EE, then Rest. TDN, KG and R add three articulation groups to the original ten settings. Dialogue also controls emotional intensity during speech. A live performance can still use [tracking input](facial-performance.md#bring-a-recorded-performance). The engine supplies the poses and transitions. Your game supplies audio and timing. There is no automatic transcription.

**Head geometry** uses 39,592 vertices and 82 blend shapes. The first 52 channels retain their previous order. Six new actions shape the tongue, mouth floor and cheeks. A further 24 channels form 12 opposing pairs for jaw width and angle, cheekbone width, cheek fullness, chin length, width and projection, nose projection and width, lip fullness, brow curve and temple width. The scalp, gaze axes and tooth anchors are common to all presets. These are variations of a shared stylized rig. Accessories fitted tightly to the cheeks or nose may need their own offsets. See [the table](../Assets/Axis75/People/Runtime/HeadShapes.cs), [expression curves](../Assets/Axis75/People/Runtime/FacePerformance.cs) and [mesh generator](../Assets/Axis75/Animals/Runtime/HumanFace.cs).

## Watch the movement

The silent video uses Unity renders of both Impact prefabs at 24 fps. The upper row shows the old build in the comparison and the male rig in the gallery. The camera moves around stationary heads in the gallery.

| Time | What to look for |
|---|---|
| 0:00 | Anticipation, jaw opening, tightening around the eyes and release |
| 0:03.5 | Shorter call with a stressed beat |
| 0:06 | Forward extension, then lateral reach on each side |
| 0:14.75 | Sweep over the lower lip |
| 0:18.5 | Quiet speech with a hand-timed sequence of mouth shapes |
| 0:25 | Same angles and cue timing in versions 1.17 and 1.18 |
| 0:38.75 | BroadSquare, HighDiamond and WideRound in close-up |
| 0:52.5 | All 30 new profiles on both rigs in sets of three |
| 1:27.5 | Comparison with recorded speech |

## What the measurements show

### Speech articulation

We used [Badin and colleagues' PB2007](https://zenodo.org/records/6390598) electromagnetic articulography recordings of French speech, sampled at 100 Hz. The comparison uses the supplied phoneme boundaries. The same ten shared viseme labels drive both versions, with Dialogue set to 1 and Neutral as the acting cue. A recording starts from rest. We compared the vertical positions of a lower incisor, the front and middle of the tongue and the lip separation signal with corresponding rig landmarks. The front point on the mesh is on the blade near the tip. It is an approximation to the sensor location.

We used 888 items for calibration and the 221 items whose zero-based indices have remainder 4 modulo 5 for comparison. The table gives Pearson correlation across all 26,418 comparison samples, including pauses. The split is by recording within one corpus. It was inspected during development. Treat this as a development benchmark. The four results round to the same values for both rigs.

| Vertical motion or distance | 1.17 | 1.18 |
|---|---:|---:|
| Lower incisor | 0.409 | 0.481 |
| Tongue blade | 0.452 | 0.629 |
| Tongue body | 0.190 | 0.554 |
| Lip separation | 0.402 | 0.582 |

Correlation measures timing and shape of movement. It is insensitive to an overall scale or offset. Differences remain, especially for the jaw. Sensor trajectories were used for evaluation. The video uses an original, silent sequence. PB2007 does not provide a recording of that sequence or of a scream.

### Calm expression

We repeated [the earlier RAVDESS comparison](facial-performance.md#what-was-measured) on performers 13–24 from [Swanson, Livingstone and Russo](https://zenodo.org/records/3255102). We compared 101 normalized phases of Contentment with Dialogue set to 1 against the group median change from neutral speech. The six features cover the two brow regions, eyelid opening, mouth span, corner elevation and nostril span. The mean absolute deviation went from **1.079 to 0.834 normalized mm** on both rigs, with eye centers normalized to 64 mm. This isolates the expression layer. The jaw, tongue and syllable timing are outside this metric.

### Tongue motion and wide opening

[Van Dijk and colleagues](https://ris.utwente.nl/ws/portalfiles/portal/233043514/VanDijk2015new.pdf) used three cameras to measure maximum tongue excursion in 15 healthy participants. Their reference was the interdental papilla above the upper central incisors. Our proxy uses the midpoint at the upper edge of those teeth. Coordinates below are in millimeters in the rig's reference space before body scaling.

| Maximum tip distance | Published mean without mouth widener | 1.17 | 1.18 |
|---|---:|---:|---:|
| Forward | 36.1 | 43.05 | 39.13 |
| Left | 49.0 | 44.69 | 48.21 |
| Right | 48.6 | 44.69 | 48.21 |

The proxy, the gesture and the subjects differ. These are range checks. Lateral poses are symmetric by design. During LipLick, the lateral span was 29.96 mm. We measured the nearest vertex distance from the last three tongue rings and the two cap vertices to the outside of the lower lip in phases 0.40 through 0.64. The median fell from 12.97 to 0.53 mm on the male rig and from 12.99 to 0.55 mm on the female rig. This approximates proximity without simulating contact force.

The scream cue now separates anticipation, jaw drop, effort and recovery. The rig uses a short lever, so a head-space correction accompanies the rotation. The lower central incisor pair moved down 32.18 mm at peak, up from 14.02 mm, and retracted 7.57 mm. A [fluoroscopic study of voluntary opening](https://pmc.ncbi.nlm.nih.gov/articles/PMC7860955/) reports roughly 30 degrees of rotation and 8 mm of front-to-back incisor displacement at maximum opening. The rig reaches 26.4 degrees. The experiment studied mouth opening. The timing and facial effort of the scream are authored, with no matched scream capture. The [tongue muscle atlas](https://anatomypubs.onlinelibrary.wiley.com/doi/full/10.1002/ar.22711) informed narrowing during extension and independent movement of the tip and body.

## Verification and limits

Choose **Tools → Sengine → Check human faces** in a disposable Unity project. The [editor test](../Assets/Axis75/People/Editor/FaceChecks.cs) samples 6,969 poses per original rig, checks 414 baked meshes per rig and bakes all 69 settings on all 31 forms, totaling 4,278 head and expression combinations. It also checks the 13 speech settings, resting closure, blink, tongue direction, shape differences, blending and transitions. Most combinations use a representative phase. This is a sampled test.

Separately, on each stock head, we tested six movements at 101 phases each plus 20 samples of each of the 13 speech settings. Across these 866 samples per rig no tongue vertex lay inside the convex hull of any of the 20 teeth. Thin surface intersections between samples, extreme user mixes and small shading seams at the mouth corners are still possible. The tongue uses authored deformation and the jaw uses a bone. There is no soft-tissue physics solver.

The Unity code, profiles and renders are original project material. No reference motion, participant video or speech audio is shipped. For the PB2007 study credit see Ben Youssef, Badin and Bailly, *Can tongue be recovered from face? The answer of data-driven statistical models*, Interspeech 2010. The comparison archive identifies the [PB2007 terms](https://zenodo.org/records/6390598) and [RAVDESS tracking terms](https://creativecommons.org/licenses/by-nc-sa/4.0/).
