extends SceneTree
## Writes the Quaternius placeholder body and its four movements into the client project, bound to Godot's
## humanoid profile (SkeletonProfileHumanoid), and prints the movements' natural speeds.
##
## Run from the repository root (see tools/quaternius/README.md):
##   godot --headless --path client --script "$PWD/tools/quaternius/extract.gd" -- \
##     <animation-library-folder> <base-characters-folder> "$PWD/client/placeholder/quaternius-body"
##
## or, for the movements of the bench's two people and of the match's, into client/people/moves.res:
##   godot --headless --path client --script "$PWD/tools/quaternius/extract.gd" -- moves \
##     <animation-library-folder> "$PWD/client/people"
##
## The two folders are the unzipped Quaternius "Universal Animation Library [Standard]" and
## "Universal Base Characters [Standard]". The output folder must lie inside the project the script runs in.
## Nothing from the downloads is executed: the glTF files are read as data, by Godot's own importer.

const CLIPS: Array[String] = ["Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop"]
## What the two people do that is not walking: they fall, whole; and they kneel, which is one moment of a clip and is kept as a pose.
const MOVES: Array[String] = ["Death01"]
const POSES := {"Kneel": ["Fixing_Kneeling", 2.0]}
const MOVES_NAME := "moves.res"
## The calm walk of the two people, made of two of the pack's clips, which set their feet down at the same moments: the
## body and the legs of the one, whose trunk is upright and its shoulders level, and the arms of the other, which swing.
## Both step 0.65 m, a stroll of 1 m/s; hurried to 1.7 m/s that is a patter of small steps. So the step is made longer: the
## ground goes by under a standing foot STRIDE times as fast, and the foot comes forward as much farther. The knees are
## bent anew to reach it. The foot keeps its slant, so it comes down on the heel as before; but the heel comes up a
## little more before the toes leave the ground, as it must for so long a step, and the foot is lifted less on its way
## forward: LIFT times its height over the ground. As it leaves the ground it is raised by TOES_UP, in metres, where the clip
## drags the toes.
const STROLL := "Stroll"
const STROLL_BODY := "Walk_Formal_Loop"
const STROLL_ARMS := "Walk_Loop"
const STROLL_KEYS := 40
const STRIDE := 1.15
const LIFT := 0.35
const TOES_UP := 0.03
## How much more the heel comes up, in degrees. The clip's right heel comes up less than its left, so it is given more.
const HEEL := {"Left": 8.0, "Right": 12.0}
## The height of the hips over the ground, in metres, on the average and how much lower and higher they go: lowest as a heel comes
## down, highest over the standing leg.
const HIPS_MEAN := 0.881
const HIPS_SWAY := 0.023
## The clip's own ground, in metres a second; where its heel comes down before the hips, in metres; and when the toes leave the ground, in seconds.
const CLIP_GROUND := 0.98
const CLIP_REACH := 0.317
const TOES_LEAVE := 0.67
## The ankle's and the ball's height over the ground when the foot is flat on it, in this skeleton.
const FLAT_ANKLE := 0.103
const FLAT_BALL := 0.016
const BODY_SOURCE := "Base Characters/Godot - UE/Superhero_Male_FullBody.gltf"
const ANIMATION_SOURCE := "Unreal-Godot/UAL1_Standard.glb"
const ROOT_MOTION_SOURCE := "Unreal-Godot/UAL1_Standard_RM.glb"
const BODY_NAME := "body"
const LIBRARY_NAME := "locomotion.tres"
const TEMPORARY_FOLDER := "quaternius-extract-tmp"
## Today's capsule colour, on every surface. glTF's baseColorFactor is linear, Godot's albedo is not: the tool
## writes the linear value, so the imported albedo is this colour.
const FLAT_ALBEDO := Color(0.85, 0.55, 0.25)
## The skeleton's path in the scene Godot's glTF importer makes of both packs.
const SKELETON_PATH := "PATH:Armature/Skeleton3D"

