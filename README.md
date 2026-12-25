# Movement lab

Open player_prototype.sbproj and play scenes/basic_example.scene. Click the viewport, move with WASD and look with the mouse. You start in first person. Press C to cycle through first person, rear view and front-left view. Hold Shift while moving forward or diagonally forward to sprint. Combined input is limited to one movement direction at full speed. G delivers a test impulse to the chest. The Physical Walker object builds its body when play begins.

Hold Space to bend your knees, then release to jump. A tap gives a short hop. Walking > Charge Time defaults to 0.4 seconds and Jump Speed sets the fully charged launch speed. Ctrl remains a separate crouch.

The First Person Fov setting on Walking defaults to 112 degrees horizontally. During a fall the camera follows the physical head, including roll. The two third-person views retain the scene camera settings.

## Driving circuit

Turn around at spawn and follow the asphalt through the rear gate. Turn left at the chevrons for the checkered start line and long straight, or right for the chicane. The 440-unit-wide loop is about 980 metres around. RoadCircuit on Movement Lab builds the course when Play starts. Each instance generates the same scenery locally. Asphalt and grass share a flat physics surface. The four-unit curbs and tree trunks have collision.

## Hand control

Start a fresh Play session in basic_example. Physical Walker has the required components. Walking > Spawn Interaction Samples creates two worktables and props at fixed lab coordinates. The original table is ahead on the right. The flashlight workbench is ahead on the left. Disable this for other scenes.

- Hold F (RightArm) for the right hand or Q (LeftArm) for the left. The last key pressed wins. Release it to resume the other held key. Move up to lift the resting arm into view. Move down to look toward the belt. The head follows outward mouse movement near the edges. Stop moving to hold the view.
- Scroll forward to extend or back to retract. This overrides surface assistance until the next F press. WASD remains active. Hold Ctrl (Duck) to lower the body. Leave room to stand.
- Hold F to reach and hold RMB to grip. Keep RMB held when releasing F to carry. Release RMB to drop.
- With the left hand, hold Q and click LMB once to grip. Release Q and LMB in either order to carry. Hold Q again to reposition, then click LMB to drop. A miss needs another click.
- Outside left control, a fresh LMB press performs the right object's primary action even while the left hand carries something. Switching hands never reuses a held click. R is unassigned.
- For the Harbor 92 prop, steer down and slightly right and retract a couple of wheel steps if needed. Grip, then pull down to draw. Releasing F or RMB before full extraction returns it. To store the pistol, bring it to the opening and push the mouse up. Release F after seating. Releasing F during insertion resumes carrying, while releasing RMB midway drops it.
- Releasing the last hand key returns the view by default. Any new look input interrupts the return. C cycles debug cameras outside hand control. The reach controls are designed for first person.

### Belt props

In multiplayer, either hand can draw an unclaimed item from another player's belt. Reach the item and pull down with the same controls as a normal draw. If you release early or the wearer moves out of reach, the item returns to their belt.

Grab another player's torso or limbs with F and held RMB or Q and toggle LMB. Move the arm, scroll to change reach, or walk away to pull. The grip breaks when stretched too far. Player Body > Player grabs controls the force limit and break distance.

Hold Q and reach down toward the front-left waistband. Click LMB near a marked magazine and pull down to draw it. Release Q to carry it. Use Q and another click to drop it. To store it, guide it near either empty pouch opening and push the mouse up. Release Q when seated. The gold stripes identify each magazine. The pistol starts with one installed and two spares on the front-left belt, opposite the front-right pistol grip. Their pickup counts live on MagazineProp for the current play session.

Mouse4 (rear) sends AuxiliaryAction1 to drop the installed magazine. Keep RMB held and use Q to bring a spare within 8 units of the grip to snap it in. Mouse5 (front) sends AuxiliaryAction2 for the slide. Swap the two keyboard codes in ProjectSettings/Input.config to reverse them. The right-hand item has priority, followed by the left-hand item. The pistol starts with an empty chamber. Each magazine starts with 15 rounds.

With the pistol drawn in the right hand, hold Q and hold LMB near the rear slide serrations. Pull the mouse down to full travel and release LMB to let the slide spring forward. Releasing Q also lets go. Other offhand grips still toggle. A partial stroke returns without feeding. A complete rack clears the chamber and feeds one round on closing if available. Mouse4 leaves the chamber intact. A fresh primary click fires one chambered round with a quiet sound and traces a debug hit. The last shot with an empty magazine locks the slide open. Mouse5 closes it and feeds if available. Show Debug displays slide travel, chamber and magazine state.

On Physical Walker > Holster, Spawn Pouches creates the pair at First Pouch and Second Pouch, in pelvis coordinates. To add other storage, reference separate Holster components in Extra Slots. Choose Left Hand for offhand access. Match Accepts to the item's Storage Type. Storage Offset and Storage Angles fine-tune the prop relative to its slot. Show Debug on Hand Controller marks empty openings in cyan.

