# Partner checks in Sengine 1.7

## Play the sequences

Place the stock male and female Axis75Impact prefabs at the same origin and orientation on level ground. Add one AxisPerformance to the first actor, assign the other AxisRig to partner and keep partnerContacts enabled. Disable competing pose controllers. Choose Handshake, Salsa or Tango and press Play. Reverse the actors to switch roles. Choose Slip on each actor separately for the backward fall.

The handshake opens and closes along a curved path to clear the fingers before the wrist turns. The held interval is unchanged. For Salsa, AxisPerformance loads SalsaSpacing from Resources. This small, time-indexed correction was derived from the stock pair's posed meshes. It contains two horizontal coordinates per source frame for each role order. The runtime shares the displacement equally, tries to keep planted feet in place and releases the foot constraint during the low crossing where the knee otherwise clips a hand. PairAdjustment reports the relative offset in world space. Disabling partnerContacts disables this correction. The track is skipped for same-type pairs.

The calibration is specific to the included sequence and body shapes. The relative adjustment peaks at 232.5 mm, or about 116 mm per actor. In fast passages the adjustment can change by up to 75.7 mm between adjacent source frames. Some visible foot sliding, partner gaps and sudden changes of direction are possible. Check modified proportions, accessories and other frame rates separately.

The included Tango is authored choreography. For a local recording follow the [STG2 import guide](contacts.md). The shoulder adjustment uses a bounded clavicle rotation toward the recorded shoulder target. The backward fall uses extra shoulder, elbow and wrist targets from the source recording. During bracing the solver preserves wrist height to avoid lifting both actors for fingertip clearance.

## Intersections over complete takes

For each of the 120 Hz samples, bake the final Body mesh for each performer and transform the 42,924 vertices per mesh to world space. Traverse bounding boxes over both sets of triangles, testing the edges in both directions. Count a pair frame once if any non-coplanar edge crosses the opposite triangle. For the finger subset, classify the first vertex of each triangle by its strongest bone weight. The comparison uses the same two role orders, level floor and rig transforms in both versions.

| Take | Pair frames | 1.6 crossings by frame | 1.7 crossings by frame | 1.6 finger frames | 1.7 finger frames |
| --- | ---: | ---: | ---: | ---: | ---: |
| Handshake | 606 | 25 | 0 | 24 | 0 |
| Salsa | 4,484 | 1,046 | 0 | 1,014 | 0 |

The nearest sampled hand vertices during handshake frames 92–155 are about 4.05 mm apart on both versions. Vertex separation does not measure exact surface distance. The triangle check excludes self-contact, separate face and hair meshes, clothing, exact coplanar contact, complete containment and interpolation between samples. These results do not guarantee continuous contact. The offline check is more detailed than the runtime sphere and grip diagnostics. PalmGap and OverlapAfter precede the final salsa adjustment.

## Capture comparison

The [results by actor and track](partner-errors.csv) use the [same protocol as 1.6](contacts.md). Scale the source once by leg length and compare 14 hip-centred landmarks at every source frame without time warping. Measure root displacement separately. The [CMU Graphics Lab](https://mocap.cs.cmu.edu/) captures contribute 23,582 actor frames and the local [VISGRAF tango](https://app.visgraf.impa.br/database/mocap/tango/) import contributes 88,492. The motion files for the local import are excluded from the release. The finger poses are procedural.

| Mean error in millimetres | 1.6 | 1.7 |
| --- | ---: | ---: |
| Imported tango shoulders | 123.59 | 106.71 |
| Imported tango shoulders, first role | 89.97 | 71.95 |
| Imported tango shoulders, second role | 157.22 | 141.47 |
| Imported tango wrists | 65.72 | 65.32 |
| Imported tango, all landmarks | 63.79 | 61.49 |
| Backward fall, all landmarks | 73.70 | 59.08 |
| Backward fall, wrists | 111.65 | 51.84 |
| Backward fall, pelvis displacement | 62.62 | 62.62 |
| Handshake, all landmarks | 64.17 | 66.09 |
| Salsa, all landmarks | 57.31 | 57.89 |

The shoulder offset is still substantial for the second role, whose torso is shorter relative to its legs. Both rigs retain their bone lengths. The fall maintains about 3 mm minimum rendered floor clearance. The contact changes slightly increase mean landmark error in handshake and salsa. Neither recording validates the finger shapes.

## Measurement ZIP

The archive contains before.csv and whole-body.csv (per-track summaries), frames.csv (per actor frame), pairs.csv (runtime diagnostics), video-samples.csv (sampled ground heights) and three triangle reports. Baseline and updated reports cover every handshake and salsa source sample. The video report covers 1,806 paired render samples including 386 choreography samples and 400 local tango samples before playback rate conversion. All 1,806 passed the same intersection check.

Take IDs are 1 handshake, 2 stumble, 3 salsa, 6 slip, 10 choreography and 11 local import. Role 0 has a male first actor and role 1 reverses the order. Numeric rig IDs 0 and 1 denote male and female. Unused diagnostic fields default to zero.