## SkeletonProfileHumanoid bone -> Unreal-mannequin joint, for the bones that are not one per side.
const CENTRE_BONES := {
	"Root": "root", "Hips": "pelvis", "Spine": "spine_01", "Chest": "spine_02", "UpperChest": "spine_03",
	"Neck": "neck_01", "Head": "Head",
}
## The same for one side: "%s" is "Left"/"Right" in the profile, the suffix "_l"/"_r" in the source.
const SIDE_BONES := {
	"Shoulder": "clavicle", "UpperArm": "upperarm", "LowerArm": "lowerarm", "Hand": "hand",
	"ThumbMetacarpal": "thumb_01", "ThumbProximal": "thumb_02", "ThumbDistal": "thumb_03",
	"IndexProximal": "index_01", "IndexIntermediate": "index_02", "IndexDistal": "index_03",
	"MiddleProximal": "middle_01", "MiddleIntermediate": "middle_02", "MiddleDistal": "middle_03",
	"RingProximal": "ring_01", "RingIntermediate": "ring_02", "RingDistal": "ring_03",
	"LittleProximal": "pinky_01", "LittleIntermediate": "pinky_02", "LittleDistal": "pinky_03",
	"UpperLeg": "thigh", "LowerLeg": "calf", "Foot": "foot", "Toes": "ball",
}


func _init() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() == 3 and args[0] == "moves":
		quit(_run_moves(args[1], args[2]))
		return
	if args.size() != 3:
		printerr("usage: godot --headless --path client --script extract.gd -- <animation-folder> <characters-folder> <output-folder>")
		quit(2)
		return
	quit(_run(args[0], args[1], args[2]))


func _run(animation_folder: String, characters_folder: String, output_folder: String) -> int:
	var out_res := ProjectSettings.localize_path(output_folder.simplify_path())
	if not out_res.begins_with("res://"):
		printerr("the output folder must lie inside the project: ", output_folder)
		return 1
	var temporary_res := out_res.get_base_dir().path_join(TEMPORARY_FOLDER)
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(out_res))
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(temporary_res))

	var bone_map := _bone_map()
	if bone_map == null:
		return 1

	var failed := _write_body(characters_folder.path_join(BODY_SOURCE), out_res, bone_map)
	if failed == OK:
		failed = _copy_for_import(animation_folder.path_join(ANIMATION_SOURCE), temporary_res, bone_map)
	if failed == OK:
		failed = _import_project()
	if failed == OK:
		failed = _write_library(temporary_res.path_join(ANIMATION_SOURCE.get_file()), out_res.path_join(LIBRARY_NAME))
	if failed == OK:
		failed = _print_natural_speeds(animation_folder.path_join(ROOT_MOTION_SOURCE))
	_remove_temporary(temporary_res)
	return failed


func _run_moves(animation_folder: String, output_folder: String) -> int:
	var out_res := ProjectSettings.localize_path(output_folder.simplify_path())
	if not out_res.begins_with("res://"):
		printerr("the output folder must lie inside the project: ", output_folder)
		return 1
	var temporary_res := out_res.get_base_dir().path_join(TEMPORARY_FOLDER)
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(temporary_res))
	var bone_map := _bone_map()
	if bone_map == null:
		return 1
	var failed := _copy_for_import(animation_folder.path_join(ANIMATION_SOURCE), temporary_res, bone_map)
	if failed == OK:
		failed = _import_project()
	if failed == OK:
		failed = _write_library(temporary_res.path_join(ANIMATION_SOURCE.get_file()), out_res.path_join(MOVES_NAME), MOVES, POSES, true)
	_remove_temporary(temporary_res)
	return failed


