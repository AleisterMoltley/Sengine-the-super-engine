# Salsa support and the second tango role in 1.8

## Playback

Place the stock male and female Axis75Impact prefabs at the same origin and facing the same direction on level ground. Add one AxisPerformance to the first actor, assign the other AxisRig as partner, enable partnerContacts and choose Salsa. Swap the actors to switch roles. Disable competing pose controllers.

SalsaSpacing.bytes now stores two role orders at 120 Hz. Each actor has a pelvis path, two ankle positions and orientations, and six arm rotations. The path is filtered before fitting the steps. The knee solver uses the captured bend direction and a final ankle alignment pass. During support an ankle may rotate around a fixed heel or forefoot point. The arm paths are fitted against both posed meshes. The runtime samples the fitted track directly, so the earlier per-frame separation pass cannot add another displacement. PairAdjustment reports the relative change from the original rig roots. The proxy diagnostics are inactive on this path. This calibration adds about 1.4 MiB of track data. It requires the included clip and the two different stock leg lengths. Other pairings fall back to procedural contact handling. Recheck modified proportions, accessories and other frame rates.

Select Tango with both optional text assets empty for the original choreography. For the imported motion comparison, use [the STG2 importer](contacts.md) with two compatible tracks. The second role now transfers the captured shoulder line as one segment at the target rig's width. Its centre can slide within a limited range relative to the chest. The clavicle and shoulder positions are solved together at fixed segment lengths. This requires STG2 data. The local [VISGRAF recording](https://app.visgraf.impa.br/database/mocap/tango/) and its converted tracks are excluded.

## Salsa measurements

Both releases use the same 225 inferred support windows across both roles and body types. On the unadjusted track, filter the ankle trajectory and orientation, then select low, slow heel or forefoot samples. Group samples into windows of at least nine frames. Each window uses the same local point for the entire interval. Drift is the largest horizontal displacement from its first position. These windows fit the new trajectory and are a constraint check on the source motion. They are not independent force-plate measurements. In the reel a ring marks the initial point of each window. A pivot may move other points on the foot.

| Metric at 120 Hz | 1.7 | 1.8 |
| --- | ---: | ---: |
| Mean drift across support windows | 25.90 mm | 0.065 mm |
| Maximum drift | 79.32 mm | 0.382 mm |
| Largest frame-to-frame change in horizontal pair correction | 75.61 mm | 10.08 mm |
| Largest change in actual pelvis-to-pelvis distance | 55.07 mm | 24.02 mm |
| Largest absolute second difference of that distance | 52.67 mm | 4.49 mm |
| Salsa mean error over 14 landmarks | 57.89 mm | 58.31 mm |
| Salsa pelvis travel error | 122.01 mm | 119.66 mm |

The horizontal correction is the relative pelvis offset from the same raw playback with partner contacts disabled. The second difference is measured in millimetres per sample squared. The new path reduces sudden position changes. The fitted hand and foot constraints slightly increase the mean landmark error. Quick arm movements and small gaps can remain.

The [triangle check](partner-checks.md) on the final Body meshes found no inter-actor triangle crossings across 4,484 salsa pair frames, including fingers. The same check passed all 1,684 paired render samples, including 400 from the local import before video frame conversion. It excludes self-contact, separate face and hair meshes, clothing, exact coplanar contact, complete containment and interpolation between samples. No crossings does not establish that the hands are touching.

## Motion capture comparison

The [results by track](flow-errors.csv) use the [previous 14-landmark protocol](partner-checks.md) over 112,074 actor frames from [CMU](https://mocap.cs.cmu.edu/) and VISGRAF. Reference scale is fixed by leg length. The tango comparison uses the imported recording, independently of the included choreography.

| Mean error for the second imported tango role | 1.7 | 1.8 |
| --- | ---: | ---: |
| Shoulder line tilt | 2.424° | < 0.001° |
| Shoulder positions relative to their midpoint | 39.36 mm | 9.08 mm |
| Shoulder positions relative to the hip midpoint | 141.47 mm | 117.49 mm |
| All 14 landmarks | 72.93 mm | 71.67 mm |

The tilt is a direct transfer check. The midpoint-relative error measures the line's orientation and width while discarding its translation. The hip-relative error retains the large difference in torso length. The second role still averages 121.79 mm at the shoulders on the male rig and 113.19 mm on the female rig. The capture has a shorter torso relative to its legs. Both rigs keep their own proportions.

## Measurement ZIP

The archive includes baseline and current summaries, landmark errors by frame, shoulder measurements for each role-two actor, support windows and local anchor coordinates, step changes, offline triangle counts and sampled mesh heights. Positions use metres unless the column specifies millimetres. In stance.csv, role 0 has a male first actor and role 1 a female first actor. Rig IDs 0 and 1 denote male and female. Bone 38 is the left ankle and 72 the right. Window bounds are inclusive. Take 3 is salsa, 10 is the authored tango and 11 is the local tango import.
