# Tango grip and body alignment in v1.14.0

## Use the grip in Unity

1. Place the male and female Impact prefabs at the same origin and facing. Attach AxisPerformance to the leader and assign the partner rig. Use a single pose controller.
2. Select Tango. Import two synchronized STG2 tracks using the [local recording guide](contacts.md) and assign Tango Lead and Tango Follow. Empty fields play the included eight-step choreography.
3. Enable Fit Tango Leader, Fit Tango Follower, Fit Tango Arms, Partner Contacts and floor sampling. To swap roles, move the component to the other actor and update Partner.

The palms turn toward each other before the fingers close. As the wrists spread, each palm can roll by up to 17 degrees. The contact offsets move inward by up to 2.25 mm per hand at unit scale. A separate release margin leaves room for the fingers to pass. The free hand can deflect farther around the partner's shoulder before moving the wrist.

During arm fitting the upper arm can shorten to 65.5% of its stock length, compared with 69% before. The forearm lower bound remains 69%. Both upper limits remain 108%. Each ratio is fixed for the take and applied to the Body mesh bind poses. Check custom clothes and transitions with these proportions. Disable Fit Tango Arms to retain stock arm lengths.

## Motion capture comparison

Both stock rigs performed both roles through all 22,123 frames at 100 Hz of the local [VISGRAF tango recording](https://app.visgraf.impa.br/database/mocap/tango/). That gives 44,246 paired poses and 88,492 actor samples. The same recording drives the solver, so these results describe this take. See the [breakdown by rig and role](tango-grip.csv).

| Mean position error in mm | v1.13 | v1.14 |
| --- | ---: | ---: |
| Male leader, 14 landmarks | 26.88 | 26.20 |
| Female leader, 14 landmarks | 30.74 | 30.13 |
| Male follower, 14 landmarks | 33.14 | 31.61 |
| Female follower, 14 landmarks | 28.66 | 27.32 |
| Both roles, 14 landmarks | 29.85 | 28.81 |
| Elbows | 47.24 | 41.14 |
| Wrists | 41.19 | 40.01 |

Distances use hip-relative positions with a fixed scale from leg length. The 14 landmarks are the neck, head and both shoulders, elbows, wrists, hips, knees and ankles. These errors exclude global travel and finger tracking. The recording has no finger markers. The hand measurements below compare the two generated surfaces.

## Contact measurement

For each frame, reconstruct the deformed grip meshes from the Unity joint transforms, skin weights and bind poses. The hand sets are the leader's left hand (14–33) and follower's right hand (48–67), assigned by the largest skin weight. Measure the closest two vertices, one on each hand. Check triangles in both directions for edge crossings, including adjacent triangles at the wrist seam. A bounding box hierarchy rejects distant triangle pairs. Each intersecting frame counts once.

The nearest-vertex distance approximates separation at the closest spot. It can exceed the true surface distance and says little about an individual fingertip. Cross-checking the reconstructed distances with Unity's baked meshes gave less than 0.01 mm difference at every checked sample. The closed subset uses the same frames in both versions, with the index curl weight above 0.999 in both. The weight is recovered from the local finger angles after accounting for the new extra flexion.

| Measurement | Pairs | v1.13 | v1.14 |
| --- | ---: | ---: | ---: |
| Closed grip median | 24,642 | 7.77 mm | 2.73 mm |
| Closed grip, male leads | 18,669 | 7.25 mm | 2.00 mm |
| Closed grip, female leads | 5,973 | 9.00 mm | 3.75 mm |
| All poses, including releases, median | 44,246 | 8.93 mm | 3.76 mm |
| Matched baked sample median | 400 | 8.45 mm | 3.75 mm |
| Frames with crossing grip triangles | 44,246 | 1,236 | 0 |

The 400-pose comparison samples every fourth frame from 8200 through 8996 in both role orders. The previous report used 7.80 mm from the 2,000-pose window for this row. The original 400-pose data give 8.45 mm. Grip clearance can still increase while the hands separate. In this 400-pose sample, the 90th percentile including releases rose from 17.79 to 29.18 mm.

### Finger flexion in the close-ups

The index, middle, ring and little fingers now bend independently across the three phalanges. Extra flexion fades in near full grip and depends on relative hand scale and palm roll. The thumb has a separate opening limit.

In 192 close-up pairs (8488–8583 with the male leading and 8995–9090 with the female leading), the median distance from those four distal finger segments to the partner's hand fell from 33.07 to 8.29 mm. This combines 1,536 measurements. The thumb tip moved farther away, from 27.29 to 29.46 mm, leaving space for the partner's little finger. These distances use the nearest vertex assigned to each distal segment. They do not imply continuous contact, anatomical validation or a measured gripping force. In `fingertips.csv`, hand 0 belongs to the leader.

## Feet and other contact checks

At all sampled frames, the root and leg transforms, contact weights and foot pivots were identical to v1.13. All 896 full-weight support intervals matched. Maximum horizontal displacement from the initial support point was 0.00335 mm or less. This measures the pinned heel or toe during full support. Other parts of the foot can rotate and the scan excludes blends. The toe scan matched v1.13 frame for frame, with zero triangle crossings across 8,555 near poses.

The separate full Body mesh scan found zero inter-actor triangle crossings in 2,000 pairs from frames 8200–9199 and 786 samples from the standard reel. Tests exclude self-contact, clothing, hair, containment, exactly coplanar faces and interpolation. Results depend on body shape and the recording. The free hand can lose contact, and fast changes at the start of the source remain visible.

## Check the data

Run this from the repository root with Python 3 and the downloaded [measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.14.0/Sengine-Tango-Grip-Measurements.zip).

```sh
python3 Tools/check_tango_grip.py Sengine-Tango-Grip-Measurements.zip
```

The script verifies the exported measurements. For the recording, role 0 in grip, support and intersection tables means the male leads. Role 1 means the female leads. In `frames.csv`, VISGRAF_0 identifies the leader track and VISGRAF_1 the follower. The rig column identifies the actor.

The [public video](videos/tango-grip.mp4) shows the original choreography and a summary of the separate STG2 test. The recording, converted tracks and local comparison video are excluded from the release.