## The map from the humanoid profile to the source joints; null if a required profile bone has no joint.
func _bone_map() -> BoneMap:
	var profile := SkeletonProfileHumanoid.new()
	var bone_map := BoneMap.new()
	bone_map.profile = profile
	var pairs := CENTRE_BONES.duplicate()
	for side in [["Left", "_l"], ["Right", "_r"]]:
		for bone: String in SIDE_BONES:
			pairs[side[0] + bone] = SIDE_BONES[bone] + side[1]
	for bone: String in pairs:
		bone_map.set_skeleton_bone_name(StringName(bone), StringName(pairs[bone]))

	var unmapped: Array[String] = []
	var missing_required: Array[String] = []
	for i in profile.bone_size:
		var bone := profile.get_bone_name(i)
		if bone_map.get_skeleton_bone_name(bone) == &"":
			unmapped.append(String(bone))
			if profile.is_required(i):
				missing_required.append(String(bone))
	print("bone map: %d of %d profile bones mapped; unmapped: %s" % [profile.bone_size - unmapped.size(), profile.bone_size, ", ".join(unmapped)])
	if not missing_required.is_empty():
		printerr("required profile bones without a joint: ", ", ".join(missing_required))
		return null
	print("bone map: every required profile bone is mapped")
	return bone_map


## The body without images and textures: meshes, skin and joints as they are, every material flat.
func _write_body(source: String, out_res: String, bone_map: BoneMap) -> int:
	var data: Variant = JSON.parse_string(FileAccess.get_file_as_string(source))
	if not data is Dictionary:
		printerr("cannot read the body: ", source)
		return 1
	var gltf: Dictionary = data
	gltf.erase("images")
	gltf.erase("textures")
	gltf.erase("samplers")
	for material: Dictionary in gltf.get("materials", []):
		for key in ["normalTexture", "occlusionTexture", "emissiveTexture"]:
			material.erase(key)
		var pbr: Dictionary = material.get_or_add("pbrMetallicRoughness", {})
		pbr.erase("baseColorTexture")
		pbr.erase("metallicRoughnessTexture")
		var linear := FLAT_ALBEDO.srgb_to_linear()
		pbr["baseColorFactor"] = [linear.r, linear.g, linear.b, 1.0]
	var buffers: Array = gltf["buffers"]
	if buffers.size() != 1:
		printerr("the body should have one buffer, it has ", buffers.size())
		return 1
	var bin_source := source.get_base_dir().path_join(buffers[0]["uri"])
	buffers[0]["uri"] = BODY_NAME + ".bin"

	var out := ProjectSettings.globalize_path(out_res)
	var failed := DirAccess.copy_absolute(bin_source, out.path_join(BODY_NAME + ".bin"))
	if failed != OK:
		printerr("cannot copy the body's buffer: ", bin_source)
		return failed
	var file := FileAccess.open(out.path_join(BODY_NAME + ".gltf"), FileAccess.WRITE)
	file.store_string(_json(gltf, "") + "\n")
	file.close()
	return _write_import(out.path_join(BODY_NAME + ".gltf.import"), bone_map)


func _copy_for_import(source: String, temporary_res: String, bone_map: BoneMap) -> int:
	var copy := ProjectSettings.globalize_path(temporary_res).path_join(source.get_file())
	var failed := DirAccess.copy_absolute(source, copy)
	if failed != OK:
		printerr("cannot copy the animation library: ", source)
		return failed
	return _write_import(copy + ".import", bone_map)


## The scene importer's settings: the bone map to SkeletonProfileHumanoid on the skeleton, and tracks of joints the
## profile has no bone for removed. An existing file keeps its uid and other settings.
func _write_import(path: String, bone_map: BoneMap) -> int:
	var config := ConfigFile.new()
	if FileAccess.file_exists(path):
		config.load(path)
	config.set_value("remap", "importer", "scene")
	config.set_value("remap", "type", "PackedScene")
	var subresources: Dictionary = config.get_value("params", "_subresources", {})
	var nodes: Dictionary = subresources.get_or_add("nodes", {})
	var skeleton: Dictionary = nodes.get_or_add(SKELETON_PATH, {})
	skeleton["retarget/bone_map"] = bone_map
	skeleton["retarget/remove_tracks/unmapped_bones"] = true
	config.set_value("params", "_subresources", subresources)
	return config.save(path)


