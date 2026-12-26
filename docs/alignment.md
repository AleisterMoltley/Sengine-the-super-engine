# Dance alignment in v1.9.0

## Playback

Place the two stock Impact prefabs at the same origin and orientation. Add AxisPerformance to one actor and assign the other AxisRig as Partner. Swap the component and assignment to reverse roles. Enable Partner Contacts and select Salsa. The paired track uses 80% of the three original spine offsets and revised arm rotations. Offsets start from the bind pose on each sample. Root, ankle and foot targets are unchanged. Custom leg lengths and same-type pairs use the procedural fallback described in [the previous guide](flow.md).

Select Tango with both optional clips empty to reproduce the public reel. For the measured motion, supply both [STG2 tracks](contacts.md). Fit Tango Follower is enabled by default. It sets a constant spine ratio from the first recorded shoulder midpoint relative to leg length, bounded to 72–100%. The shoulder pair follows the captured span and midpoint within clavicle reach. The leader’s free hand uses finger distances to the partner’s upper arm and torso. Disable fitting to keep stock proportions. Check clothing and transitions between takes because the fitted skeleton differs from the bind pose.

## Comparison with v1.8.0

The [results by track](alignment-errors.csv) use the [14-landmark protocol](partner-checks.md) on 112,074 actor samples. Positions are relative to the hip midpoint with reference scale fixed by leg length. Both body types perform both roles. We used the complete [CMU](https://mocap.cs.cmu.edu/) salsa pair 60_01 and 61_01 at 120 Hz and the local [VISGRAF](https://app.visgraf.impa.br/database/mocap/tango/) recording at 100 Hz. Its 22,123 samples per role include the entire sequence. The recording, converted tracks and imported performance video are excluded from the release.

| Mean error | v1.8 | v1.9 |
| --- | ---: | ---: |
| Salsa, all 14 landmarks | 58.31 mm | 36.47 mm |
| Salsa, pelvis travel | 119.66 mm | 119.66 mm |
| Tango, follower shoulders, male | 121.79 mm | 0.22 mm |
| Tango, follower shoulders, female | 113.19 mm | 0.01 mm |
| Tango, follower, all 14 landmarks | 71.67 mm | 50.69 mm |
| Tango, leader, all 14 landmarks | 49.89 mm | 51.28 mm |

Shoulders are direct solver targets. The shoulder figures use shoulders.csv before rounding to the two decimal places used in frames.csv. These figures measure reproduction on the fitted clips. They cannot establish accuracy on unseen motions. Larger deviations remain at the follower’s elbows and during quick hand movements. The leader’s mean error increased. Shoulder tilt remains within 0.001° on average.

## Contact checks

Both releases use the same 225 inferred support windows across both roles and body types. On the unadjusted track, filter the ankle trajectory and orientation, then select low, slow heel or forefoot samples. Group samples into windows of at least nine frames. Each window uses the same local point for the entire interval. Drift is the largest horizontal displacement from its first position. These windows fit the new trajectory and are a constraint check on the source motion. They are not independent force-plate measurements. In the reel a ring marks the initial point of each window. A pivot may move other points on the foot.

Mean horizontal drift remains 0.065 mm with a maximum of 0.382 mm. All sampled root, hip, knee and ankle transforms matched the previous release exactly. The largest horizontal pair correction step is still 10.08 mm.

The [triangle check](partner-checks.md) on the final Body meshes found no inter-actor triangle crossings across 4,484 salsa pair frames, including fingers. The same check passed all 1,684 paired render samples, including 400 from the local import before video frame conversion. It excludes self-contact, separate face and hair meshes, clothing, exact coplanar contact, complete containment and interpolation between samples. No crossings does not establish that the hands are touching.

## Measurement ZIP

The archive includes baseline and current summaries, landmark errors by frame, shoulder measurements for each role-two actor, support windows and local anchor coordinates, step changes, offline triangle counts and sampled mesh heights. Positions use metres unless the column specifies millimetres. In stance.csv, role 0 has a male first actor and role 1 a female first actor. Rig IDs 0 and 1 denote male and female. Bone 38 is the left ankle and 72 the right. Window bounds are inclusive. Take 3 is salsa, 10 is the authored tango and 11 is the local tango import.
