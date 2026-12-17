import bpy, sys, math, mathutils
a = sys.argv[sys.argv.index("--") + 1:]; f, out = a[0], a[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f)
sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = 900; sc.render.resolution_y = 300
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
for i, (ang, nm) in enumerate([(0, "front"), (90, "side"), (180, "back")]):
    pass
# three cameras side by side via three renders stitched is heavy; do one render per view
import os
for ang, nm in [(0, "negY"), (90, "posX"), (180, "posY"), (270, "negX")]:
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    r = 4.5; t = math.radians(ang - 90)
    cam.location = (r * math.cos(t), r * math.sin(t), 1.2)
    d = mathutils.Vector((0, 0, .9)) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = 400; sc.render.resolution_y = 400
    sc.render.filepath = out + "_" + nm + ".png"; bpy.ops.render.render(write_still=True)
