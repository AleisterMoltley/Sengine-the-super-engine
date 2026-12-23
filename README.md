# Sengine - the super engine

**A character animation and gameplay toolkit for Unity 6.** Drive a 75-bone human rig, switch from animation to a physics-driven fall, and get back up from the landing pose. The project includes adult male and female characters, procedural cats and dogs, and a playable range with 36 weapon profiles.

![A character rising from the floor with the matching collision volumes shown alongside](docs/images/recovery.jpg)

*Recovery from a supine pose. This frame from the motion study pairs the animated mesh with its collision volumes. The Unity scenes below let you control the same rig.*

[Quick start](#quick-start) · [Scenes](#explore-the-project) · [Recovery API](#add-a-fall-and-recovery-to-your-game) · [Tests](#run-the-checks) · [License](LICENSE)

## Quick start

1. Clone the repository or use **Code → Download ZIP** and extract it. The uncompressed Unity assets take about 805 MiB before Unity creates its cache.
2. In Unity Hub select **Add → Add project from disk**. Pick the directory containing `Assets`, `Packages` and `ProjectSettings`. The tested editor version is **6000.3.21f1** with the **Built-in Render Pipeline**.
3. In the Project window open [RecoveryLab.unity](Assets/Axis75Impact/Demo/RecoveryLab.unity) and press **Play**.
4. Switch off **Auto cycle** to stay on one pose. Select **Female** or **Male**, then **Prone**, **Supine**, **Left side** or **Right side**. Use **Replay**, **Rotate L**, **Rotate R** and **Real time** to inspect contact and timing from different angles.

The project includes C# source, Unity meshes, materials, animation clips and prefabs. It uses standard Unity modules. The existing `Axis75` folder names and namespaces preserve asset references and compatibility with earlier rigs. Some of the original demo controls are in German.

## Explore the project

| Open this scene | Try this first |
|---|---|
| [Recovery lab](Assets/Axis75Impact/Demo/RecoveryLab.unity) | Compare the four starting poses on both bodies. |
| [Impact lab](Assets/Axis75Impact/Demo/ImpactLab.unity) | Pick a body zone, then **Reaktion** for a local response or **Ragdoll** for a fall. Once settled, use **Wiederbeleben & aufstehen** to recover from the actual landing pose. |
| [Character studio](Assets/Axis75/Studio/Axis75_Studio.unity) | Change proportions, gaze, facial expression, hair and fur. Switch to **Hund** or **Katze** to inspect quadruped gaits. |
| [Locomotion](Assets/Axis75/Demo/Axis75_Demo.unity) | Choose **Freies Spiel**, focus the Game view, then use WASD, Shift, Space and C. |
| [Weapon animation](Assets/Axis75Motion/Demo/Arsenal.unity) | Inspect hold, aim, fire and reload poses. The project also includes 144 authored Unity weapon clips. |
| [Gameplay range](Assets/Axis75Gameplay/Demo/Range.unity) | Use **Inventar** to switch profiles. Try **Gehen**, **Laufen** and **Hocke** to compare movement, dispersion and reloads. |

### Ground contact and recovery

![Unity camera capture of the hands and knees supporting the body during recovery](docs/images/kneel.jpg)

A hit can briefly redirect a limb while locomotion continues. A full fall transfers the current pose and velocity to 16 rigidbodies linked by 15 constrained joints. Nineteen hit volumes share one health component.

For recovery, the rig reads chest and pelvis orientation relative to the supporting surface. It rolls from the back or side, plants the hands, tucks the legs and transfers weight to the leading foot. The final pose hands control back to animation. The pose previews in Recovery Lab start from controlled positions. Use Impact Lab to test the transition from a freely simulated fall.

[AxisGroundPass](Assets/Axis75Impact/Runtime/AxisGroundPass.cs) checks the skinned mesh after the body, face and hair updates. It resolves remaining penetration against the support plane and adjusts contacting hair strands independently. The six regression falls and eight recovery studies used flat floors. The current solver samples a local plane. Test stair edges, moving platforms, custom clothing and uneven terrain in your own scenes. Precise mesh checks use CPU skinning. Profile the cost before enabling many characters at once.

### Characters

| Dog in a trot | Cat walking |
|---|---|
| ![Dog with a dark saddle and short tan coat in the character studio](docs/images/dog.jpg) | ![Striped cat with a curved tail in the character studio](docs/images/cat.jpg) |

Open **Tools → Axis 75 → Charakterstudio** to combine breed presets, change proportions and save a new prefab. On a human, `BodyProfile` controls height, mass and shape. `FaceRig` handles gaze, blinking and speech shapes. `Groom` switches hair or coat detail. Rebuild a groom after changing its style or length, outside your frame loop.

<details>
<summary>View the face rig and jump to its implementation</summary>

![Close view of the head, eyes and swept hair](docs/images/face.jpg)

[FaceRig.cs](Assets/Axis75/People/Runtime/FaceRig.cs) · [Groom.cs](Assets/Axis75/People/Runtime/Groom.cs) · [AnimalRig.cs](Assets/Axis75/Animals/Runtime/AnimalRig.cs)

</details>

### Gameplay

![A running player firing at a shielded training drone in the Unity range scene](docs/images/range.jpg)

[GameArsenal.asset](Assets/Axis75Gameplay/GameArsenal.asset) stores the 36 editable profiles. [ArsenalPlayer](Assets/Axis75Gameplay/Runtime/ArsenalPlayer.cs) owns the per-character inventory. A weapon switch preserves the magazine and reserve and cancels an unfinished reload. `SaveInventory()` and `RestoreInventory(json)` integrate with your save system.

The range uses game-tuned projectile values, swept collision checks, shields, direct and area damage and an assisted training target. To use the component in your own scene, assign the catalog, set the teams, and send press and release events through `SetTrigger(true)` and `SetTrigger(false)`. Use `Reload()` and `Equip(id)` for the other actions.

## Add a fall and recovery to your game

1. Drag [Axis_Female_Impact](Assets/Axis75Impact/Prefabs/Axis_Female_Impact.prefab) or [Axis_Male_Impact](Assets/Axis75Impact/Prefabs/Axis_Male_Impact.prefab) into a scene. Add a solid 3D floor collider. Use uniform scale and make sure the floor layer is in **Environment**.
2. Attach the following script as `RecoveryExample.cs` to that prefab instance. While playing, open its component menu and choose **Test fall**.
3. Keep your movement code from writing to the root while `Busy` is true. Add third-party motion controllers to **Pause On Fall**. Use `StartedRising` and `StoodUp` to drive UI or gameplay events.

```csharp
using Axis75.Gameplay;
using UnityEngine;

[RequireComponent(typeof(AxisImpactRig))]
public sealed class RecoveryExample : MonoBehaviour
{
    [ContextMenu("Test fall")]
    public void TestFall()
    {
        if (!Application.isPlaying) return;
        var body = GetComponent<AxisImpactRig>();
        if (body.Busy) return;

        body.autoGetUp = true;
        body.Collapse(BodyZone.Pelvis, transform.right, 0.8f);
    }
}
```

Automatic recovery waits for the body to settle and checks for standing room. Characters at zero health stay down. When your game explicitly grants a revive, call `TryGetUp(revive: true)`. A false result means the transition could not start. If you drive the simulation manually, turn off `automatic`, sample the rig, call `AxisImpactRig.Sample(dt)`, update body, face and hair and call `FinishPose()` last.

## Run the checks

Set `UNITY` to your editor executable and run this command from the project root with the project closed in the editor.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Sengine.Editor.RecoveryChecks.Run -logFile -
```

Look for **SENGINE PASS**. [The check](Assets/Axis75Impact/Editor/RecoveryChecks.cs) opens the shipped scenes, detects missing scripts, checks the weapon catalog and samples skinned vertices through all eight recovery sequences.

## License

[MIT](LICENSE) covers the Sengine source and original assets in this repository. Unity is installed separately and has its own license.
