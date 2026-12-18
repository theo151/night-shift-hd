"""Pack the Future Slums storefront materials, including transparent banner edges."""
from pathlib import Path
import json
from concurrent.futures import ThreadPoolExecutor
from PIL import Image,ImageOps
root=next(Path('../../Assets/Models').glob('*Slums*/KB3DTextures'))
files={p.stem.lower():p for p in root.rglob('*.png')}
out=Path('Assets/ThirdParty/KB3D/Tex')
def pack(key):
    n=key.replace('KB3D_','')
    def path(kind):return files.get((key+'_'+kind).lower())
    if not path('basecolor'):
        print('missing',key,flush=True)
        return
    def load(kind,mode='L',size=512,default=0):
        p=path(kind)
        if not p:return Image.new(mode,(size,size),default)
        with Image.open(p) as im:
            return im.convert(mode).resize((size,size),Image.Resampling.LANCZOS)
    def save(im,s):im.save(out/(n+'_'+s+'.png'),compress_level=2)
    size=1024 if any(a in n.lower() for a in ('atlas','trim','sign','food','screen','brick','wood')) else 512
    base=load('basecolor','RGB',size)
    if path('opacity'):base.putalpha(load('opacity',size=size))
    save(base,'basecolor')
    save(load('normal','RGB',size),'normal')
    if path('emissive'):save(load('emissive','RGB',size),'emissive')
    save(Image.merge('RGBA',(load('metallic'),load('ao',default=255),Image.new('L',(512,512)),ImageOps.invert(load('roughness',default=140)))),'mask')
with ThreadPoolExecutor(5) as pool:
    list(pool.map(pack,json.loads(Path('Assets/ThirdParty/KB3D/FTS/slots.json').read_text())))
