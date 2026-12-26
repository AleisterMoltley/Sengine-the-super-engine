# Breaking, tennis and squirrel climbing

[Watch the Unity comparison](videos/motion-lab.mp4) · [Full resolution](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.16.0/Sengine-Motion-Lab.mp4) · [Measurements](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.16.0/Sengine-Motion-Lab-Measurements.zip)

The 59-second reel shows selected intervals from both stock Impact prefabs and the red squirrel. The measurements cover whole takes. All scenes were rendered in Unity. Playback speeds vary for inspection. German captions label the two panels.

| Start | What to watch |
|---|---|
| 0:00 | The old support exercise beside the new default rotation. These are different movements. |
| 0:04 | Rotation, helicopter, handstand kicks and footwork. A lit dot means that part of the body comes within 14 mm of the floor at the nearest 240 Hz sample. |
| 0:31 | Two different elbow profiles on the same right-handed drive. Both work on either prefab. |
| 0:35 | Drive and topspin, then slice and volley. The amber trace follows the modeled center of the string bed. The timing mark is a nominal event. |
| 0:43 | Side-by-side ascent and headfirst descent at half speed. Negative clearance indicates that the mesh crosses the cylinder. |

## Floorwork

Use a stock Impact prefab at uniform scale on an unobstructed level floor. Give the dancer room to travel. Disable competing pose writers and clear external wrist and ankle targets. Add **AxisActivity** and select **Breaking**. Choose the sequence before playback.

```csharp
using Axis75.Gameplay;

static float StartKicks(AxisActivity player)
{
    player.breakingStyle = AxisActivity.BreakStyle.HandstandKicks;
    player.Play(AxisActivity.Move.Breaking);
    return player.ClipDuration(AxisActivity.Move.Breaking);
}
```

The four traveling sequences play once, even when Loop is checked. Call `Play` to restart. For scrubbing, use `Sample(Move.Breaking, phase)` with phase between 0 and 1. The static `Duration` describes the default rotation. Use `ClipDuration` on the instance for a selected take. To retain the v1.15 cycle choose **SupportDrill** (2.4 s). An assigned wrist or ankle override also selects this drill. The separate **AxisPerformance** Breaking take uses the revised rotation.

| BreakStyle | Source | Frames per rig at 120 Hz | Mean flexion error | Minimum floor gap across rigs | Mean landmark distance M / F |
|---|---|---:|---:|---:|---:|
| Rotation | 90_28 | 770 | 0.073° | 1.35 mm | 68.6 / 63.8 mm |
| Helicopter | 85_08 | 1,016 | 0.073° | 0.91 mm | 87.4 / 81.2 mm |
| HandstandKicks | 85_05 | 1,634 | 0.755° | 1.58 mm | 82.4 / 76.6 mm |
| Footwork | 85_04 | 2,555 | 0.270° | 0.64 mm | 90.9 / 84.4 mm |

