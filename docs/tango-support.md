# Tango support and elbow deformation in v1.12.0

## Use with imported tango

Follow the [STG2 setup](arms.md). Enable Partner Contacts, both role fits and Fit Tango Arms. Leave floor sampling enabled. The public clip shows the authored dance and a separate results card. Empty track fields play the authored dance without the imported-track corrections.

The stock Body renderer now gets an instance of its mesh during fitted playback. The solver scales the arm and twist joint bind matrices along each segment to match the fitted offsets. Previously the shorter upper arm still carried skin from the full-length bind pose past the elbow. Disabling arm fitting and sampling again restores the original mesh. Leaving the take or disabling the component also releases the copy. Custom garments need their own compatible binding. The grip redistributes less of the reach error onto the larger dancer and starts releasing earlier.

Support detection runs when the tracks bind. For each foot the solver compares the height and speed of heel and forefoot markers over the recording. It groups low, slow samples, chooses one pivot per interval and eases into and out of a fixed horizontal anchor. The pelvis lowers when needed to keep the target within leg reach. The foot can still rotate. The toe solver assigns more clearance to the moving leg.

To inspect a support phase after sampling, use the same time and actor as the performance.

```csharp
performance.Sample(seconds);
float weight = performance.TangoSupport(
    follower: false, right: false, time: seconds, localPoint: out var point);
if (weight > 0f)
{
    Vector3 pivot = leader.Joint(38).TransformPoint(point);
    Debug.DrawRay(pivot, Vector3.up * 0.1f, Color.yellow);
}
```

Here leader is the first AxisRig. Use joint 72 for the right foot. Weight describes the inferred phase even if contact correction is disabled. Preprocessing uses time and memory proportional to clip length.

## Comparison

We sampled both role assignments of the local [VISGRAF recording](https://app.visgraf.impa.br/database/mocap/tango/) over the full 22,123 frames at 100 Hz. The [per-rig results](tango-support.csv) cover 88,492 actor samples using the same [hip-relative protocol](partner-checks.md). The recording, converted tracks and local comparison video are excluded from the release.

| Mean position error in mm | v1.11 | v1.12 |
| --- | ---: | ---: |
| Male leader, left wrist | 43.53 | 39.94 |
| Male follower, right wrist | 88.29 | 73.27 |
| Both rigs, wrists | 47.18 | 44.59 |
| Both rigs, elbows | 51.79 | 50.60 |
| Both rigs, 14 landmarks | 32.43 | 33.18 |

Ground constraints increase some leg errors. Individual wrist errors also increased for the male leader on the right (64.19 to 65.08 mm) and female follower on the right (35.66 to 37.07 mm). Joint positions cannot establish skin quality. The elbow shape was inspected in a matched close-up, and both roles passed mesh restoration and repeat-seek checks.

## Support and contact checks

The same 896 full-weight support intervals were evaluated on both releases. For each interval, drift is the greatest horizontal distance from the pivot's first position. Mean drift fell from 33.31 mm to below 0.001 mm. The largest new value was below 0.01 mm. These figures check the constraint on the inferred anchors, without independent force measurements. They exclude blends, vertical motion, the rest of the sole and between-sample interpolation.

Across 44,246 paired frames the [toe test](tango-contact.md) identified 8,555 near poses and found no crossing toe triangles. The full body triangle test found no crossings in 2,000 paired poses from frames 8200–9199 or the 786 standard render samples. It excludes self-contact, clothing, hair, containment and exact coplanar contact. These checks cover the stock pair on this recording.

The measurement ZIP includes support.csv with inclusive frame ranges and scaled ankle-local pivot offsets, old and new landmark summaries, current frame errors, per-rig results, toe screening and triangle counts. Role 0 has a male leader and role 1 a female leader. Rig 0 is male and rig 1 female.
