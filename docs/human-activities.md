# Human activity prototype

See [v1.16 floorwork, tennis profiles and climbing](motion-lab.md) for the current Breaking default, the corrected 90_28 description and the new contact measurements.

This page describes the v1.3.0 baseline. See the [v1.15 motion audit](motion-audit.md) for updated measurements, grip axes and footwork. See [v1.4.0 grip targets and recorded takes](performance.md) for updated instructions. Add **AxisActivity** to the root of either Impact prefab in an empty scene. Press Play and select an action. Use one pose writer at a time. Disable other action players, weapon animation and independent movement controllers when sampling in place. Use a uniform scale. Provide a floor collider for physical falls.

```csharp
using Axis75.Gameplay;
using UnityEngine;

public class SwingExample : MonoBehaviour {
    void Start() {
        var player = GetComponent<AxisActivity>();
        player.loop = false;
        player.Play(AxisActivity.Move.Golf);
    }
}
```

For deterministic previews call Sample(move, normalizedPhase) with the action field Off and AxisRig.playAutomatically disabled. Wrist and ankle overrides take world-space joint frames, not surface points. Attach them to moving controls or partner targets. Inspect MaxReachError in metres and WorstJoint. Rotation overrides must be calibrated for the skeleton. External targets can violate joint limits. The actor owns no props, partner, ball or vehicle dynamics.

Jump is an in-place visual arc. DolphinDive is an underwater kick. FreeFall is an airborne pose cycle. Your controller moves the root. Call ReleaseToGravity(worldVelocity) once on an active Impact prefab to give its ragdoll the incoming velocity. Test collision layers, fixed steps and recovery policy in your scene. High-speed landing, water entry, impact injury and survival are not predicted.

Damageable health loss adjusts left and right shoulder, grip, knee or ankle loads. Shield absorption alone does not count. ResetLife or Clear resets these values. GuardedWalk reports TravelSpeed for the host controller. Blocked requests a protective stance. Other controllers must respect that flag. No injury effect is applied outside this component's actions. Thresholds and zone mappings are game tuning. They cannot diagnose tissue damage or determine safe activity.

## Reference comparisons

- [Golf slow motion](https://commons.wikimedia.org/wiki/File:Manpracticinggolfswing-slowmotion-2021-3-24.webm) shows low address, backswing, rotation and a high finish. The procedural swing compresses timing. No club or measured ball contact.
- [Tennis rally](https://github.com/abdullahtarek/tennis_analysis/blob/main/input_videos/input_video.mp4) shows a moving return and recovery steps. The [forehand review](https://pubmed.ncbi.nlm.nih.gov/24149800/) informs the trunk turn. The sample isolates a right-handed stroke with fixed feet.
- [Tango footage](https://commons.wikimedia.org/wiki/File:Tango_Dancing_at_the_Ambassadors_Reception.webm) and [six-step](https://commons.wikimedia.org/wiki/File:6-step_example.webm) informed the maintained frame and alternating support respectively. Tango is a solo weight transfer. Breaking is a support drill without a full six-step.
- [Boxing](https://commons.wikimedia.org/wiki/File:CampeaoDeBox_teste.gif) shows extension and return to guard. JabCross is an unopposed combination. BowStance explores one [wushu stance](https://www.youtube.com/watch?v=WjDSrHqPuKA).
- [Pedal animation](https://commons.wikimedia.org/wiki/File:Biker_Animation.gif) illustrates crank opposition only. See [saddle fit](https://pubmed.ncbi.nlm.nih.gov/34706617/), [steering](https://pubmed.ncbi.nlm.nih.gov/30770312/), [motorcycle posture](https://pubmed.ncbi.nlm.nih.gov/38900933/), [underwater motion](https://pubmed.ncbi.nlm.nih.gov/27431482/) and [daily activities](https://pubmed.ncbi.nlm.nih.gov/15890439/).
- Clinical background from AAOS on [shoulder weakness](https://orthoinfo.aaos.org/en/diseases--conditions/rotator-cuff-tears/), [knee motion](https://orthoinfo.aaos.org/en/diseases--conditions/meniscus-tears/) and [ankle loading](https://orthoinfo.aaos.org/en/diseases--conditions/sprained-ankle/).

## Reproduce the checks

Choose Tools → Sengine → Check human activities. The editor samples 121 phases per action on both default prefabs. It checks finite joint values, flexion, maximum local rotation change per phase and distance to internal IK targets where applicable. These are engineering tolerances. They do not measure error against motion capture, skin penetration, balance, contact force or runtime transitions. The three load checks per model use manually assigned loads. The physics handoff and event-driven damage still need play-mode validation.


## Motion capture comparison

The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217. The analysis used the [BVH conversions](https://github.com/una-dinosauria/cmu-mocap) indexed by Bruce Hahne. No raw captures are bundled.

The [CSV](angle-comparison.csv) contains the recording IDs and zero-based inclusive frame windows. The baseline is the local prototype before calibration. For each recording, compose parent and child rotations in BVH channel order, apply joint offsets, and compute the angle between successive bone vectors. Straight is zero degrees. Compare each peak with 121 uniformly spaced samples of the Unity action on each model. GuardedWalk uses a right ankle load of 0.55. The video slows some actions for visibility.

| Measure | Before | After |
|---|---:|---:|
| Mean absolute peak difference across 8 tasks × 2 rigs × 4 joints | 24.7° | 9.6° |
| Left elbow peak during golf, source 92° | 145° | 91° |
| Right elbow peak during jumping, source 46° | 131° | 45° |

These are calibration results on the same recordings used to tune the poses. The two rigs share joint logic. This comparison does not test timing, balance or forces. The high five in the source includes travel, the driving clip is a gesture, and the breaking clip spans more poses than the support drill. Breaking and high-five leg motion still differ substantially. There are no matching capture measurements here for tennis, motorcycle riding, pedalling, underwater swimming, free fall, scratching, tango or bow stance. The limp is a performance reference, not a medical study.
