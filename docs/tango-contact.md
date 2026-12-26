# Tango wrist and toe contacts in v1.11.0

## Playback

Use the [STG2 setup](arms.md) with both imported tracks. Enable Fit Tango Leader, Fit Tango Follower, Fit Tango Arms and Partner Contacts. Keep floor sampling enabled for toe clearance. Empty track fields play the authored dance shown in the public video.

The paired grip allocates reach according to leg length so the smaller dancer stays closer to the captured wrist path. The release starts earlier and adds finger clearance. A limited turn of the free wrist absorbs part of the body clearance adjustment. The elbow pole follows the source more closely. The fitted upper arm and forearm offsets can now range from 69% to 108% of stock length, compared with 76% to 108% previously. This changes proportions. Check sleeves and transitions or disable arm fitting to preserve arm lengths.

Toe clearance works on the imported tracks even with arm fitting disabled. When two forefeet approach at similar heights the solver moves them apart horizontally. During a passing step it raises the higher foot. The leg solver keeps the sampled foot rotation. This can move a support point. The largest measured ankle adjustment was 53.93 mm. No correction is keyed to the test frame numbers.

## Motion capture

The [VISGRAF recording](https://app.visgraf.impa.br/database/mocap/tango/) was sampled in Unity at 100 Hz over 22,123 frames, twice with roles reversed. The [comparison table](tango-contact.csv) covers 88,492 actor samples. It uses [hip-relative positions and scale from leg length](partner-checks.md). The reference supplies wrist positions without individual finger targets. Results measure fit to this recording and include the effect of changing proportions.

| Mean error in mm | v1.10 | v1.11 |
| --- | ---: | ---: |
| Female leader, left wrist | 83.88 | 72.28 |
| Female leader, right wrist | 82.57 | 72.71 |
| Female follower, left wrist | 0.71 | 0.43 |
| Female follower, right wrist | 40.45 | 35.66 |
| Elbows, both roles and rigs | 70.15 | 51.79 |
| Wrists, both roles and rigs | 50.89 | 47.18 |
| All 14 landmarks | 35.51 | 32.43 |

Two individual wrist errors increased on the male rig. The leader's left wrist went from 40.41 to 43.53 mm and the follower's right wrist from 84.13 to 88.29 mm. Mean wrist error on the male rig went from 49.87 to 49.10 mm.

## Mesh tests

All 44,246 paired poses were screened. At least one pair of toe joints came within 290 mm in 8,425 poses. For those poses we reconstructed weighted toe vertices with Unity bone transforms and tested triangles touching vertices assigned primarily to joints 39, 40, 73 or 74. The number of poses with crossing toe triangles dropped from 210 to zero. The test only covers these toe regions on the stock meshes.

A separate [body mesh test](partner-checks.md) on frames 8200–9199 in both role orders found zero crossing pairs in 2,000 poses. The full body test does not cover the rest of the recording. Neither test checks interpolation, self-contact, clothing, hair or complete containment. Clearance does not prove a continuous grip or a stationary support foot.

The measurement archive includes old and new landmark summaries, current per-frame errors, role and rig breakdowns, both toe scans and triangle counts for the extended excerpt and render samples. A zero in narrow_phase indicates distance screening only. Role 0 has the male leader. Role 1 has the female leader. The recording, converted tracks and local comparison video are excluded from the release.