func _import_project() -> int:
	var output: Array = []
	var project := ProjectSettings.globalize_path("res://")
	var code := OS.execute(OS.get_executable_path(), ["--headless", "--path", project, "--import"], output, true)
	if code != 0:
		printerr("the import failed (exit %d):\n%s" % [code, "".join(output)])
		return 1
	return OK


func _write_library(imported_res: String, library_res: String, clips: Array[String] = CLIPS, poses := {}, with_stroll := false) -> int:
	var packed := load(imported_res) as PackedScene
	if packed == null:
		printerr("cannot load the imported animation library: ", imported_res)
		return 1
	var scene := packed.instantiate()
	var player := _find_player(scene)
	if player == null:
		printerr("the imported animation library has no AnimationPlayer")
		scene.free()
		return 1
	var profile := SkeletonProfileHumanoid.new()
	var library := AnimationLibrary.new()
	var failed := OK
	for clip in clips:
		var imported := _imported_name(player, clip)
		if imported.is_empty():
			printerr("missing clip: ", clip, "; there are ", player.get_animation_list())
			failed = 1
			continue
		var animation := player.get_animation(imported).duplicate(true) as Animation
		if clip.ends_with("_Loop") and animation.loop_mode != Animation.LOOP_LINEAR:
			printerr(clip, " does not loop")
			failed = 1
		for track in animation.get_track_count():
			var bone := String(animation.track_get_path(track).get_concatenated_subnames())
			if profile.find_bone(bone) < 0:
				printerr("%s: track %s does not name a profile bone" % [clip, animation.track_get_path(track)])
				failed = 1
		library.add_animation(clip, animation)
	for pose: String in poses:
		var whole := player.get_animation(_imported_name(player, poses[pose][0]))
		library.add_animation(pose, _moment(whole, poses[pose][1]))
	if with_stroll:
		library.add_animation(STROLL, _stroll(player, _find_skeleton(scene)))
	scene.free()
	if failed != OK:
		return failed
	# Not compressed: the tests read the movements' names in the file.
	failed = ResourceSaver.save(library, library_res)
	if failed == OK:
		print("wrote ", library_res, ": ", ", ".join(library.get_animation_list()))
	return failed


## One moment of a clip, as a clip in which nothing moves.
func _moment(whole: Animation, at: float) -> Animation:
	var still := Animation.new()
	still.length = 1.0
	still.loop_mode = Animation.LOOP_LINEAR
	for track in whole.get_track_count():
		var kind := whole.track_get_type(track)
		var made := still.add_track(kind)
		still.track_set_path(made, whole.track_get_path(track))
		match kind:
			Animation.TYPE_POSITION_3D: still.position_track_insert_key(made, 0.0, whole.position_track_interpolate(track, at))
			Animation.TYPE_ROTATION_3D: still.rotation_track_insert_key(made, 0.0, whole.rotation_track_interpolate(track, at))
			Animation.TYPE_SCALE_3D: still.scale_track_insert_key(made, 0.0, whole.scale_track_interpolate(track, at))
	return still


