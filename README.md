# Movement lab

Open player_prototype.sbproj and play scenes/basic_example.scene. Click the viewport, move with WASD and look with the mouse. You start in first person. Press C to cycle through first person, rear view and front-left view. Hold Shift while moving forward or diagonally forward to sprint. Combined input is limited to one movement direction at full speed. R delivers a test impulse to the chest. The Physical Walker object builds its body when play begins.

The First Person Fov setting on Walking defaults to 96 degrees horizontally. During a fall the camera follows the physical head, including roll. The two third-person views retain the scene camera settings.

## Try it

- From spawn, strafe right at full speed into the low block. Try a glancing approach, too. A fast, square shin strike can cause a tumble.
- Push the 5, 30 and 140 kg cubes. Light props can move out of the way without triggering the leg strike rule.
- Take the stairs up and the ramp down. Reverse direction on the open floor.
- Press R on clear ground. Once the pelvis slows and ground is within reach, the balance spring lifts the same rig back up.

## Tuning the walk

Select Physical Walker and open Walking. Use C twice for a front-left view. Change one value at a time on the flat floor.

- Walk Step Length (26) sets the desired distance between successive footfalls at cruising speed. Increase by 1 for a longer, slower stride or decrease by 1 for quicker steps. Timing is bounded at low speeds.
- Walk Hip Lift (1.15) raises the pelvis during forward walking. Lower it by 0.15 if the stance leg looks stiff. Raise it by 0.1 if the knees stay bent through mid-stance.
- Step Height (2.6) sets base ankle lift. Increase by 0.25 for more clearance or reduce it for a flatter swing. This also affects stairs and jogging.
- Walk Bounce (1.8) changes vertical weight transfer. Arm Swing Degrees (28) changes the reach of the arms.

## Falls

Press R to test a shove. Player Balance → Teeter Time (0.34 seconds) controls the arms-out reaction before a fall. A severe tilt or loss of ground support during the reaction releases the ragdoll early. Recovery Delay (1.65 seconds) is the earliest get-up time. The head, chest and hips must also settle.

Player Body → Falls → Fall Gravity (0.76) affects the character during a fall and while unsupported. Ragdoll Drag (0.25) scales angular damping, surface friction and ball joint friction while down. Lower values let the body slide and tumble farther.

## Upper body

Select Physical Walker → Walking → Posture. Hip Turn Degrees (3.8) and Chest Turn Degrees (6.5) set opposite rotations from the stride. Pelvic Roll Degrees (2.2) also controls how much the spine inclines toward the supporting leg. Walk Lean Degrees (2) adds to the resting slouch.

Rest Elbow Bend (15 degrees) sets the resting arm curve. Forearm Lag (0.075 seconds) controls how closely the hands follow shoulder motion. The hands share the forearm bodies. Head Stability (0.72) in Walking controls how much torso motion the neck cancels. Compare the rear and front-left views with C.

## Physical Walker settings

Walking controls speed, acceleration, braking and joint response. Max Speed and Sprint Speed set the input targets. Stair Speed Scale blends both toward 62% of walking speed on ascent. Impacts can still push the body faster. Step Height controls flat-ground clearance, with extra knee lift added for risers. Higher Joint Strength shortens the time the angular drives take to approach the requested pose.

Player Balance controls vertical spring strength and damping. Trip Speed measures approach speed normal to a low obstacle. Stumble Threshold and Fall Threshold measure horizontal velocity change per physics tick at the chest or pelvis. Fall Angle measures torso tilt from vertical in degrees. Recovery Delay sets the minimum time in seconds before a get-up attempt.

Player Body builds 14 boxes totaling 82 kg connected by 11 limited ball joints and two knee hinges. The knees fold forward on stairs and the heel lifts at the end of each forward stride. The lower spine and ribcage turn separately. Walking → Slouch sets the resting upper-body pitch target in degrees. The visible low-poly pieces follow those collision shapes. Boots and shins report contact through LegContact. Arm Swing Degrees controls the arm motion opposite each forward step. Each walker filters collisions between its own parts, including while fallen. Other bodies still collide with it. On stairs the hips use an average of nearby tread heights while the boots sample individual steps.

## Wardrobe

Before Play, select Physical Walker → Player Body → Wardrobe. Shirt and Jeans set the default outfit colors. Enable Overcoat for the winter outfit with its own Wool, Knit and Denim colors. Balaclava works with either outfit. In third person, hold the right mouse button and move the mouse to orbit. Release to return to the selected angle.

WalkerOutfit.cs describes the fitted outfit in local coordinates. Tailor.cs joins horizontal rings into faceted meshes. Each ring specifies height, front-to-back radius, side radius and optional horizontal offsets. Add new garments with Tube or Panel and Attach them to the corresponding body segment. The clothes follow rigid segments, so extreme bends can cause overlap. No cloth simulation is used.

## Limits

This is a local assisted active ragdoll. The balance spring shares lift between the pelvis and ribcage using a ground trace and the torso and pelvis receive propulsion directly. Feet can slide, particularly when changing direction. Footsteps.cs anchors the stance ankle in world space, samples the ground for the next step and solves the knee angle from the leg lengths. The foot drives are force-limited so contacts can still interrupt the stride. Step Height adjusts the swing arc. Backward walking is slower to give the trailing foot time to clear obstacles. A fall switches off the drives and support. Tight spaces can interfere with getting up. Network ownership and replication are untested.


