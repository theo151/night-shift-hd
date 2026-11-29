import { buildSignAtlasHD } from '../ns3/src/render/signsHD.js';
window.run = async () => { await document.fonts.ready; const a = buildSignAtlasHD(3);
  const slots = {}; for (const k of ['v','h','sq','bb','wall']) slots[k] = a[k].map(s => ({ uv: s.uv, col: s.col, aspect: s.aspect, frames: s.frames || 1, fw: s.fw || 0 }));
  return { png: a.canvas.toDataURL('image/png'), slots: JSON.stringify(slots) }; };
