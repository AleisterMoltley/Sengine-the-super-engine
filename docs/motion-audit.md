# Motion audit and sports grips

See [v1.16 floorwork, tennis profiles and climbing](motion-lab.md) for the current Breaking default, the corrected 90_28 description and the new contact measurements.

[Watch both Unity rigs](videos/motion-audit.mp4) · [Per-action results](motion-audit.csv) · [Measurements](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.15.0/Sengine-Motion-Audit-Measurements.zip) · [Check the numbers](../Tools/MotionAudit/check.py)

Version 1.15.0 compares both default Impact prefabs with v1.14.0. The video follows a right-handed return from two camera angles, then shows both grips and a compact return. The lower traces plot flexion in degrees against normalized time. The amber line is the previous version, green is the current one and white is the reference when available. The compact chapter compares regular and compact settings on the same nine swings. Straight limbs read zero.

## Try it in Unity

1. Place an Impact prefab at uniform scale on level ground. Add **AxisActivity** and optional **AxisGripDemo**. Disable other pose writers. Select **Forehand**, **Cycle**, **Golf**, **Drive** or **Motorcycle**.
2. Start with the default 16 mm handle radius. Set `compactForehand` between 0 and 1 before the return and hold it constant through the finish. This changes elbow flexion and the orientation of the racket in the grip. The default is 0.
3. For a custom racket set the pivot in the middle of the gripping hand. Local +Z points along the shaft toward the hoop. Local −Y is the hitting face normal. Read the pose after AxisActivity, which runs at order 90. Leave external wrist and handle inputs empty for automatic strokes.

```csharp
using Axis75.Gameplay;
using UnityEngine;

[DefaultExecutionOrder(95)]
public sealed class FollowRacket : MonoBehaviour {
    public AxisActivity player;
    public Transform racket;
    void LateUpdate() {
        if (player.action != AxisActivity.Move.Forehand ||
            player.Blocked || !player.HasRightGrip) return;
        Pose grip = player.RacketGrip;
        racket.SetPositionAndRotation(grip.position, grip.rotation);
    }
}
```

For manual playback call `Sample`, then `AxisGripDemo.Refresh(move)` when displaying guides. The nominal drive is at `AxisActivity.ForehandDrive` (0.60 of a 1.48 s stroke). The default stroke plants the forward ankle and lifts and recovers the rear foot. Supply root travel, court positioning and ball interaction in the game. For a bike read `LeftPedal` and `RightPedal` after a successful Cycle sample. Their midpoint is the crank center. Only use the contacts while the corresponding action is active. The bike, car and motorcycle guides illustrate contact frames without simulating vehicles.

## Measurements

| Measurement | 1.14 | 1.15 | Interpretation |
| --- | ---: | ---: | --- |
| Tennis, right elbow | 37.65° | 12.64° | Mean absolute flexion error over 142 windows |
| Tennis, 14 landmarks | 23.20% | 19.48% | Mean positional distance in units of leg length |
| Tennis, right wrist | 45.50% | 36.73% | Same distance for a single landmark |
| Racket face tilt | 67.35° | 1.34° | Absolute tilt from vertical at the nominal drive |
| Racket center, forward | −0.38 m/s | 10.73 / 10.34 m/s | Male / female, center 396 mm beyond the grip |
| Cycling knee curve | 32.42° | 5.00° | Both sides, nine recording-level curves |
| Steering wrist | 46.66° | 28.32° | Peak angle between hand axis and forearm |
| Motorcycle wrist | 41.95° | 23.22° | Same angle on the handlebar |
| Golf wrist | 54.94° | 40.88° | Same angle on the shared shaft |

