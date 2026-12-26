# Grip and performance guide

See [v1.16 floorwork, tennis profiles and climbing](motion-lab.md) for the current Breaking default, the corrected 90_28 description and the new contact measurements.

## Hold a prop

1. Place an Axis75Impact male or female prefab on level ground in a Built-in Unity 6 scene.
2. Add AxisActivity and AxisGripDemo. Select Golf, Forehand, Drive, Motorcycle or Cycle. Press Play. Use Loop to repeat a cycle. The golf take ends in a finish pose, so restarting it cuts back to address.
3. For your own equipment, remove AxisGripDemo. Read RightGrip and LeftGrip after execution order 90. Only use poses with the corresponding HasRightGrip or HasLeftGrip flag. RightGrip is the raw hand frame. For tennis use RacketGrip for the handle center and string-bed orientation. See the [sports guide](motion-audit.md#try-it-in-unity) for the shaft axes, compact return and pedal contacts. For a wheel, use the midpoint of the two positions and their separation. The golf shaft continues from LeftGrip through RightGrip.
4. To drive the pose from equipment, assign independent world-space leftHandle and rightHandle transforms. Their local Z axes follow the grip. Local Y points away from the contact surface, toward the back of the hand. Start with the generated poses to calibrate the socket orientation. Clear the legacy wrist overrides first. Keep uniform actor scale. Avoid a feedback loop between pose outputs and socket inputs. A blocked or unreachable grip is invalid.

The guide cylinders have no gameplay colliders. Their nominal diameter is 32 mm on the reference rig, scaled with the actor. Each finger uses its own curl and the thumb opposes the index side. A per-instance corrective shape compresses the palm. Custom meshes require compatible bone weights, a readable BodyProfile skin and separate calibration. The tested radius is 16 mm. Other settings are interpolated.

## Play a capture

Use AxisPerformance as the only activity component on the lead actor. Choose a Take. For Handshake, Salsa or Stumble, add a second Impact prefab at the **same origin and rotation**, leave its native scale intact and assign its AxisRig to Partner. The lead actor samples both roles on the same clock. Swap the lead and partner to replay opposite roles. Do not animate either root separately. Travel is stored in the pelvis. The floor is flat at local Y = 0. Keep competing pose writers and ground passes disabled.

Call Play to restart a take. Sample takes seconds. In the editor, call Play before deterministic sampling. For interactive damage, AxisPerformance stops playback when the Impact rig is busy. Slip and ForwardFall are recorded falls with authored timing. Use the existing impact rig for physical collisions. The recordings do not predict the response to arbitrary heights or incoming velocities.

PlayGuarded accepts an AxisActivity load profile. A moderate right leg restriction selects the recorded limp. Other loads fall back to the procedural guarded walk or blocked stance. GuardAbdomen is a manually selected portrayal. These performances do not model diagnosis, injury progression, tissue failure or recovery time.

## Evidence and limits

The data used in this project was obtained from [mocap.cs.cmu.edu](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217. The [BVH conversions](https://github.com/una-dinosauria/cmu-mocap) are indexed by Bruce Hahne. AxisCapture contains derived rig tracks. Refer to CMU's terms for the source data.

| Take | CMU subjects and clips |
|---|---|
| Handshake | 18_01 and 19_01 |
| Stumble | 22_12 and 23_12 |
| Salsa | 60_01 and 61_01 |
| Turn and Breaking | 05_02 and 90_28 |
| Slip and ForwardFall | 90_18 and 90_16 |
| Limp and GuardAbdomen | 77_19 and 91_26 |

The [per-track report](motion-curves.csv) covers 23,582 actor frames and 94,328 flexion values across both rigs. Compare upper and lower segment directions for both elbows and knees at each 120 Hz sample after the calibration frame. Both roles are measured on both models. No time warping or best-frame selection is used. Highest observed absolute flexion difference was 0.347° rounded up. This is a transfer check on the source recordings. It does not measure independent anatomical accuracy, global joint positions, muscle loads, finger motion or whole-body similarity. This report covers v1.4. For paired tango and positional errors see the [v1.5 guide](paired-motion.md). The sports and driving examples are separate grip tests.

The [measurement archive](https://github.com/AleisterMoltley/Sengine-the-super-engine/releases/download/v1.4.0/Sengine-Performance-Measurements.zip) contains the traces, floor clearances and grip samples. The floor check samples baked skin vertices at video cadence. The five grip guides produced 2,160 hand samples. The closest vertex in the central 102 mm of each grip was 0.48–0.52 mm outside the cylinder, within the 3 mm contact band. The test does not check every triangle or detect collisions with the rest of the equipment. The handshake uses a shared palm centre during the hold. Salsa releases the hand constraint when it would require overreach. Partner bodies can overlap during close passes because the clips have no full-body collision solver.

In a disposable project run Tools → Sengine → Check human activities, or call Sengine.Editor.ActivityChecks.Run in Unity batch mode. The check covers pose validity, grip anchors, playback of all takes and handshake alignment. The mesh and source comparisons in the archive were measured separately during capture.