### Trying both hands

Face forward at the left workbench, with the yellow flashlight on your right and the small red battery on your left. Stand close enough to reach the near edge. Hold F and grip the flashlight with RMB. Release F and keep RMB held throughout. The left arm should support the front. Hold Q, move left and down toward the battery, then click LMB once. Bring the battery up and right toward the back of the flashlight and scroll back to retract. Once it seats, release Q to resume support. To remove the cell, click it again while holding Q and pull clear before bringing it back. The flashlight is a mechanical sample only.

The long green case and carton also accept automatic support. A separate left-hand grip always takes priority. A supporting arm follows the object with its own joint targets and cannot steer it. The wrist is rigid, so secondary angles bias forearm twist within 28 degrees. Unreachable targets may leave a gap.

### Tuning on Physical Walker

Enable Hand Controller > Show Debug to see the virtual cursor (+), inner dead zone and midway transition guide. Green marks palms and nearby grab surfaces. Blue marks secondary targets. A cyan sphere around a socket shows attachment tolerance. The header shows the active arm, both grips and LMB ownership. Cyan marks the requested reach and empty opening. Yellow marks the preferred grip and the grab radius around the palm. Read the reach, follow gains, grip and slot state at top left. The cursor tracks intent independently of the projected palm.

| Inspector controls | Effect |
| --- | --- |
| Right Grip / Left Grip | Hold releases on button up. Toggle releases on the next click in manual control. The right hand defaults to Hold and the left to Toggle. |
| Left Strength / Left Damping | Left palm tracking force and velocity damping. |
| Left Min Reach / Left Max Reach | Left shoulder-to-palm limits. |
| Support Speed / Override Speed | Higher values shorten the transition to support or manual control. |
| Horizontal / Vertical Sensitivity | Arm sweep and lift per unit of mouse look. These also change how quickly the cursor reaches the edge. |
| Min / Max Reach, Scroll Sensitivity | Shoulder-to-palm distance limits and units per wheel step. The two links total 26.4 units. |
| Depth Assist | Bias toward nearby surfaces along the shoulder ray. Zero disables it. |
| Follow Strength, Hand Damping | Palm correction and resistance to relative velocity. Reduce strength if the hand shoves props too hard. |
| Blend Speed, Grab Distance | Higher values shorten the pose transition or increase the allowed gap between palm and object surface, respectively. |
| Horizontal / Vertical Dead Zone | Fraction of the half view reserved for fine movements. Increase for a steadier view. |
| Horizontal / Vertical Follow, Follow Exponent | Edge turn gain and curve. Higher exponents delay most turning until nearer the edge. |
| Max Follow Speed, Camera Smoothing | Turn cap in degrees per second and gain smoothing time in seconds. Smoothing stops with input. |
| Max Head Pitch / Yaw | Vertical look limit and side turn relative to body. |
| Return Camera, Return Speed | Disable to retain the exit view. Higher speed recentres faster. |
| Walking > Crouch Depth, Crouch Transition | Pelvis lowering in units and fraction of a full crouch per second. |
| Crouch Speed, Crouch Lean | Movement cap and extra forward torso pitch in degrees. |

Holster controls Offset, Rotation Offset and Draw Offset relative to the pelvis. Mouse Travel is the amount of vertical look input needed at unit Extraction Sensitivity. A higher sensitivity shortens the gesture. Retention increases resistance near the lip. Insertion Radius sets how close the grip must be. Alignment Assist blends the entry pose into the path. Extracted and Stored events fire on completion only.

Leave Holster Item empty for the nonfunctional Harbor 92 or assign a Grabbable with a Rigidbody, Collider and visible mesh. Use a unit-scale root with the collider on the root and any mesh scaling on a child. Grip Offset and Grip Angles are local to the item. Forward Position locates the palm relative to the shoulder in view coordinates. Forward Rotation offsets the grip from the view. The attached item has collisions disabled while the physical arm stays active. Dropping restores physics and transfers the arm’s point velocity and spin.

For two-handed items, enable Grabbable > Automatic Support and set Secondary Offset and Secondary Angles in item-local coordinates. Forward Position mirrors sideways for a left-hand carry. For attachments add Item Socket on the receiving Grabbable and match its Accepts text to the part's Connector. Offset and Orientation set the installed local pose. Tolerance defaults to 6 units measured from the part origin. The receiver must be in the right hand and the part manually held in the left.

For contextual behavior derive from Grabbable and override Action. Primary uses Attack1, Auxiliary1 and Auxiliary2 use AuxiliaryAction1 and AuxiliaryAction2, and Adjust carries the signed wheel delta outside manual control. Button events report Pressed, Held and Released. Clean up persistent actions on release of the grip as well. A constrained control can derive directly from HandInteractable and supply its own grab and release behavior. HandInteractable.Owner now identifies the individual PhysicalHand.

## Try it

