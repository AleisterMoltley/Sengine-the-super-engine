# Partner contact and landing checks in Sengine 1.6

## Use the updated rig

Place the two Axis75Impact prefabs at the same origin and facing the same way. Add AxisPerformance to the first actor, assign the other AxisRig to partner and choose Tango. Leave the two clip fields empty for the included choreography. Switch the actor order to exchange roles. Keep competing pose controllers disabled. For single-actor playback select Slip to try the backward fall.

For a local tango recording, run the [converter](../Tools/import_tango.py) on two synchronized 100 Hz ZXY recordings in the [VISGRAF layout](https://app.visgraf.impa.br/database/mocap/tango/). Install NumPy and SciPy first. Reconvert older files to enable the new shoulder, elbow and wrist targets.

```sh
python3 Tools/import_tango.py lead.bvh follow.bvh Assets/LocalTango
```

Assign both generated tracks before starting playback. Legacy tracks remain readable. The STG2 format adds six hip-relative targets expressed in leg lengths. Each record contains 93 little-endian floats following the four-byte file header. The solver limits clavicle rotation to 20 degrees, bends each arm toward its recorded elbow and brings the raised hands together when they are within reach. The authored hold uses asymmetric wrist orientations and progressive knuckle flexion. The other hand can still float above the partner. The first two imported frames include abrupt transitions in the source. Inspect calibration frames before looping. The recording and converted tracks are excluded from the package and repository.

The runtime approximates contact. Salsa uses samples on the palms, finger segments and forearms, plus a torso and head guard. The tango uses fitted grip anchors. PalmGap measures the distance between virtual grip anchors in metres during the hold. It cannot certify skin contact. OverlapAfter is measured at the earlier body separation pass. The triangle check below runs separately on the final pose.

Slip uses a new floor track and eases the right leg onto the floor. The stock female rig uses a temporary mesh instance with a compression blend shape for long hair. Leaving Slip or disabling the player restores the original mesh. The corrective requires readable hair geometry and head bind data. Recheck custom hair and body proportions. This calibration assumes a level floor.

## Full capture comparison

The [per-track results](contact-errors.csv) cover 112,074 actor frames. The same [CMU](https://mocap.cs.cmu.edu/) and VISGRAF motion files and the same 14 landmarks were used as in the [1.5 protocol](paired-motion.md). Match each source frame to both stock rigs, scale once by leg length and subtract the midpoint between hips. Joint errors are Euclidean distances in millimetres. Pelvis travel is measured independently from the first frame. No per-frame fitting or time warping is applied. These results measure transfer of the source motion. The authored choreography is evaluated separately.

| Mean error in mm | 1.5 | 1.6 |
| --- | ---: | ---: |
| Imported tango, shoulders | 161.40 | 123.59 |
| Imported tango, wrists | 149.00 | 65.72 |
| Imported tango, 14 landmarks | 91.23 | 63.79 |
| Imported tango, second role, 14 landmarks | 119.57 | 75.28 |
| Backward fall, pelvis displacement | 74.15 | 62.62 |
| Backward fall, 14 landmarks | 73.60 | 73.70 |
| All CMU clips, 14 landmarks | 62.16 | 62.49 |

The second role still averages 157.22 mm at the shoulders. Its recorded torso is short relative to its legs. Both rigs keep their bone lengths. Finger poses are procedural because these reference tracks lack tracked finger joints. Rapid changes in the elbow plane remain possible in the long recording. The backward fall has approximately 3 mm minimum rendered floor clearance at the sampled frames. The path improvement does not extend to every joint.

## Mesh check

Bake both stock Body meshes after posing, transform the vertices into world coordinates and traverse bounding boxes over the indexed triangles. Test edges against the opposite triangle in both directions. Count a frame if any edge crosses a triangle. This check covers the body and fingers across partners. It excludes self-contact, separate face and hair meshes, clothing, exact coplanar contact, complete containment and motion between frames. The result cannot establish that two hands touch. A gap also passes.

| Sequence | Frames with crossings in 1.5 | Same samples in 1.6 | Denser 1.6 render check |
| --- | ---: | ---: | ---: |
| Authored tango | 98 / 98 | 0 / 98 | 0 / 386 |
| Imported tango excerpt | 66 / 80 | 0 / 80 | 0 / 400 |
| Handshake | 10 / 32 | 0 / 32 | 2 / 61 |
| Salsa excerpt | 61 / 84 | 25 / 84 | 84 / 336 |

The matched comparison uses every twentieth source frame in each role order. The render check uses 24 Hz, except for 25 Hz on the local import before video conversion. The handshake reel shows the first order only. The imported excerpt covers frames 8200 through 8999 and salsa covers 1170 through 2009. The handshake crossings occur at frames 50 and 190. In salsa 81 of the 84 affected render samples involve triangles classified as fingers. The video flags crossing frames in amber.

## Measurement archive

The ZIP includes before.csv and whole-body.csv (per-track summaries), frames.csv (per actor frame), pairs.csv (runtime diagnostics), video-samples.csv (sampled ground heights) and three triangle reports. The latter group triangle pairs by the dominant bone of the first vertex. Bone IDs of −1 indicate no crossings. The reports contain errors and counts only. Role 0 has a male first actor and role 1 reverses the order. Numeric rig IDs 0 and 1 denote male and female. Take IDs are 1 handshake, 2 stumble, 3 salsa, 6 slip, 10 choreography and 11 local import. Unused anchor metrics default to zero. See the 1.5 guide for other take IDs.
