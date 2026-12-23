"""Cuts what the engine's movie writer made into a film for a telephone: H.264 and AAC in an MP4, by Blender and nothing else.

    blender --background --factory-startup --python tools/film/film.py -- <movie.avi> <log> <film.mp4> [megabytes, 24]

The log is the client's own: its lines "film: <name> is from picture <a> to <b>" say what is kept.
"""
import os
import re
import sys

import aud
import bpy
import numpy

LOUDEST, MOST_LOUDER = 0.9, 8.0

movie, log, out = sys.argv[sys.argv.index("--") + 1:][:3]
most = float((sys.argv[sys.argv.index("--") + 1:] + ["24"])[3])
with open(log, encoding="utf-8", errors="replace") as lines:
    shots = [(m[1], int(m[2]), int(m[3])) for m in re.finditer(r"^film: (.+) is from picture (\d+) to (\d+)$", lines.read(), re.M)]
if not shots:
    sys.exit("film: the log tells of no shot")

# The game leaves room for a shot; a telephone has none to give away. The whole film gets one and the same gain, so that what is quiet beside what stays so.
heard = aud.Sound(os.path.abspath(movie))
scene = bpy.context.scene
clip = bpy.data.movieclips.load(os.path.abspath(movie))
rate, (wide, high), length = round(clip.fps), clip.size, clip.frame_duration
samples, sampled = numpy.abs(heard.data()).max(axis=1), heard.specs[0]
peak = max(float(samples[int((a - 1) / rate * sampled):int(b / rate * sampled)].max(initial=0.0)) for _, a, b in shots)
gain = min(LOUDEST / max(peak, 1e-6), MOST_LOUDER)
print(f"film: the sound's peak is {peak:.2f}, made {gain:.1f} times louder", flush=True)
render = scene.render
render.fps, render.fps_base = rate, 1.0
render.resolution_x, render.resolution_y, render.resolution_percentage = wide, high, 100
# As it was drawn: no view of Blender's own over it.
scene.display_settings.display_device = "sRGB"
scene.view_settings.view_transform = "Standard"
scene.sequencer_colorspace_settings.name = "sRGB"

strips = scene.sequence_editor_create().strips
at = 1
for name, first, last in shots:
    last = min(last, length)
    for channel, new in ((1, strips.new_movie), (2, strips.new_sound)):
        strip = new(f"{name} {channel}", os.path.abspath(movie), channel, 1)
        # The strip's own first picture is the movie's first: what comes before the shot is cut away, and it is moved to where the last one ended.
        strip.frame_offset_start = first - 1
        strip.frame_offset_end = strip.frame_duration - last
        strip.frame_start = at - (first - 1)
        if channel == 2:
            strip.volume = gain
    print(f"film: {name}: {(last - first + 1) / rate:.2f} s from {(at - 1) / rate:.2f} s", flush=True)
    at += last - first + 1

scene.frame_start, scene.frame_end = 1, at - 1
seconds = (at - 1) / rate
render.image_settings.media_type = "VIDEO"
render.image_settings.file_format = "FFMPEG"
coded = render.ffmpeg
coded.format, coded.codec, coded.audio_codec = "MPEG4", "H264", "AAC"
coded.audio_bitrate, coded.audio_mixrate, coded.audio_channels = 160, 48000, "STEREO"
# So many bits a second as keep the film under its size, and never more than a telephone has use for.
coded.constant_rate_factor = "NONE"
coded.video_bitrate = int(min(most * 8000 * 0.94 / seconds - 160, 8000))
coded.minrate, coded.maxrate, coded.buffersize = 0, int(1.5 * coded.video_bitrate), 2 * coded.video_bitrate
coded.gopsize = 2 * rate
coded.ffmpeg_preset = "GOOD"
render.use_file_extension = False
render.filepath = os.path.abspath(out)
render.use_sequencer = True
bpy.ops.render.render(animation=True)
print(f"film: {out}: {seconds:.1f} s, {wide} x {high}, {rate} pictures a second, {os.path.getsize(out) / 1e6:.1f} MB", flush=True)
