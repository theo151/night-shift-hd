using System.IO;
using UnityEngine;
using NightShift;
namespace Reclaim
{
    public static class Dump
    {
        public static void Run(string dir)
        {
            foreach (var name in new[] { "Leaves", "Vine", "Moss", "WinLit", "WinTV", "Sign", "Wall_concrete", "Asphalt", "Steam" })
            {
                var m = Mats.City(name); if (m == null) continue;
                Debug.Log($"[Dump] {name}: shader={m.shader.name} kw={string.Join(",", m.shaderKeywords)} rq={m.renderQueue}");
                foreach (var p in new[] { "_BaseColor", "_EmissiveColor" }) if (m.HasProperty(p)) Debug.Log($"[Dump]   {p}={m.GetColor(p)}");
                foreach (var p in new[] { "_AlphaCutoff", "_AlphaCutoffEnable", "_DoubleSidedEnable", "_Smoothness", "_Metallic", "_NormalScale", "_SmoothnessRemapMax" }) if (m.HasProperty(p)) Debug.Log($"[Dump]   {p}={m.GetFloat(p)}");
                foreach (var p in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap", "_EmissiveColorMap" })
                {
                    if (!m.HasProperty(p)) continue; var t = m.GetTexture(p); Debug.Log($"[Dump]   {p}={(t ? t.name + " " + t.width + "x" + t.height : "none")}");
                    if (t && ((p == "_BaseColorMap" && name == "Leaves") || (p == "_EmissiveColorMap" && name == "WinLit")))
                    {
                        var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32); Graphics.Blit(t, rt);
                        var a = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); tex.Apply(); RenderTexture.active = a; RenderTexture.ReleaseTemporary(rt);
                        File.WriteAllBytes(Path.Combine(dir, "tex_" + name + p + ".png"), tex.EncodeToPNG());
                    }
                }
            }
        }
    }
}
