# Sengine Wildlife · anatomical prototypes

## Import and preview

Import the complete package into Unity 6000.3.21f1 using Assets → Import Package → Custom Package. This add-on is independent of the Axis75 assets. Open `Assets/Wildlife/Wildlife.unity` and press Play. Select an animal in the top row. Use the other rows to change course, pace and camera direction, or trigger an impact. For a penguin, select Flight / swim to try the underwater stroke. The open-water preview has no water surface.

To add an animal to another scene, drag a prefab from `Assets/Wildlife/Models`. Use a uniform scale, a Y-up world and solid 3D colliders. Set Environment to the ground layers. Leave Move disabled for externally driven movement. Sizes are approximate, in metres. The camera reframes each species separately.

## Runtime

The namespace is `Sengine.Wildlife`. Each prefab has a separate hierarchy, skinned mesh and bind pose. No component references the dog, cat or human rig.

- Use `WildActor.Joint("Skull")` or the hierarchy for attachment points. Joint sets vary by species.
- Set `gait` to Rest, Walk, Run or Sprint, and `tempo` for cycle frequency. These names represent increasing speeds in water and air. Set `free` for flight in the gull and macaw, or swimming in the penguin. Marine species always swim. Supply vertical movement and steering from the game.
- Use `mouth`, `blink` and `gaze` for basic facial motion. Fur cards on the squirrel and primates support `coatLength` and `wind`. These controls have no effect on smooth skins.
- To advance manually, turn off `automatic` and call `Tick(deltaTime)`. The engine moves along local +Z if `move` is set. `TryStep()` checks the landing surface. The terrain solver samples weighted skin points and corrects vertical penetration against static colliders. Disable `surfaceCorrection` to reduce CPU cost.
- Call `Collapse(velocity, angularVelocity)` to start jointed physics. `recoverAutomatically` is enabled by default. Use `TryRecover()` for manual recovery and subscribe to `Recovered`. Underwater impacts use gravity-free bodies and drag.

## Deformation and contact update

The ocular mesh uses separate iris and pupil pigmentation. The Lids shape follows three closing poses around the eye. The shark and minnow have no lid animation. Flex shapes on each side follow joint rotation on land and in flight, or the swimming wave in water. Inhale adds a small thoracic expansion on the eight terrestrial species. These are artistic corrections, without measured force or soft-body dynamics. The macaw and gull have 34 individually driven feathers per wing. All three birds have thirteen tail controls.

Stance anchors are active when the actor drives its own motion. Foot probes check tread clearance and local normals. A second inverse kinematics pass addresses sampled sole intersections before the residual correction reaches the trunk. LastLift reports that final correction in world units. It is not a measurement of foot sliding or the maximum penetration of the entire mesh. Steep edges, fur and long extremities can still produce visible corrections. Allow a full movement cycle after teleporting before evaluating contacts.

## Validation and limits

Run `-batchmode -quit -executeMethod Sengine.Wildlife.ImportWild.Test` in a disposable project. Each of eight land-capable animals runs on flat and uneven ground, slopes in both directions, stairs in both directions and a high step in both directions. Each of four aquatic animals receives an underwater impact. The suite checks completed recovery, high-step jump entry and finite sampled mesh bounds. It does not certify anatomical accuracy, every vertex at every frame or suitability for production.

The skeletons are animation controls, not exhaustive osteological reconstructions. Body proportions and colors are authored estimates from the references. The meshes use an illustrative vertex-color shader. Joint limits, contact volumes, eye and jaw movement, wing folding, feather layering, fur response and self-righting are approximations. Aerial and aquatic movement uses procedural cycles, without aerodynamics or fluid simulation. No grasping controller, climbing solver, facial speech system or breed morph library is included. Only the Unity 6 Built-in pipeline has been checked for this add-on. The editor generator and captures use the accompanying source archive to regenerate the inputs. No source images are distributed.

## Anatomical references and modeling decisions