## The calm walk (see STROLL). It is worked out in the skeleton's own space, where the model faces +z and stands on y = 0.
func _stroll(player: AnimationPlayer, skeleton: Skeleton3D) -> Animation:
	var body := player.get_animation(_imported_name(player, STROLL_BODY))
	var made := body.duplicate(true) as Animation
	_take_arms(made, player.get_animation(_imported_name(player, STROLL_ARMS)))
	var hips_track := _emptied(made, "Hips", Animation.TYPE_POSITION_3D)
	var tracks := {}
	for side: String in HEEL:
		for bone: String in ["UpperLeg", "LowerLeg", "Foot", "Toes"]:
			tracks[side + bone] = _emptied(made, side + bone, Animation.TYPE_ROTATION_3D)

	var straightest := 0.0
	for key in STROLL_KEYS + 1:
		var at := body.length * key / STROLL_KEYS
		var root := _posed(body, skeleton, "Root", at)
		var was := root * _posed(body, skeleton, "Hips", at)
		var hips := was
		hips.origin.y = HIPS_MEAN - HIPS_SWAY * cos(4.0 * PI * key / STROLL_KEYS)
		made.position_track_insert_key(hips_track, at, root.affine_inverse() * hips.origin / skeleton.motion_scale)
		for side: String in HEEL:
			var leg := _leg_at(body, skeleton, side, was, at)
			var hip := hips * _posed(body, skeleton, side + "UpperLeg", at).origin
			straightest = maxf(straightest, hip.distance_to(leg.ankle) / (leg.thigh + leg.shin))
			var turned := _bent(leg, hip)
			made.rotation_track_insert_key(tracks[side + "UpperLeg"], at, _local(hips.basis, turned[0]))
			made.rotation_track_insert_key(tracks[side + "LowerLeg"], at, _local(turned[0], turned[1]))
			made.rotation_track_insert_key(tracks[side + "Foot"], at, _local(turned[1], leg.foot))
			made.rotation_track_insert_key(tracks[side + "Toes"], at, _local(leg.foot, leg.toes))
	print("stroll: a leg is drawn out to %.2f %% of its length at the most" % (straightest * 100))
	return made


## The arms of one clip in place of another's: every bone of them, by the turns they have on the trunk.
func _take_arms(made: Animation, arms: Animation) -> void:
	for track in made.get_track_count():
		var bone := String(made.track_get_path(track).get_concatenated_subnames())
		var of_arm := ["Shoulder", "Arm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little"].any(func(part: String) -> bool: return bone.contains(part))
		if not of_arm or made.track_get_type(track) != Animation.TYPE_ROTATION_3D:
			continue
		var from := _track_of(arms, bone, Animation.TYPE_ROTATION_3D)
		_emptied(made, bone, Animation.TYPE_ROTATION_3D)
		for key in arms.track_get_key_count(from):
			made.rotation_track_insert_key(track, arms.track_get_key_time(from, key), arms.track_get_key_value(from, key))


## A leg as the clip has it at a moment, and where its ankle is to be and how the foot is to slant in the longer step.
func _leg_at(clip: Animation, skeleton: Skeleton3D, side: String, hips: Transform3D, at: float) -> Dictionary:
	var upper := hips * _posed(clip, skeleton, side + "UpperLeg", at)
	var lower := upper * _posed(clip, skeleton, side + "LowerLeg", at)
	var foot := lower * _posed(clip, skeleton, side + "Foot", at)
	var toes := foot * _posed(clip, skeleton, side + "Toes", at)
	# The time since its heel came down: the left one's does as the clip begins, the right one's half way through.
	var since := fposmod(at - (0.0 if side == "Left" else clip.length / 2.0), clip.length)
	var over_ground := maxf(0.0, minf(foot.origin.y - FLAT_ANKLE, toes.origin.y - FLAT_BALL))
	var raised := TOES_UP * smoothstep(0.65, 0.74, since) * (1.0 - smoothstep(0.80, 1.0, since)) - (1.0 - LIFT) * over_ground * smoothstep(0.72, 0.95, since)
	var ball := toes.origin + Vector3(0, raised, _farther(since, clip.length))
	var heel_up := smoothstep(0.30, 0.64, since) if since < 0.72 else 1.0 - smoothstep(0.72, 1.10, since)
	var slant := Basis(Vector3.RIGHT, deg_to_rad(HEEL[side]) * heel_up)
	return {
		"knee_was": lower.origin - upper.origin, "shin_was": foot.origin - lower.origin,
		"upper": upper.basis, "lower": lower.basis, "foot": slant * foot.basis, "toes": toes.basis,
		"thigh": upper.origin.distance_to(lower.origin), "shin": lower.origin.distance_to(foot.origin),
		"ankle": ball + slant * (foot.origin - toes.origin),
	}