**Tennis.** The [Caldas recordings](https://github.com/jdpulgarin/Tennis-MoCap/tree/9af88bb4df4e78b22127719744fdca993ced2733) contain 100 Hz skeletons. We analyzed 18 forehand files. Events are local peaks of smoothed hip-relative right wrist speed, separated by at least 0.95 s, with at least 3 m/s speed and 2.6 m/s prominence. Each window runs from 880 ms before the peak to 590 ms after it in 10 ms steps. The detector requires 950 ms before and 900 ms after the peak for heading estimation. Repeated windows can overlap. The peak is a timing proxy. There are no measured ball, finger or racket markers in this comparison.

We reflect X to match the rig, subtract hip translation, align the mean hip and shoulder axis over the outer 28 and 20 samples of the longer window and scale by hip–knee plus knee–ankle length. We compare neck, head and six joints on each side from shoulder to wrist and hip to ankle. Every window has equal weight. No dynamic time warping or best-pose selection is applied. These are calibration results on the material used to design the motion. Differences in stance, individual proportions and timing remain substantial, especially at the wrist.

The default reduces mean 14-landmark distance in all 18 files and right elbow error in 17. In recording 16 (zero based), elbow error rises from 18.99° to 27.02°. On those nine swings the compact option scores 8.94°. The optional result is excluded from the default averages. In the [rally footage](https://github.com/abdullahtarek/tennis_analysis/blob/main/input_videos/input_video.mp4), 5.32–6.52 s shows preparation, the free arm and recovery. Our exercise isolates the stroke. The fixed bevel offset, thumb opposition and slight index separation are authored. The [forehand review](https://pmc.ncbi.nlm.nih.gov/articles/PMC3761830/) and [racket kinematics study](https://pmc.ncbi.nlm.nih.gov/articles/PMC5721180/) informed the upward path and near-vertical string bed. The guide moves upward at 3.99 / 3.88 m/s at the drive. The test measures geometry only.

**Grip and support.** At 61 phases per action on both prefabs the audit checks the central 102 mm of each active grip. All 1,098 checks have at least one body vertex within 3 mm of the cylinder and none more than 2 mm inside. The peak anchor residual is under 0.001 mm. These thresholds do not exclude every triangle intersection or measure force, friction, pressure or tendon load. The stock forehand support ankle travels less than 0.001 mm in the in-place test. This is separate from shoe rotation, floor clearance and world-space locomotion.

**Cycling.** [Smart Cyclo](https://zenodo.org/records/10668611) provided nine recordings with usable leg chains. We detect consecutive knee flexion maxima and retain 13,845 individual leg cycles between 0.56 and 1.05 seconds. Each side is resampled at 241 points per cycle, then reduced to its median. We average both sides per recording. The simulated left side is shifted by half a turn. Curve error falls in all nine recordings. Minimum simulated flexion changes from about 72° to 28°. This is a fixed-fit gesture without rider-specific seat or crank adjustment.

**Other actions.** The [CMU windows](angle-comparison.csv) supply four-angle reference curves for both elbows and knees. Mean absolute error across 241 normalized samples falls from 5.11° to 3.62° in golf, 21.98° to 8.69° in JabCross, 15.42° to 4.28° in Reach, 14.70° to 9.76° in HighFive, 3.14° to 2.80° in Jump and 8.93° to 8.87° in Drive. Several are proxies. The source high five travels and the driving source is a gesture. A lower curve error can coexist with a higher peak-angle error, as in golf and HighFive. The [reference footage](human-activities.md#reference-comparisons) also illustrates the swing, six-step, guard return and partner frame. The short Breaking support drill still differs by 33.80° from the 90_28 floor rotation window. Use the recorded Breaking take for a longer sequence. The guarded walk proxy remains at 12.66°.

**Recorded performances.** We reran 12 [CMU](performance.md) and two [VISGRAF](tango-grip.md) tracks on both models. All 112,074 actor frames are included, with no change to the rounded whole-body results from 1.14. The ZIP reports 14 distances after matching leg length and subtracting the hip midpoint, plus trunk, head and pelvis-path errors. The local Tango import and included choreography are separate. The comparison measures retargeting on the same source movements. It cannot establish independent real-world accuracy.

## Technical coverage

| Runs | Scope | What was tested |
| ---: | --- | --- |
| 48 | 16 AxisActivity moves and 8 base rig actions on two models | 241 phases each, including idle, locomotion, crouch, rig jump, wave and thumbs up |
| 6 | Hurdle, Trip and Impact on both models | 361 frames per clip, floor position and local joint rotation |
| 20 | Ten speech shapes on both heads | Gaze sweep and blink with each shape |
| 18 | Nine restricted body zones on both rigs | Guarded walk with a 0.55 load |
| 504 | 36 equipment profiles on two rigs | Hold, aim, fire, reload, walk, run and crouch |
| 200 | 40 dog and cat profiles | Five gaits per profile |
| 71 | Twelve wildlife rigs | Four pace settings each and 23 supported behaviours |

The last six rows cover 116,379 samples. The separate clip scan checked 151 native clips for finite keys, nonempty curves and positive duration. The tests sample fixed settings. They do not exhaust arbitrary blends, body sliders, collisions, injury combinations or runtime frame rates.

**Stunts.** Smoothing high local rotation spikes initially put a fingertip about 21 mm below the plane. The corrected upper arm now clears the floor. The maximum inter-frame change over a 120 Hz Trip falls from 100.65° to 31.80° and Impact from 71.76° to 27.11°. All 2,166 current keyframes clear the plane, with a minimum of 0.153 mm. We also checked the intermediate Trip and Impact poses at 480 Hz. This check covers the body skin on a level plane.

**Wildlife.** The limb solver damps corrections near short levers and stops early near the target. We kept the original gull and penguin weighting after stronger damping increased their endpoint residuals. The maximum local step over the sampled 60 Hz runs falls from 123.15° to 25.64° on the horse, 103.02° to 48.37° on the squirrel and 61.15° to 22.69° on the baboon. The squirrel still shows the largest step during ascent. The solver CSV measures the distance from an IK endpoint to its requested target in thousandths of rig height. A zero also occurs when an action never calls this solver, such as swimming. This diagnostic is separate from ground penetration and stance sliding.

The clean Unity 6000.3.21f1 Built-in import ran nine suites, including 84 wildlife trials, 102 jumps, 44 stair profiles and eight human recoveries. All 632 asset payloads matched the source files byte for byte. Unity skipped five empty-folder metadata files. The [editor checks](../Assets/Axis75Impact/Editor/ActivityChecks.cs) cover five forehand settings, the direction and tilt of the racket, support ankle stability, wrist angle and crank geometry. Animal gait, facial motion, injuries, control inputs and secondary hair and feather motion have no independent matched motion capture here. The restriction values are game parameters. Clinical outcomes, tissue forces, hydrodynamics and vehicle impacts require separate validation.

## Reference map

The questions below guided inspection. The links provide context for the individual phases. Only the datasets named in the measurements section were used for numerical motion matching.

| Motion family | What to inspect | References |
| --- | --- | --- |
| Walk, run, idle, crouch and stairs | Stance, crouch depth, support changes and swing clearance. | [gait mechanics](https://pmc.ncbi.nlm.nih.gov/articles/PMC7805771/) · [crouch walking](https://pubmed.ncbi.nlm.nih.gov/37606347/) · [stair ascent and descent](https://pubmed.ncbi.nlm.nih.gov/11809579/) |
| Forehand | Load, unit turn, lag, upward drive, follow-through and recovery. Inspect the index and opposing thumb separately from the string plane. | [USTA](https://www.usta.com/en/home/improve/tips-and-instruction/national/learning-the-basics--forehand.html) · [grip reference](https://ushsta.org/grip-basics/) · [forehand mechanics](https://pmc.ncbi.nlm.nih.gov/articles/PMC3761830/) · [racket path](https://pmc.ncbi.nlm.nih.gov/articles/PMC5721180/) |
| Golf | Pelvis and thorax sequence, shaft direction and grip spacing. | [pelvis rotation](https://pmc.ncbi.nlm.nih.gov/articles/PMC3362989/) · [swing review](https://www.mdpi.com/2075-4663/10/6/91) |
| Car, motorcycle and bicycle | Keep the hand frame relative to the rim or bar. Check knee flexion over a complete revolution. | [steering](https://www.sciencedirect.com/science/article/pii/S1369847813000788) · [rider posture](https://www.sciencedirect.com/science/article/pii/S0169814121000536) · [pedalling](https://www.sciencedirect.com/science/article/pii/S0021929022001555) · [Smart Cyclo](https://zenodo.org/records/10668611) |
| Reaching, scratching, waving and thumbs up | Shoulder elevation, elbow bend and return. No direct finger trace. | [upper limb ranges](https://pubmed.ncbi.nlm.nih.gov/17882121/) · [daily tasks](https://pubmed.ncbi.nlm.nih.gov/15890439/) · [finger motion](https://www.sciencedirect.com/science/article/abs/pii/S0169814110000995) |
| High five and handshake | Separate approach, presentation, contact and release. The high five here is solo. | [joint actions](https://escholarship.org/uc/item/10s2k81t) · [handshake phases](https://pmc.ncbi.nlm.nih.gov/articles/PMC8996188/) |
| Turn, Tango, Salsa and Breaking | Distinguish stepping, partner frames and alternating hand support from short solo drills. | [VISGRAF](https://app.visgraf.impa.br/database/mocap/tango/) · [Cuban motion](https://link.springer.com/article/10.1007/s42978-024-00312-w) · [breaking elements](https://www.redbull.com/us-en/understand-the-basic-elements-of-breaking) · [CMU](https://mocap.cs.cmu.edu/) |
| JabCross and BowStance | Compare extension and return to guard. The stance is a single form. | [punch sequence](https://pmc.ncbi.nlm.nih.gov/articles/PMC3635904/) · [IWUF](https://www.iwuf.org/xhimg/soft/250521/Evaluation-of-Routine-Movement-Specifications-and-Overall-Performance%28Taijiquan-and-Taijishan%29.pdf#page=11) |
| Jump, hurdles, slips and falls | Inspect take-off, clearance, reach, impact, slide and protective response separately. | [arm swing](https://pmc.ncbi.nlm.nih.gov/articles/PMC11368957/) · [obstacles](https://pubmed.ncbi.nlm.nih.gov/37637222/) · [landings](https://pubmed.ncbi.nlm.nih.gov/32269644/) · [slips](https://pmc.ncbi.nlm.nih.gov/articles/PMC8355080/) · [protective movement](https://pubmed.ncbi.nlm.nih.gov/9596532/) |
| Recovery, free fall and diving | Review transfer to support, air posture and underwater undulation in their own environments. | [rising](https://pubmed.ncbi.nlm.nih.gov/3340655/) · [balance loss](https://pmc.ncbi.nlm.nih.gov/articles/PMC6398340/) · [USPA](https://www.uspa.org/LinkClick.aspx?fileticket=KMkbZSbEhtQ%3D&portalid=0#page=19) · [dolphin kick](https://pmc.ncbi.nlm.nih.gov/articles/PMC9051435/) |
| Limp, guarding and injury restrictions | Compare shorter support and altered trunk use. This is a gameplay response model. | [gait changes](https://pmc.ncbi.nlm.nih.gov/articles/PMC10308978/) · [experimental trunk pain](https://pubmed.ncbi.nlm.nih.gov/15234478/) |
| Equipment and carry | Test two-hand anchoring and locomotion overlays separately. | [carriage and gait](https://pubmed.ncbi.nlm.nih.gov/18484397/) · [hand IK](https://dev.epicgames.com/documentation/unreal-engine/animation-blueprint-hand-ik-retargeting-in-unreal-engine) |
| Gaze, blink, speech shapes, hair and feathers | Check transitions. Strand dynamics, speech intelligibility and feather loads need separate validation. | [gaze](https://pmc.ncbi.nlm.nih.gov/articles/PMC5082391/) · [visemes](https://la.disneyresearch.com/wp-content/uploads/project_visemes_sca20121.pdf#page=3) · [hair dynamics](https://www.sciencedirect.com/science/article/pii/S1524070320300217) · [passive feather deflection](https://pubmed.ncbi.nlm.nih.gov/32470956/) |
| Dog and cat | Adapt foot timing and clearance to tread height and support changes. | [canine stair ascent](https://pubmed.ncbi.nlm.nih.gov/21243173/) · [adjusted feline placement](https://pubmed.ncbi.nlm.nih.gov/29995599/) |
| Horse and squirrel | Check limb sequence and distal joints on the horse. Watch short wrist chains during ascent and descent. | [IFCE gaits](https://equipedia.ifce.fr/en/equipedia-the-universe-of-the-horse-ifce/equestrian-instruction-and-teaching/didactics-and-equestrian-techniques/interdisciplinary-principles/the-horses-gaits-definitions-and-figures) · [gallop](https://pmc.ncbi.nlm.nih.gov/articles/PMC2696142/) · [inclined branches](https://pubmed.ncbi.nlm.nih.gov/21753049/) · [tree locomotion](https://www.wildlifeonline.me.uk/animals/article/squirrel-behaviour-locomotion) |
| Gorilla, baboon and orangutan | Differentiate knuckle support, quadrupedal walking and suspended traversal. | [knuckle walking](https://onlinelibrary.wiley.com/doi/10.1002/ajpa.1330260207) · [baboon gait](https://pubmed.ncbi.nlm.nih.gov/34292320/) · [ape locomotion](https://semliki.lab.iu.edu/research/PDFs/HuntCognitiveDemands.pdf#page=14) |
| Gull, parrot and penguin | Separate flight, beak-assisted climbing and short-stride terrestrial support. | [wing morphing](https://pubmed.ncbi.nlm.nih.gov/30958156/) · [beak support](https://pmc.ncbi.nlm.nih.gov/articles/PMC9115034/) · [walking speed](https://pubmed.ncbi.nlm.nih.gov/26427338/) |
| Orca, dolphin, shark and minnow | Distinguish vertical fluke motion from lateral tail beats. Inspect surface events and fast starts separately. | [surface behaviour](https://digital.lib.washington.edu/server/api/core/bitstreams/df31b3b1-9bfb-4cd8-bfe4-8575a3889cd5/content#page=5) · [fluke propulsion](https://pubmed.ncbi.nlm.nih.gov/38380513/) · [tail beats](https://dlnr.hawaii.gov/sharks/anatomy/fins-Swimming/) · [C-start](https://pubmed.ncbi.nlm.nih.gov/31315925/) |

## Reproduce the checks

Use **Tools → Sengine → Check human activities** in a clean import. To verify the published summary with the Python standard library run the following command at the repository root.

```sh
python3 Tools/MotionAudit/check.py Sengine-Motion-Audit-Measurements.zip
```

The [optional measurement scripts](../Tools/MotionAudit) are outside Assets. Copy them into an Editor folder of a disposable test project and launch Unity in batch mode. Set the environment variable `DUMP` to an absolute, writable output prefix. The samplers open a blank scene. `Measure.Run` writes actions.bin and contact.csv under the prefix, with one little-endian float32 record per sample. Each record contains 75 world positions, world rotations and local rotations in joint order (XYZ, XYZW, XYZW per joint), the two grip poses, grip radius, reach residual and blocked flag. The order is male then female, 24 actions and 241 phases each. `ExtensionCheck.Run` writes the extended CSV at the prefix plus .csv. `FloorSample.Run` also requires the v1.14.0 Trip and Impact assets under Assets/Prior with new metadata. Run each with a separate prefix. The published subframe check used the same skin traversal at four times the frame rate.

**Reading the ZIP.** The baseline and current folders contain the two builds. Empty fields denote unavailable measurements. Only grip rows use anchor, touch and inside counts. Only the Prop category has a measured max_anchor_mm in the extended tables. Negative grip_depth_mm in scores means positive minimum clearance. Local steps are rotations per sample, so compare only like-for-like rates. The highest local step can occur on different bones between builds. In styles.csv, baseline means 1.14, latest means the 1.15 default and compact is the 1.15 endpoint. File indices are zero based. The frames file contains distances and angle errors, without captured coordinates.

**Sources and rights.** [Pulgarin-Giraldo et al. (2017)](https://doi.org/10.1007/978-3-319-52277-7_38) provided the [Caldas tennis data](https://github.com/jdpulgarin/Tennis-MoCap). The event summaries and tennis reference curves use normalized and aggregated measurements under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). [Kyriakou et al., Dataset of Motion Capture of Cyclists](https://zenodo.org/records/10668611) supplied the cycling data under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), resampled and aggregated here. The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217. See [VISGRAF](https://app.visgraf.impa.br/database/mocap/tango/) for the separate paired source. The reel shows original Unity renders. No source footage or raw motion capture files are in the measurements.
