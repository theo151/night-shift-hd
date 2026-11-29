import json, struct, sys, numpy as np
def load(p):
    b = open(p, 'rb').read(); assert b[:4] == b'NSM1'; n = struct.unpack('<I', b[4:8])[0]
    h = json.loads(b[8:8 + n]); blob = b[8 + n:]
    return h, blob
def arr(blob, off, count, dt='<f4'): return np.frombuffer(blob, dt, count, off)
if __name__ == '__main__':
    h, blob = load(sys.argv[1])
    nodes = h['nodes']
    def world(i):
        import numpy as np
        from math import sqrt
        n = nodes[i]; t = np.array(n['t']); x, y, z, w = n['r']; s = np.array(n['s'])
        R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
        M = np.eye(4); M[:3, :3] = R * s; M[:3, 3] = t
        return M if n['parent'] < 0 else world(n['parent']) @ M
    roots = {}
    for i, n in enumerate(nodes):
        if n['mesh'] < 0: continue
        r = i
        while nodes[r]['parent'] >= 0: r = nodes[r]['parent']
        m = h['meshes'][n['mesh']]; P = arr(blob, m['p'], m['vc'] * 3).reshape(-1, 3)
        W = world(i); Pw = P @ W[:3, :3].T + W[:3, 3]
        lo, hi = Pw.min(0), Pw.max(0); k = nodes[r]['name']
        if k in roots: roots[k] = (np.minimum(roots[k][0], lo), np.maximum(roots[k][1], hi), roots[k][2] + m['vc'])
        else: roots[k] = (lo, hi, m['vc'])
    for k, (lo, hi, vc) in roots.items(): print(f'{k:22s} min {np.round(lo,2)} max {np.round(hi,2)} verts {vc}')
    print('mats', list(h['mats'])[:60]); print('clips', [(c['name'], c['frames']) for c in h['clips']])