## How much farther ahead a foot is than in the clip, this long after its heel came down: while it stands it goes back with
## the faster ground, and on its way forward it catches that up.
func _farther(since: float, length: float) -> float:
	var standing := func(time: float) -> float: return (STRIDE - 1.0) * (CLIP_REACH - CLIP_GROUND * time)
	if since <= TOES_LEAVE:
		return standing.call(since)
	var part := (since - TOES_LEAVE) / (length - TOES_LEAVE)
	var arrives := -(STRIDE - 1.0) * CLIP_GROUND * (length - TOES_LEAVE)
	return lerpf(standing.call(TOES_LEAVE), standing.call(0.0), part * part * (3.0 - 2.0 * part)) + arrives * part * part * (part - 1.0)


## The turns of the upper and the lower leg, in the skeleton's space, that put the ankle where it is to be.
func _bent(leg: Dictionary, hip: Vector3) -> Array[Basis]:
	var way: Vector3 = leg.ankle - hip
	var far := minf(way.length(), leg.thigh + leg.shin - 0.0001)
	var along := way.normalized()
	# The knee goes straight ahead, but for how far out or in the clip has it: a leg that is nearly straight says too little of it.
	var out: Vector3 = leg.knee_was + Vector3(0, 0, 0.3)
	out = (out - along * out.dot(along)).normalized()
	var on_way: float = (leg.thigh * leg.thigh - leg.shin * leg.shin + far * far) / (2.0 * far)
	var knee := along * on_way + out * sqrt(maxf(0.0, leg.thigh * leg.thigh - on_way * on_way))
	return [
		Basis(Quaternion(leg.knee_was.normalized(), knee.normalized())) * leg.upper,
		Basis(Quaternion(leg.shin_was.normalized(), (along * far - knee).normalized())) * leg.lower,
	]


func _local(parent: Basis, child: Basis) -> Quaternion:
	return (parent.orthonormalized().inverse() * child.orthonormalized()).get_rotation_quaternion()


## A bone's pose in a clip at a moment: its rest where the clip does not move it.
func _posed(clip: Animation, skeleton: Skeleton3D, bone: String, at: float) -> Transform3D:
	var pose := skeleton.get_bone_rest(skeleton.find_bone(bone))
	var place := _track_of(clip, bone, Animation.TYPE_POSITION_3D)
	var turn := _track_of(clip, bone, Animation.TYPE_ROTATION_3D)
	if turn >= 0:
		pose.basis = Basis(clip.rotation_track_interpolate(turn, at))
	if place >= 0:
		pose.origin = clip.position_track_interpolate(place, at) * skeleton.motion_scale
	return pose


func _track_of(clip: Animation, bone: String, kind: Animation.TrackType) -> int:
	for track in clip.get_track_count():
		if clip.track_get_type(track) == kind and String(clip.track_get_path(track).get_concatenated_subnames()) == bone:
			return track
	return -1


## The number of a bone's track, without its keys.
func _emptied(clip: Animation, bone: String, kind: Animation.TrackType) -> int:
	var track := _track_of(clip, bone, kind)
	while clip.track_get_key_count(track) > 0:
		clip.track_remove_key(track, 0)
	return track


