# NSM: Night Shift mesh format, written from Blender, read by the Unity game (NsmLoader.cs).
# Layout: b"NSM1" | u32 headerLen | header JSON (utf-8) | binary blob (float32 / uint32, little endian).
# Axes: Blender (x, y, z) -> Unity (-x, z, -y): Blender -Y (our model front) becomes Unity +Z, no mirroring;
# triangle winding is reversed for Unity's clockwise front faces.
# Rigidly-skinned meshes (100% one bone) are re-parented to the bone node; actions are sampled to per-bone TRS keys.
import bpy, bmesh, json, struct, os, math
from mathutils import Matrix, Vector, Quaternion
C3 = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
C4 = C3.to_4x4(); C4i = C4.inverted()
def cv(v): return (-v[0], v[2], -v[1])
def cmat(m): return C4 @ m @ C4i
def trs(m):
    m = cmat(m); t, q, s = m.decompose()
    return [round(t.x, 5), round(t.y, 5), round(t.z, 5)], [round(q.x, 6), round(q.y, 6), round(q.z, 6), round(q.w, 6)], [round(s.x, 5), round(s.y, 5), round(s.z, 5)]

class Writer:
    def __init__(self): self.blob = bytearray(); self.meshes = []; self.nodes = []; self.mats = {}; self.clips = []; self.roots = []; self.images = {}
    def put(self, fmt, arr):
        off = len(self.blob); self.blob += struct.pack('<%d%s' % (len(arr), fmt), *arr); return off
    def material(self, m):
        if m is None: return 'Default'
        if m.name in self.mats: return m.name
        d = dict(base=[.8, .8, .8], alpha=1.0, metal=0.0, rough=.5, emit=[0, 0, 0], coat=0.0, tex=None)
        nt = m.node_tree
        bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None) if nt else None
        if bsdf:
            I = bsdf.inputs
            bc = I['Base Color']; d['base'] = list(bc.default_value[:3])
            if bc.is_linked:
                n = bc.links[0].from_node
                if n.type == 'TEX_IMAGE' and n.image: d['tex'] = self.image(n.image)
            d['metal'] = I['Metallic'].default_value; d['rough'] = I['Roughness'].default_value
            d['alpha'] = I['Alpha'].default_value
            ec = I['Emission Color'].default_value; es = I['Emission Strength'].default_value
            d['emit'] = [ec[0] * es, ec[1] * es, ec[2] * es]
            if 'Coat Weight' in I: d['coat'] = I['Coat Weight'].default_value
        else:
            d['base'] = list(m.diffuse_color[:3])
        self.mats[m.name] = d; return m.name
    def image(self, img):
        n = bpy.path.clean_name(img.name).replace('.png', '')
        if n not in self.images: self.images[n] = img
        return n
    def mesh(self, ob, space=None):
        """mesh of an evaluated object, vertices in object space (or transformed by `space`)"""
        dg = bpy.context.evaluated_depsgraph_get(); eo = ob.evaluated_get(dg)
        me = eo.to_mesh()
        me.calc_loop_triangles()
        uvl = me.uv_layers.active.data if me.uv_layers.active else None
        cn = me.corner_normals
        sm = space if space is not None else Matrix.Identity(4); nm = sm.to_3x3().inverted().transposed()
        verts = {}; P = []; N = []; UV = []; subs = {}
        for tri in me.loop_triangles:
            mi = tri.material_index; idx = []
            for li in tri.loops:
                vi = me.loops[li].vertex_index
                p = sm @ me.vertices[vi].co; n = (nm @ Vector(cn[li].vector)).normalized()
                uv = uvl[li].uv if uvl else (0, 0)
                key = (round(p.x, 5), round(p.y, 5), round(p.z, 5), round(n.x, 3), round(n.y, 3), round(n.z, 3), round(uv[0], 5), round(uv[1], 5))
                k = verts.get(key)
                if k is None:
                    k = len(P) // 3; verts[key] = k; P += cv(p); N += cv(n); UV += [uv[0], uv[1]]
                idx.append(k)
            subs.setdefault(mi, []).extend([idx[0], idx[2], idx[1]])
        mats = [s.material for s in ob.material_slots] if ob.material_slots else [None]
        out = dict(name=ob.name, vc=len(P) // 3, p=self.put('f', P), n=self.put('f', N), uv=self.put('f', UV), sub=[])
        for mi in sorted(subs):
            ii = subs[mi]; m = mats[mi] if mi < len(mats) else None
            out['sub'].append(dict(mat=self.material(m), off=self.put('I', ii), ic=len(ii)))
        eo.to_mesh_clear()
        if out['vc'] == 0: return -1
        self.meshes.append(out); return len(self.meshes) - 1
    def node(self, name, parent, local, mesh=-1, extra=None):
        t, q, s = trs(local)
        d = dict(name=name, parent=parent, t=t, r=q, s=s, mesh=mesh)
        if extra: d.update(extra)
        self.nodes.append(d); return len(self.nodes) - 1
    def add_tree(self, ob, parent=-1):
        """object hierarchy as nodes; meshes in object space"""
        local = ob.matrix_parent_inverse @ ob.matrix_basis if ob.parent else ob.matrix_basis
        if parent == -1: local = Matrix.Identity(4)   # roots sit at the origin
        mi = self.mesh(ob) if ob.type in ('MESH', 'CURVE', 'FONT') else -1
        me = self.node(ob.name, parent, local, mi)
        if parent == -1: self.roots.append(me)
        for c in ob.children:
            if c.type == 'ARMATURE': self.add_rig(c, me)
            else: self.add_tree(c, me)
        return me
    def add_rig(self, arm, parent):
        """armature: bones become nodes (rest pose); rigid meshes ride their bone"""
        bi = {}
        rootn = self.node(arm.name, parent, arm.matrix_parent_inverse @ arm.matrix_basis if arm.parent else Matrix.Identity(4))
        if parent == -1: self.roots.append(rootn)
        for b in arm.data.bones:
            local = (b.parent.matrix_local.inverted() @ b.matrix_local) if b.parent else b.matrix_local
            bi[b.name] = self.node(b.name, bi[b.parent.name] if b.parent else rootn, local, -1, dict(bone=1))
        kids = [c for c in bpy.data.objects if c.parent == arm and c.type == 'MESH']
        for ob in kids:
            vg = None
            if ob.vertex_groups:
                w = {}
                for v in ob.data.vertices:
                    for g in v.groups: w[g.group] = w.get(g.group, 0) + g.weight
                if w: vg = ob.vertex_groups[max(w, key=w.get)].name
            if vg and vg in bi:
                b = arm.data.bones[vg]
                space = (arm.matrix_world @ b.matrix_local).inverted() @ ob.matrix_world
                mi = self.mesh_noskin(ob, space)
                self.node(ob.name, bi[vg], Matrix.Identity(4), mi)
            else:
                mi = self.mesh_noskin(ob, arm.matrix_world.inverted() @ ob.matrix_world)
                self.node(ob.name, rootn, Matrix.Identity(4), mi)
        return rootn, bi
    def mesh_noskin(self, ob, space):
        mods = [(m, m.show_viewport) for m in ob.modifiers if m.type == 'ARMATURE']
        for m, _ in mods: m.show_viewport = False
        r = self.mesh(ob, space)
        for m, v in mods: m.show_viewport = v
        return r
    def clips_from(self, arm, actions, fps=30):
        sc = bpy.context.scene
        if arm.animation_data is None: arm.animation_data_create()
        ad = arm.animation_data; old = ad.action
        for tr in ad.nla_tracks: tr.mute = True
        bones = [b.name for b in arm.data.bones]
        for act in actions:
            ad.action = act
            if hasattr(ad, 'action_slot') and act.slots: ad.action_slot = act.slots[0]
            f0, f1 = act.frame_range; n = max(2, int(round((f1 - f0) / sc.render.fps * fps)) + 1)
            keys = {b: [] for b in bones}
            for i in range(n):
                f = f0 + (f1 - f0) * i / (n - 1); sc.frame_set(int(f), subframe=f - int(f))
                for b in bones:
                    pb = arm.pose.bones[b]; bb = pb.bone
                    rest = (bb.parent.matrix_local.inverted() @ bb.matrix_local) if bb.parent else bb.matrix_local
                    t, q, s = trs(rest @ pb.matrix_basis); keys[b].append(t + q + s)
            flat = []
            for b in bones: flat += [x for k in keys[b] for x in k]
            self.clips.append(dict(name=act.name, frames=n, fps=fps, bones=bones, off=self.put('f', flat)))
        ad.action = old
    def save(self, path, extra=None, imgdir=None):
        hdr = dict(meshes=self.meshes, nodes=self.nodes, roots=self.roots, mats=self.mats, clips=self.clips, images=sorted(self.images))
        if extra: hdr.update(extra)
        js = json.dumps(hdr, separators=(',', ':')).encode('utf-8')
        with open(path, 'wb') as f: f.write(b'NSM1'); f.write(struct.pack('<I', len(js))); f.write(js); f.write(self.blob)
        if imgdir:
            os.makedirs(imgdir, exist_ok=True)
            for n, img in self.images.items():
                p = os.path.join(imgdir, n + '.png')
                img2 = img.copy(); img2.filepath_raw = p; img2.file_format = 'PNG'; img2.save(); bpy.data.images.remove(img2)
        return dict(bytes=os.path.getsize(path), meshes=len(self.meshes), nodes=len(self.nodes), clips=len(self.clips), mats=len(self.mats))
