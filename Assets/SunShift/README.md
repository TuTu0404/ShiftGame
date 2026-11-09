# Sun Shift — city whitebox

Open `Assets/SunShift/Scenes/SunShiftCityWhitebox.unity`.
The active city is saved as ordinary editable scene objects. No geometry is spawned at runtime.
Unused earlier prototype resources have been removed; a recoverable cleanup ZIP is stored in Backups.

## Layout

- 76 x 60 metre footprint.
- Eight city blocks, each with a tower, slab and low-rise: 24 building masses.
- Two additional end-block towers cast long shadows into the central boulevard.
- Streets are the gaps between block ground slabs; narrow gaps between buildings form alleys.
- Central 12 x 10 metre plaza, simple white/grey masses and checker ground.
- 57 objects total, including organizing parents, player, light, camera and spawn anchor.
- No border strips, dial ornaments, labels, exit gates, facade details or window geometry.

Every building has a solid collider and casts real gameplay shadows. Block grounds define
walkable receiver surfaces; their white/grey colour does not grant permission to leave shade.

## Controls

WASD / arrows move; Q / E rotate the sun. Mouse wheel zooms. Tab toggles city overview.
The player begins in the west tower's shadow. Lit ground blocks movement, with no death,
fall or automatic teleport. Sun rotation stops before exposing the player's footprint;
move with the shadow to continue rotating. Angle wrapping supports full 360 degrees.
Cinemachine 3.1.7 follows the player during exploration. Main Camera has a CinemachineBrain;
CM_PlayerFollow uses CinemachineFollow with world-space offset and 0.35 damping.
CM_CityOverview supplies the map view. Tab changes virtual-camera priority, using a
0.45-second blend. SunShiftCityCamera handles input and lens size only; it never writes
camera transforms. Tune offsets and damping directly on CM_PlayerFollow in the scene.
The HUD is a single unobtrusive control hint.

## Editing

01_STREETS_AND_PLAZA contains ground and plaza receivers.
02_CITY_BLOCKS contains individually editable block groups and building masses.
03_SPAWN, 04_PLAYER and 05_LIGHTING_AND_CAMERA contain the remaining functional objects.
00_GAMEPLAY stores ground and caster references. Register any additional ground collider
or building collider in its corresponding list when expanding the map.

The checker square is approximately 1 metre at the authored scale. Runtime code reads
saved scene references and does not restore object positions or rebuild the city.

## Verification and scope

Sun Shift > Verify Playable Route (in Play mode) checks 26 registered casters, shaded spawn,
24 m of boulevard traversal, building blocking, shadow boundary and sun angle wrapping.
Results: Artifacts/SunShift-verification.txt.

This is a city exploration blockout. It does not yet contain a finished puzzle sequence,
citywide progression or an exit objective. No audio or standalone build is included.
Sun Shift > Build City Whitebox is an editor-only baseline authoring/reset utility; do not
run it over custom edits to the city. Ordinary editing and playing do not require it.

Cinemachine validation: Sun Shift > Verify Cinemachine Follow (Play mode). This checks
actual player movement, tracking, overview blend, return and zoom over several frames.
Results: Artifacts/Cinemachine-verification.txt.
