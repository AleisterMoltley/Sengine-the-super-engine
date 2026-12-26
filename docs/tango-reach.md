# Tango wrist and body tracking in v1.13.0

## Use in Unity

Follow the [STG2 setup](arms.md) with one AxisPerformance on the leader, both local tracks, both role fits, Fit Tango Arms, Partner Contacts and floor sampling enabled. Both tracks must include joint targets. Empty tracks play the authored dance shown in the public reel.

The two palms can now rotate in opposite directions around their shared grip as the wrist targets move apart. The thumb opens to clear the opposite little finger. The free hand can deflect farther before the solver shifts the wrist. The bend calculation uses the recorded elbow direction again after the wrist position changes.

The fitted neck base uses the mean hip-to-shoulder distance over the clip. This changes the neck offset within −20% to +8% of its original height. It is constant during playback. Check collars, accessories and transitions on custom characters. The adjustment runs after support and pair separation. The [support solver](tango-support.md) and its inputs are unchanged.

## Measurements against motion capture

Each stock rig performed each role through all 22,123 samples of the [VISGRAF recording](https://app.visgraf.impa.br/database/mocap/tango/) at 100 Hz. This gives 88,492 actor samples. The [per-rig table](tango-reach.csv) uses the [same hip-relative landmark protocol](partner-checks.md) with fixed leg-length scaling. Each entry below is a mean Euclidean distance. The recording drives the solver directly. Results on this clip do not establish accuracy on unseen motion.

| Mean position error in mm | v1.12 | v1.13 |
| --- | ---: | ---: |
| Male leader, right wrist | 65.08 | 56.52 |
| Female follower, right wrist | 37.07 | 34.52 |
| All wrists | 44.59 | 41.19 |
| Both elbows | 50.60 | 47.24 |
| Leader, 14 landmarks | 31.24 | 28.81 |
| Follower, 14 landmarks | 35.12 | 30.90 |
| Both roles, 14 landmarks | 33.18 | 29.85 |

These are clip averages. During a close hold, matching the recorded wrist can place the hand inside the partner. The guard keeps clearance and can leave large residuals. The male leader's right wrist reached 147 mm error in the first local close-up. The recording contains no individual finger positions.

## Contact regression checks

The two runs produced identical sampled root and leg transforms, support weights and pivot positions. The same 896 full-weight support intervals retained less than 0.01 mm maximum horizontal anchor drift. The [toe scan](tango-contact.md) matched v1.12 across all 44,246 paired frames. It found no crossing triangles among 8,555 near poses. Drift measures the selected support point, excluding blends and other parts of the rotating foot.

The separate body mesh check found no inter-actor triangle crossings over 2,000 paired poses from frames 8200–9199 or the 786 standard render samples. It excludes self-contact, clothing, hair, containment, exact coplanar contact and interpolation. The median nearest distance between vertices of the grip hands increased from 6.55 to 8.45 mm over 400 matching samples including releases. The [v1.14 review](tango-grip.md) corrected the earlier 7.80 mm figure, which came from the larger 2,000-pose window. The distance is approximate and does not prove continuous palm contact.

The measurement ZIP includes per-frame errors, summaries, support windows, toe tests, grip vertex distances and triangle counts. Role 0 has the male leader. Role 1 has the female leader. The public clip shows the original choreography and a separate results card. The source recording, converted tracks and local comparison video are excluded from the release.