## Each clip's root joint travel in the root-motion file, horizontally, over one loop, divided by the loop's length.
func _print_natural_speeds(source: String) -> int:
	var document := GLTFDocument.new()
	var state := GLTFState.new()
	if document.append_from_file(source, state) != OK:
		printerr("cannot read the root-motion file: ", source)
		return 1
	var scene := document.generate_scene(state)
	var player := _find_player(scene)
	var skeleton := _find_skeleton(scene)
	if player == null or skeleton == null:
		printerr("the root-motion file has no AnimationPlayer or Skeleton3D")
		scene.free()
		return 1
	# The root joint's position is in the skeleton's space; this turns it into the scene's.
	var to_scene := Transform3D.IDENTITY
	var node: Node = skeleton
	while node != null and node is Node3D:
		to_scene = (node as Node3D).transform * to_scene
		node = node.get_parent()
	var root_path := String(player.get_node(player.root_node).get_path_to(skeleton)) + ":root"
	var failed := OK
	print("natural speeds, from ", source.get_file(), ": the root joint's horizontal travel over one loop / the loop's length")
	for clip in CLIPS:
		var imported := _imported_name(player, clip)
		if imported.is_empty():
			printerr("missing clip in the root-motion file: ", clip)
			failed = 1
			continue
		var animation := player.get_animation(imported)
		var track := animation.find_track(NodePath(root_path), Animation.TYPE_POSITION_3D)
		if track < 0:
			# Godot's glTF reader leaves out a track that never leaves the joint's rest: the root stands.
			print("  %s: 0.0000 m in %.4f s = 0.0000 m/s (no position track for %s: the root stays at rest)" % [clip, animation.length, root_path])
			continue
		var start := animation.position_track_interpolate(track, 0.0)
		var end := animation.position_track_interpolate(track, animation.length)
		var travel := to_scene.basis * (end - start)
		var horizontal := Vector2(travel.x, travel.z).length()
		print("  %s: %.4f m in %.4f s = %.4f m/s (vertical %.4f m)" % [clip, horizontal, animation.length, horizontal / animation.length, travel.y])
	scene.free()
	return failed


func _remove_temporary(temporary_res: String) -> void:
	var folder := ProjectSettings.globalize_path(temporary_res)
	for file in DirAccess.get_files_at(folder):
		DirAccess.remove_absolute(folder.path_join(file))
	DirAccess.remove_absolute(folder)
	var imported := ProjectSettings.globalize_path("res://.godot/imported")
	for file in DirAccess.get_files_at(imported):
		if file.begins_with(ANIMATION_SOURCE.get_file().get_basename() + "."):
			DirAccess.remove_absolute(imported.path_join(file))


## Godot's scene importer drops the "_Loop" ending as it marks a clip looping; the library keeps the source's names.
func _imported_name(player: AnimationPlayer, clip: String) -> String:
	for name in [clip, clip.trim_suffix("_Loop")]:
		if player.has_animation(name):
			return name
	return ""


func _find_player(node: Node) -> AnimationPlayer:
	if node is AnimationPlayer:
		return node
	for child in node.get_children():
		var found := _find_player(child)
		if found != null:
			return found
	return null


func _find_skeleton(node: Node) -> Skeleton3D:
	if node is Skeleton3D:
		return node
	for child in node.get_children():
		var found := _find_skeleton(child)
		if found != null:
			return found
	return null


## JSON with whole numbers written as integers, as glTF has them, and other numbers at full precision.
func _json(value: Variant, indent: String) -> String:
	var inner := indent + "  "
	match typeof(value):
		TYPE_DICTIONARY:
			var parts: Array[String] = []
			for key in value:
				parts.append(inner + JSON.stringify(str(key)) + ": " + _json(value[key], inner))
			return "{}" if parts.is_empty() else "{\n" + ",\n".join(parts) + "\n" + indent + "}"
		TYPE_ARRAY:
			var parts: Array[String] = []
			var flat := true
			for item in value:
				flat = flat and typeof(item) not in [TYPE_DICTIONARY, TYPE_ARRAY]
				parts.append(_json(item, inner))
			if flat:
				return "[" + ", ".join(parts) + "]"
			return "[\n" + inner + (",\n" + inner).join(parts) + "\n" + indent + "]"
		TYPE_FLOAT:
			var number: float = value
			if is_finite(number) and number == floorf(number) and absf(number) < 1e15:
				return str(int(number))
			return JSON.stringify(number, "", false, true)
		_:
			return JSON.stringify(value)