We inspected five more [CMU subject 85 takes](https://mocap.cs.cmu.edu/search.php?subjectnumber=85). The first three selected from that set are 04, 05 and 08. Takes 10 and 12 remained review material. The [subject 90 take](https://mocap.cs.cmu.edu/search.php?subjectnumber=90) contains a floor rotation with airborne legs. The old audit called frames 350–665 a six-step. We withdrew that label. Footwork is the separate FancyFootWork take. Neither sequence is a prescribed six-step lesson.

**What the errors mean.** The clips use the source rotations after axis conversion, removal of the reference pose, limb alignment, filtering, knee limits and contact corrections. We spread palm alignment across the forearm and wrist. Floor offsets were baked separately for both meshes. We compare the two elbow and two knee flexion curves to the same source at matching times, then average the absolute differences. This measures retargeting fidelity. It is not an independent test of dance technique. The 33.80° comparison in v1.15 measured a different support drill. The new rotation measures 0.13° in the corresponding window. The full-take landmark column uses 14 joint centers relative to the midpoint of the two hips, after scaling the reference by leg length. Differences in joint definitions and proportions remain.

**Hands and floor.** The floor check sampled deformed Body vertices at 240 Hz, including each midpoint between native samples. Across 23,892 poses the lowest point stayed at least 0.64 mm above the plane. Positive values can include flight. They do not prove continuous weight transfer. Peak local wrist rotation reached 89.24° in the handstand. In the slow support intervals of that take, horizontal wrist motion fell from 1.23–1.33 to 0.38–0.49 mm per native sample across the four hands. Mean hand clearance fell from 5.78–6.68 to 2.27–2.56 mm. Flexion error rose from 0.10° to 0.76°. This compares the initial and final retargeting of 85_05 within this release. We used the same mask for both, frames 500–1128 and initial horizontal speed below 0.31 m/s with a three-sample Gaussian derivative. These geometry checks exclude forces, hair, clothing and arbitrary surfaces.

## Right-handed tennis returns

Add **AxisActivity** and optionally **AxisGripDemo**. Select **Forehand** and choose a **Forehand Style**. Keep the settings fixed during the swing. With your own racket read `RacketGrip` after sampling, while `HasRightGrip` is true. Local +Z follows the shaft and −Y is the hitting face normal. The default handle radius is 16 mm. See the [equipment guide](performance.md#hold-a-prop) for external sockets.

| Style | Motion | Vertical racket-center speed M / F at phase 0.60 |
|---|---|---:|
| Drive | Standard low-to-high return | +3.98 / +3.87 m/s |
| Topspin | Steeper rising path | +6.06 / +5.92 m/s |
| Slice | Open face with a descending path | −1.09 / −1.10 m/s |
| Volley | Short preparation, higher head and shorter punch | −0.28 / −0.25 m/s |

These are game outputs for the default grip and zero compactness. Speeds are centered differences at the nominal drive of a 1.48 s return. We used eleven [THETIS Kinect skeleton videos](https://github.com/THETIS-dataset/dataset/tree/main/VIDEO_Skelet3D) for visual comparison of flat, open-stance, slice and volley movements. Rendered video served as qualitative evidence only. The [forehand mechanics review](https://pmc.ncbi.nlm.nih.gov/articles/PMC3761830/) and [spin kinematics study](https://pubmed.ncbi.nlm.nih.gov/9040900/) informed the drive and steeper topspin cue. Racket orientation, finger placement and the timing of ball contact are authored. The source skeletons lack the corresponding markers. Ball dynamics and on-court positioning belong to the game.

### Fit an individual drive

Use `compactForehand` for a single control. To customize a player's drive, enable **Swing Fit** and enter six elbow flexions in degrees. A straight elbow is 0°. The profile overrides compactness. The two optional vectors bias the shoulder-to-wrist direction in player space only for Drive. Zero vectors leave the standard path in place. The shoulder transform is now set before solving reach.

```csharp
static void ReturnDrive(AxisActivity player)
{
    player.forehandStyle = AxisActivity.ForehandStyle.Drive;
    player.swingFit = new AxisActivity.SwingFit {
        enabled = true, ready = 82, load = 95, drop = 60,
        strike = 54, follow = 74, finish = 88
    };
    player.Play(AxisActivity.Move.Forehand);
}
```

Alternatively use [fit_swing.py](../Tools/MotionLab/fit_swing.py) with Python 3 and your own right-handed captures. Supply one player per CSV. Use a constant player frame (+X right, +Y up, +Z forward), consistent length units and a sample every 10 ms. For each distinct swing ID include every integer offset from −88 through +59, with zero at the hip-relative wrist speed peak. Use this header.

```csv
swing,offset_cs,shoulder_x,shoulder_y,shoulder_z,elbow_x,elbow_y,elbow_z,wrist_x,wrist_y,wrist_z
```

```sh
python3 Tools/MotionLab/fit_swing.py returns.csv > player.json
```

Import the JSON as a Unity TextAsset. Assign `player.swingFit = UnityEngine.JsonUtility.FromJson<AxisActivity.SwingFit>(profile.text)` before playing the drive. The tool takes median angles over six windows and median direction components at −400 and +320 ms. It clips angle targets to the rig's supported ranges. Disable Swing Fit when switching to an uncalibrated style.

### What improved on the recordings

Using the [Caldas event detector and coordinate convention](motion-audit.md#try-it-in-unity), we found 142 events in 18 files at 100 Hz. For each file with at least two events, we used the first half rounded down for calibration. Test events started at least 148 samples after the last calibration peak. This gave 66 fit and 75 evaluation swings across 17 files. The single-event file contributes no paired measurement. Repeated test swings can overlap. The 75 are separate from the individual fitting step. Earlier work on the common stroke already used the full collection.

| Equal-weight mean over 75 test swings | v1.15 default | v1.16 fitted Drive | Improved swings |
|---|---:|---:|---:|
| Right elbow flexion error | 13.01° | 9.01° | 59 |
| Right wrist distance | 36.54% | 33.27% | 61 |
| Mean 14-landmark distance | 19.44% | 19.12% | 59 |

Distances are percentages of leg length after hip translation and heading alignment. Results round to the same values for the two rigs. We count each swing once. Elbow error improved on average in 13 of the 17 files. Review each fitted player before shipping. The default or compact version can fit a particular swing better.

We also ran 26 settings per rig at 241 phases each. At 61 phases per setting we checked the deformed body against the floor and a 102 mm section of the cylindrical grip. Every check found at least 146 vertices within 3 mm and positive minimum radial clearance. The support ankle moved less than 0.01 mm. These checks cover the tested values and grip guide geometry.

## Red squirrel

Use the Squirrel prefab with a vertical cylinder. Its axis passes through the supplied anchor. Use a yaw-only rotation and a world radius of `actor.TrunkRadius` (about 110 mm on the stock animal). Set `actor.move = true`. With automatic playback enabled the actor ticks itself. Otherwise call `actor.Tick(deltaTime)` once per update.

```csharp
using Sengine.Wildlife;
using UnityEngine;

static bool Climb(WildActor actor, Vector3 center, bool descend)
{
    actor.move = true;
    var mode = descend ? WildActor.Behaviour.Descend : WildActor.Behaviour.Ascend;
    return actor.BeginMotion(mode, center, Quaternion.identity);
}
```

The solver places the pad on the cylindrical surface, derives the wrist or hock from the contact orientation, then solves the two proximal segments. Descent turns the hind paws upward. The approach follows [red squirrel X-ray kinematics on slopes](https://pubmed.ncbi.nlm.nih.gov/21753049/), [field and lab observations](https://pubmed.ncbi.nlm.nih.gov/30369092/) and [observations of foot reversal](https://www.wildlifeonline.me.uk/animals/article/squirrel-behaviour-locomotion). The sloped-branch study examined 30° and 60° supports. This vertical climb is procedural. We found no matching vertical 3D capture for direct fitting.

| Direction | Peak local joint change at 60 Hz | Minimum signed clearance |
|---|---:|---:|
| Ascent | 48.37° → 16.16° | −27.89 → +0.37 mm |
| Headfirst descent | 43.89° → 17.72° | −31.99 → +0.37 mm |

Each version used 361 poses in each direction and 173,418 deformed vertices per pose. Stance-region clearance on the new rig ranged from 0.37 to 1.45 mm. The measurement uses the cylinder, including wrist and hock regions of the mesh. It excludes decorative bark, tilted or irregular trunks, claw forces and fur dynamics. A translated, yawed test also checks for continuous support and abrupt joint changes.

## Recheck the results

After importing the package in Unity 6000.3.21f1 Built-in, run **Tools → Sengine → Check human activities** and the wildlife test `Sengine.Wildlife.ImportWild.Test`. The fresh project passed all nine editor suites. Download the [measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.16.0/Sengine-Motion-Lab-Measurements.zip) and run the following command from a repository checkout.

```sh
python3 Tools/MotionLab/check.py Sengine-Motion-Lab-Measurements.zip
```

The script verifies the exported values and recomputes the summary comparisons. It does not rerun the original captures. The archive includes the two scripts as well.

- `breaking.csv` lists take-level errors. The old-window field only applies to 90_28. `floor.csv` gives the five regional minima at 240 Hz, grouped by the strongest bone weight. `support.csv` compares the two handstand passes.
- `fit.csv` pairs old and fitted errors by recording and swing. `swings.csv` uses settings 0–7 for the four styles in table order, regular then compact. Settings 8–25 use the file-specific profiles with a pooled fallback in the unscored slot.
- `trunk.csv` contains signed distances and peak joint changes at 60 Hz. `ImportAudit.status` lists the nine Unity exit codes.

The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217. We used [converted BVH data](https://github.com/una-dinosauria/cmu-mocap/tree/09a07f54f3bbb58797325f009282d0b2048a2871/data/085). [Pulgarin-Giraldo et al.](https://doi.org/10.1007/978-3-319-52277-7_38) provided the [Caldas data](https://github.com/jdpulgarin/Tennis-MoCap). The normalized tennis comparison summaries are adaptations under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). The archive contains no original capture files or third-party footage.
