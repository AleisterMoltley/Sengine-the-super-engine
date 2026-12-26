# Tango arm tracking in v1.10.0

## Use the solver

Place the stock Impact prefabs at a shared origin and orientation. Add AxisPerformance to the leader, assign the partner AxisRig and select Tango. Assign both [STG2 assets](contacts.md) from your own compatible recording. Keep Partner Contacts, Fit Tango Leader, Fit Tango Follower and Fit Tango Arms enabled. Swap the component and the partner reference to reverse the roles. Empty track fields play the authored dance shown in the public video. That choreography is independent of the import test.

The leader now follows the recorded shoulder midpoint and span within clavicle reach. Spine offsets use a constant ratio from the first source sample. The upper arm and forearm use separate fixed ratios limited to 76–108% of each rig segment including twist joints. The elbow pole follows the captured bend. Both wrists share a rotated grip frame. It follows the recorded separation, respects both reach limits and adds finger clearance during release. The free hand uses a shoulder and trunk clearance check.

These adjustments change rig proportions during playback. Recheck fitted clothing and transitions. Disable Fit Tango Leader and Fit Tango Arms together to restore the previous behavior with the fitted follower. The grip adjustment needs both STG2 tracks and all three fit options.

## Full recording

Both stock rigs performed both roles over all 22,123 frames at 100 Hz from the local [VISGRAF recording](https://app.visgraf.impa.br/database/mocap/tango/). That is 88,492 actor samples. The recording, converted tracks and local comparison video are excluded from the release. The [14-landmark comparison](partner-checks.md) fixes scale by leg length and measures Euclidean distance relative to the hip midpoint. The landmarks also drive the solver. These results measure the fit on this recording. They do not predict performance on unseen clips.

| Mean error in mm | v1.9 | v1.10 |
| --- | ---: | ---: |
| Leader, 14 landmarks | 51.28 | 33.63 |
| Leader, elbows | 96.84 | 77.66 |
| Leader, wrists | 81.06 | 70.35 |
| Follower, 14 landmarks | 50.69 | 37.38 |
| Follower, elbows | 133.93 | 62.64 |
| Follower, wrists | 53.32 | 31.42 |

[Per-rig measurements](arms.csv) average the exported frame values. The female leader's left wrist rose from 76.55 to 83.88 mm and the female follower's left wrist from 0.24 to 0.71 mm. The right wrist improved on both rigs in both roles. The shared grip and body clearance can pull the arms away from the original landmarks. Sampled lower-body positions were identical to v1.9.

## Hands and mesh contact

The recording provides wrist landmarks without articulated finger targets. The [body triangle test](partner-checks.md) covered source frames 8200–8999 at 100 Hz in both role orders. No inter-actor finger crossings were found in those 1,600 paired poses. Toe crossings occurred in frames 8997–8999 with the female leader. None of the 786 render samples showed a crossing. Checks exclude self-contact, hair and clothing, complete containment and interpolation. The median nearest distance between vertices of the two grip hands increased from 3.21 to 3.71 mm across 400 matching samples. Vertex distances are approximate and cannot certify continuous skin contact.

The measurement ZIP includes before and after summaries, per-frame landmark errors, arms.csv, the paired hand vertex distances and both triangle scans. Role 0 has the male leader. Role 1 has the female leader. Take 10 is the authored dance and take 11 is the local import.
