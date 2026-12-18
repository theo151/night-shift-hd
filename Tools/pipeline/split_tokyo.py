"""Run from Unity project root. Extract selected owned OBJ groups in metres for KitFactory."""
from collections import defaultdict
from pathlib import Path

source = next(Path("../../Assets/Models").glob("*Tokyo*/*.obj"))
out = Path("Assets/ThirdParty/KB3D/NT2")
out.mkdir(parents=True, exist_ok=True)
groups = defaultdict(list)
for chunk in source.read_bytes().split(b"# object ")[1:]:
    key = chunk.split(b"_", 1)[0]
    if key in b"LargeD LargeF LargeB MediumF MediumH MediumI SmallA SmallC SmallH".split():
        groups[key.decode()].append(chunk.decode("ascii").splitlines())

for key, chunks in groups.items():
    verts = [tuple(map(float, line.split()[1:])) for chunk in chunks for line in chunk if line.startswith("v ")]
    offset = [(min(a)+max(a))/2 if i != 1 else min(a) for i,a in enumerate(zip(*verts))]
    vi = ti = 0
    with (out / ("NT2_"+key+".obj")).open("w",newline="\n") as f:
        for chunk in chunks:
            for line in chunk:
                if line.startswith("v "):
                    xyz = map(float,line.split()[1:])
                    print("v", *("%.6f" % ((v-c)*.01) for v,c in zip(xyz,offset)),file=f)
                    vi += 1
                elif line.startswith("vt "):
                    print(line,file=f)
                    ti += 1
                elif line.startswith("f "):
                    face = []
                    for pair in line.split()[1:]:
                        if "/" not in pair:
                            face.append(str(vi+int(pair)+1))
                            continue
                        v,t = map(int,pair.split("/"))
                        assert -vi <= v < 0 and -ti <= t < 0
                        face.append(f"{vi+v+1}/{ti+t+1}")
                    print("f",*face,file=f)
                elif line.startswith(("g ","usemtl ","s ")):
                    print(line,file=f)
    print(key,vi)
