import bpy, sys, math, os
blend, out = sys.argv[sys.argv.index("--")+1:][:2]
views = sys.argv[sys.argv.index("--")+3:]
bpy.ops.wm.open_mainfile(filepath=blend)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = 32
sc.cycles.use_denoising = False
sc.render.resolution_x, sc.render.resolution_y = 960, 540
sc.render.image_settings.file_format = "JPEG"
cam = sc.camera
for v in views:
    name, x, y, h, pitch = v.split(",")
    x, y, h, pitch = map(float, (x, y, h, pitch))
    cam.location = (x, y, h)
    cam.rotation_euler = (math.radians(90 - pitch), 0, 0)
    sc.render.filepath = os.path.join(out, name + ".jpg")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", name)