- From spawn, strafe right at full speed into the low block. Try a glancing approach, too. A fast, square shin strike can cause a tumble.
- Push the 5, 30 and 140 kg cubes. Light props can move out of the way without triggering the leg strike rule.
- Take the stairs up and the ramp down. Reverse direction on the open floor.
- Press G on clear ground. Once the pelvis slows and ground is within reach, the balance spring lifts the same rig back up.

## Tuning the walk

Select Physical Walker and open Walking. Use C twice for a front-left view. Change one value at a time on the flat floor.

- Walk Step Length (26) sets the desired distance between successive footfalls at cruising speed. Increase by 1 for a longer, slower stride or decrease by 1 for quicker steps. Timing is bounded at low speeds.
- Walk Hip Lift (1.15) raises the pelvis during forward walking. Lower it by 0.15 if the stance leg looks stiff. Raise it by 0.1 if the knees stay bent through mid-stance.
- Step Height (2.6) sets base ankle lift. Increase by 0.25 for more clearance or reduce it for a flatter swing. This also affects stairs and jogging.
- Walk Bounce (1.8) changes vertical weight transfer. Arm Swing Degrees (28) changes the reach of the arms.

## Falls

Press G to test a shove. Player Balance → Teeter Time (0.34 seconds) controls the arms-out reaction before a fall. A severe tilt or loss of ground support during the reaction releases the ragdoll early. You stay down until you hold Space. Once grounded, hold continuously for about three seconds to stand. Releasing early relaxes the body again. Release Space after standing before charging a jump.

Player Body → Falls → Fall Gravity (0.76) affects the character during a fall and while unsupported. Ragdoll Drag (0.25) scales angular damping, surface friction and ball joint friction while down. Lower values let the body slide and tumble farther.

## Upper body

Select Physical Walker → Walking → Posture. Hip Turn Degrees (3.8) and Chest Turn Degrees (6.5) set opposite rotations from the stride. Pelvic Roll Degrees (2.2) also controls how much the spine inclines toward the supporting leg. Walk Lean Degrees (2) adds to the resting slouch.

Rest Elbow Bend (15 degrees) sets the resting arm curve. Forearm Lag (0.075 seconds) controls how closely the hands follow shoulder motion. The hands share the forearm bodies. Head Stability (0.72) in Walking controls how much torso motion the neck cancels. Compare the rear and front-left views with C.

## Physical Walker settings

Walking controls speed, acceleration, braking and joint response. Max Speed and Sprint Speed set the input targets. Stair Speed Scale blends both toward 62% of walking speed on ascent. Impacts can still push the body faster. Step Height controls flat-ground clearance, with extra knee lift added for risers. Higher Joint Strength shortens the time the angular drives take to approach the requested pose.

Player Balance controls vertical spring strength and damping. Trip Speed measures approach speed normal to a low obstacle. Stumble Threshold and Fall Threshold measure horizontal velocity change per physics tick at the chest or pelvis. Fall Angle measures torso tilt from vertical in degrees. Stand Up Time controls the duration of assisted recovery. Obstructions can delay standing.

Player Body builds 14 boxes totaling 82 kg connected by 11 limited ball joints and two knee hinges. The knees fold forward on stairs and the heel lifts at the end of each forward stride. The lower spine and ribcage turn separately. Walking → Slouch sets the resting upper-body pitch target in degrees. The visible low-poly pieces follow those collision shapes. Boots and shins report contact through LegContact. Arm Swing Degrees controls the arm motion opposite each forward step. Each walker filters collisions between its own parts, including while fallen. Other bodies still collide with it. On stairs the hips use an average of nearby tread heights while the boots sample individual steps.

## Wardrobe

Before Play, select Physical Walker → Player Body → Wardrobe. Shirt and Jeans set the default outfit colors. Enable Overcoat for the winter outfit with its own Wool, Knit and Denim colors. Balaclava works with either outfit. In third person, hold the right mouse button and move the mouse to orbit. Release to return to the selected angle.

WalkerOutfit.cs describes the fitted outfit in local coordinates. Tailor.cs joins horizontal rings into faceted meshes. Each ring specifies height, front-to-back radius, side radius and optional horizontal offsets. Add new garments with Tube or Panel and Attach them to the corresponding body segment. The clothes follow rigid segments, so extreme bends can cause overlap. No cloth simulation is used.

## Limits

This is a local assisted active ragdoll. The balance spring shares lift between the pelvis and ribcage using a ground trace and the torso and pelvis receive propulsion directly. Feet can slide, particularly when changing direction. Footsteps.cs anchors the stance ankle in world space, samples the ground for the next step and solves the knee angle from the leg lengths. The foot drives are force-limited so contacts can still interrupt the stride. Step Height adjusts the swing arc. Backward walking is slower to give the trailing foot time to clear obstacles. A fall switches off the drives and support. Tight spaces can interfere with getting up. Network ownership and replication are untested.


