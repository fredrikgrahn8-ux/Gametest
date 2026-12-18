# Terrain3D, as brought in

- What: Terrain3D v1.1.0-stable, a GDExtension for Godot (MIT, see LICENSE.txt in this folder).
- From: https://github.com/TokisanGames/Terrain3D/releases/download/v1.1.0-stable/Terrain3D_v1.1.0-stable.zip
- SHA-256 of that zip: 51b78bc758f5759cbc8eaaab14e5cf4e8661717e265fdd760f5abf945f15b243
- Fetched: 18 December 2026. The files below are the zip's `addons/terrain_3d/` unchanged, except for what is left out.
  The zip's `demo/` folder is not brought in.

## Left out

- `csharp/` (the C# bindings, twelve `.cs` files): the client calls Terrain3D through `ClassDB` and `Call`, so the
  bindings are not needed and would be code to keep in step with the build.
- Native libraries for other platforms, in `bin/`: all Android, iOS, macOS and web ones, and the Windows arm64 ones.
  Kept: `libterrain.linux.{debug,release}.x86_64.so` (the editor and a Linux run) and
  `libterrain.windows.{debug,release}.x86_64.dll` (the Windows export carries the release one).
  `terrain.gdextension` still names the missing files; Godot only reads the entries for the platform it runs on.

Nothing else is left out; the editor plugin's scripts are kept (the plugin is not enabled in `project.godot`).

## Godot 4.7.1 and the first import

With a fresh checkout, `godot --headless --path client --import` segfaulted (exit 139) at the end of the first
import, whenever Godot met this extension for the first time (`.godot/extension_list.cfg` did not list it). It was
the same with the editor scripts left out, without the extension's icon, with the release library in the editor's
place, and with Terrain3D v1.0.2. With the line below in `client/.godot/extension_list.cfg`, a clean import
exits 0 and logs no ERROR (checked three times from a clean `.godot`). So that one file is committed, and
`client/.gitignore` lets it through. Godot rewrites it with the same content.

    res://addons/terrain_3d/terrain.gdextension
