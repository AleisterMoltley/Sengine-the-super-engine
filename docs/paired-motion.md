# Partner motion in Sengine 1.5

This page documents 1.5. See the [current contact guide](contacts.md) for updated measurements, grip anchors and the new track format.

## Play the eight-count tango

Place both Axis75Impact prefabs at the same origin and facing the same way on level ground. Add one AxisPerformance to the first actor, assign the other AxisRig as partner and leave both Tango text assets empty. Disable competing pose controllers. Select Tango and press Play, or call the following after assigning the references.

```csharp
performance.partner = secondRig;
performance.Play(Axis75.Gameplay.AxisPerformance.Take.Tango);
```

Swap the actors to switch roles. The included eight-second sequence is authored choreography with alternating foot plants, a turn and a shared hand target. AxisActivity.Move.Tango is still the solo drill. The separate capture test below evaluates imported tracks. Its errors do not measure the choreography.

The partnerContacts switch enables separation along the floor between the hips. The solver checks 21 spheres per actor and splits the correction between them, capped at 18 cm at unit scale. OverlapBefore, OverlapAfter and Correction are in metres. At a 0.1 mm threshold the solver resolved 197 of 1,922 paired tango samples and 15 of 4,484 salsa samples with initial overlap. None remained above threshold immediately after separation. Subsequent arm adjustments, fingers, clothing and exact skin surfaces are outside this check. Translation can shift planted feet. Test custom shapes and extreme scales separately.

## Restrictions and recovery

Add AxisActivity to each actor before starting playback. Enable reactToDamage to interrupt paired playback when a participant exceeds the configured limits. For example, a leg or abdominal load above 0.35 interrupts tango. Arm load above 0.45 also interrupts it. Slip and ForwardFall can finish.

```csharp
activity.ApplyRestriction(Axis75.Gameplay.BodyZone.LeftShin, 0.55f);
performance.PlayGuarded(activity);
// When gameplay permits recovery
activity.RestoreCapacity(0.25f);
```

Loads accumulate up to one. RestoreCapacity subtracts from all loads. Clear resets them. Reevaluate PlayGuarded after changes to choose a new take. A moderate unilateral leg restriction selects a limp with side mirroring. Isolated abdominal loading can select the protective pose. The procedural walk handles combined loads and blocks travel at high mobility impairment. These are game parameters. The recorded limp and abdominal guarding are acted performances. Neither represents clinical evidence or a recovery timetable.

## Optional local capture

Use two synchronized 100 Hz ZXY BVHs matching the [VISGRAF tango layout](https://app.visgraf.impa.br/database/mocap/tango/). Install NumPy and SciPy in your Python environment and run from the repository root.

```sh
python3 Tools/import_tango.py lead.bvh follow.bvh Assets/LocalTango
```

Assign Tango0.bytes and Tango1.bytes to tangoLead and tangoFollow before starting Tango. Supply both tracks together. Check your rights to any recordings before distributing a build. The project includes the converter and aggregate errors. The VISGRAF tracks are excluded from the repository and Unity package. Imported motion uses the recorded arm poses without a guaranteed hand lock.

## Measurement protocol

The [results](whole-body.csv) compare both rigs in every role against forward kinematics from [CMU Graphics Lab](https://mocap.cs.cmu.edu/) captures (12 actor tracks, 120 Hz, calibration frame removed) and the two roles in VISGRAF La Yumba (22,123 declared frames each at 100 Hz). Each source is scaled once to the target leg length. Subtract the hip midpoint and compare neck, head, both shoulders, elbows, wrists, hips, knees and ankles in the same coordinate system. There is no per-frame rotation fit or time warping. Mean, p95 and maximum pool all 14 distances in millimetres. Trunk angle measures the hip midpoint to neck direction. Head orientation is copied from the capture, so its agreement is a transfer check. Pelvis path compares root displacement from frame zero independently of joint distances.

| Data set | Actor frames | Mean landmark error | Mean trunk angle error | Mean pelvis travel error |
| --- | ---: | ---: | ---: | ---: |
| CMU before trunk and travel calibration | 23,582 | 72.72 mm | 8.66° | 139.61 mm |
| CMU calibrated | 23,582 | 62.16 mm | 0.63° | 62.43 mm |
| VISGRAF first role | 44,246 | 62.88 mm | 1.19° | 104.04 mm |
| VISGRAF second role | 44,246 | 119.57 mm | 1.46° | 51.82 mm |

Both rigs contribute equally per clip. The second imported role has substantial upper-body offsets, including mean left wrist errors above 21 cm. The slip prioritizes floor clearance as the body lands. Its mean pelvis displacement error rose from 62.89 to 74.15 mm while landmark error fell from 77.59 to 73.60 mm. Limp and abdominal guarding improved in pelvis travel from 244.91 to 15.21 mm and 329.75 to 11.97 mm. These comparisons evaluate retargeting on the source performances. They do not validate finger motion, muscle dynamics, the authored dance or procedural injury blends.

## Measurement archive

The release ZIP contains before.csv (development baseline), whole-body.csv (final), frames.csv (per actor frame), pairs.csv (per pair) and video-samples.csv (sampled mesh heights and contact telemetry, including the private import). Role 0 has a male first actor. Role 1 reverses the order. Numeric rig IDs 0 and 1 denote male and female. Take IDs are 1 handshake, 2 stumble, 3 salsa, 4 turn, 5 breaking, 6 slip, 7 forward fall, 8 limp, 9 guarded abdomen, 10 choreography, 11 import and 12–15 knee, ankle, shoulder and abdominal blends. The palm metric for take 10 is the signed deviation from a 136 mm wrist spacing target. For handshake and salsa it is only meaningful during active joins. Unused channels default to zero. Minimum sampled height reached −3.64 mm in salsa. The video is an excerpt at 24 fps.