- Horse — [University of Minnesota Extension](https://extension.umn.edu/agriculture/animals-and-livestock/horse/conformation-of-the-horse) and [equine conformation reference](https://afs.mgcafe.uky.edu/sites/afs.ca.uky.edu/files/Equine-Reference-Manual_%20Alberta%204-H%20Updated%202015.pdf). Separate front carpus, rear hock, cannon, fetlock, pastern and hoof controls.
- Eurasian red squirrel — [Animal Diversity Web](https://animaldiversity.org/accounts/Sciurus_vulgaris/). Tufted ears, enlarged hindquarters, long guard hairs and a multi-segment tail.
- Gorilla — [San Diego Zoo](https://animals.sandiegozoo.org/animals/gorilla). Broad chest, long forearms and knuckle support.
- Olive baboon — [Animal Diversity Web](https://animaldiversity.org/accounts/Papio_anubis/). Elongated muzzle, brow, shoulder mantle and arched tail.
- Orangutan — [San Diego Zoo](https://animals.sandiegozoo.org/animals/orangutan). Long arms, bowed legs, adult male cheek pads and flexed fingers.
- Herring gull — [Cornell Lab](https://www.allaboutbirds.org/guide/herring_gull/id). Pale mantle and dark outer flight feathers.
- Scarlet macaw — [San Diego Zoo](https://animals.sandiegozoo.org/animals/macaw). Hooked bill, long tail and overlapping feather rows.
- Emperor penguin — [British Antarctic Survey](https://www.bas.ac.uk/wp-content/uploads/2015/05/public_information_leaflets_antarctic_penguins.pdf). Rear-set feet and flipper stroke.
- White shark — [Florida Museum](https://www.floridamuseum.ufl.edu/discover-fish/species-profiles/white-shark/). Triangular dorsal, paired fins, gill slits and vertical caudal fin.
- Minnow — [Wildlife Trusts](https://www.wildlifetrusts.org/wildlife-explorer/freshwater-fish/minnow) and [University of Hawaiʻi](https://manoa.hawaii.edu/ExploringOurFluidEarth/biological/fish/structure-and-function-fish). Dark flank stripe, dorsal bars and individual fin controls.
- Orca — [NOAA ecotype diagrams](https://cd3-www.fisheries.noaa.gov/s3/dam-migration/killer_whale_ecotypes_poster_final.pdf). Tall dorsal, eye patches, saddle and broad pectoral flippers.
- Bottlenose dolphin — [NOAA Fisheries](https://www.fisheries.noaa.gov/species/common-bottlenose-dolphin). Short beak, curved dorsal and paired horizontal flukes.

## Motion study

Horse Walk uses four evenly spaced beats, Run a diagonal trot, and Sprint a three-beat canter. The rightLead option mirrors the canter. Timing follows [Virginia Tech Extension](https://ext.vt.edu/content/dam/pubs_ext_vt_edu/406/406-105/4H-931.pdf). The walking neck counter-motion was informed by [head and withers measurements](https://pmc.ncbi.nlm.nih.gov/articles/PMC5136594/). Strides and joint angles are authored approximations. The canter is not a racing gallop.

The separate [primate support postures](https://www.nature.com/scitable/knowledge/library/primate-locomotion-105284696/) and [orangutan facial flanges](https://animals.sandiegozoo.org/animals/orangutan) inform the poses and mesh. Expression scales brow and lip motion. Muscle activation responds to joint bend and estimated stance phase with different rise and decay times. No ground reaction forces are measured.

Use wind for strength, crosswind for lateral direction and coatLength for fur card length. Coat and mane tips follow damped lateral and longitudinal deformation channels driven by wind and body acceleration. The wing shaft, distal vane and feather joints approximate [observed feather bending and twisting](https://pubmed.ncbi.nlm.nih.gov/32470956/). This simplified model does not resolve strand collisions, simulate air flow or track every hair individually. The penguin uses short overlapping contour feathers and articulated tail. No desktop or mobile frame budget is guaranteed.

## Terrain and species actions

Open Wildlife.unity, select a species, then pick an action in the bottom row. Reset returns to locomotion. Steep up and Steep down use 24-degree ramps. The recovery suite now has 84 trials across ten land courses and four underwater cases. These trials test completion, finite bounds and step-jump activation. The separate field reel samples 32 scenes. Neither test establishes biological fidelity.

Call `actor.BeginMotion(WildActor.Behaviour.Ascend, trunkCentre, yaw)` to start a supported action. Query `CanPlay` first. The anchor is the axis of the trunk for Ascend, Descend and BeakClimb, a point below the paired branches for Traverse, the waterline for aquatic motion, or the ground origin for other actions. Use an upright yaw rotation and uniform scale. Return with BeginMotion(Normal, position, yaw) using your own exit pose. Time advances through Tick. These are authored root trajectories. The caller must choose a clear path, terminate the action and handle transitions in a game. The sample scene restarts actions after four seconds.

- Horse has walking, trotting, cantering and a grazing pose. Its lowered stance is a kinematic approximation. See [Penn State Extension](https://extension.psu.edu/recognizing-a-healthy-horse).
- Squirrel climbs a cylinder of radius TrunkRadius, reversing the hind feet for headfirst descent. See [University of Texas](https://biodiversity.utexas.edu/news/features/campus-biodiversity-fox-squirrels).
- Gorilla and baboon use distinct support chains on slopes and stairs. Orangutan Traverse alternates the hands beneath two longitudinal branches at ReachHeight, offset by 0.214 times the actor height on either side. See [ape suspension](https://pmc.ncbi.nlm.nih.gov/articles/PMC4804131/).
- Gull and macaw have Launch and Glide. Macaw BeakClimb adds a third support phase. See [gull gliding](https://pmc.ncbi.nlm.nih.gov/articles/PMC6364660/) and [parrot locomotion](https://pmc.ncbi.nlm.nih.gov/articles/PMC9115034/). The latter study is not a measurement of this particular macaw.
- Penguin supports Slide, Dive and Porpoise. See [WHOI](https://www.whoi.edu/ocean-learning-hub/ocean-facts/why-do-emperor-penguins-toboggan/) and [Smithsonian Ocean](https://ocean.si.edu/ocean-life/seabirds/penguins).
- White shark Pursuit, minnow Escape, orca Spyhop and Breach, and dolphin Porpoise demonstrate different underwater turns and surface crossings. See [orca behavior](https://www.whaleresearch.com/orca-behaviors-old) and [dolphin swimming](https://seaworld.org/animals/all-about/bottlenose-dolphin/adaptations/).

The habitat set is an illustrative stage at the world origin. Water, spray and the sky are a side-view shader backdrop. Breach uses a ballistic arc for the centre and procedural submersion. No buoyancy, fluid solver, autonomous branch detection, grasp forces or habitat collision planning is provided. Contact can be imperfect near edges. Normal muscle activation is estimated from joint angles and support phase. Antagonist and tail shapes add delayed extension. Fur has traveling deformation waves and feather bend is driven by stroke and wind. Individual hair and vane collisions are not simulated.
