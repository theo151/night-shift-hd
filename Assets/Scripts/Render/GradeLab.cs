using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace NightShift
{
    public sealed class GradeLab : MonoBehaviour
    {
        public static GradeLab I;
        public const int DefaultMode = 7;
        public static readonly string[] Names = { "Native", "Prism", "Halide", "Raster", "Phosphor", "Etched", "Vesper", "Inked" };
        public int Mode { get; private set; }
        CustomPassVolume volume;

        public static void Install(HDAdditionalCameraData cameraData)
        {
            var shader = Resources.Load<Shader>("GlasslineGrade");
            if (!shader || !shader.isSupported) return;
            var go = new GameObject("Glassline Grade Lab");
            DontDestroyOnLoad(go);
            var lab = go.AddComponent<GradeLab>();
            I = lab;
            lab.volume = go.AddComponent<CustomPassVolume>();
            lab.volume.isGlobal = true;
            lab.volume.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
            lab.volume.customPasses.Add(new GradePass(shader, lab, cameraData.GetComponent<Camera>()));
            var settings = cameraData.renderingPathCustomFrameSettings;
            settings.SetEnabled(FrameSettingsField.CustomPass, true);
            cameraData.renderingPathCustomFrameSettings = settings;
            var mask = cameraData.renderingPathCustomFrameSettingsOverrideMask;
            mask.mask[(uint)FrameSettingsField.CustomPass] = true;
            cameraData.renderingPathCustomFrameSettingsOverrideMask = mask;
            var prefs = Save.D;
            if (!prefs.rasterDefaultApplied)
            {
                if (prefs.grade == 0) prefs.grade = DefaultMode;
                prefs.rasterDefaultApplied = true;
            }
            // VESPER stays an F7 option; anyone the first 5.0 pass moved onto it goes back to the intended Raster look
            if (!prefs.vesperReverted) { if (prefs.grade == 6) prefs.grade = DefaultMode; prefs.vesperReverted = true; Save.Write(); }
            // v7: the inked look is the game's own; everyone moves onto it once (F7 still cycles the others)
            if (!prefs.inkDefaultApplied) { prefs.grade = DefaultMode; prefs.inkDefaultApplied = true; Save.Write(); }
            lab.Select(prefs.grade);
        }

        public void Select(int mode)
        {
            Mode = Mathf.Clamp(mode, 0, Names.Length - 1);
            // the pass stays installed and skips itself on Native: disabling the volume tore its material down for good
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.F7)) return;
            Select((Mode + 1) % Names.Length);
            Save.D.grade = Mode;
            Save.Write();
            if (Game.I && Game.I.Driving) Hud.I.Banner(Names[Mode], null, "#d7e4e8", 1.1f);
        }

        sealed class GradePass : CustomPass
        {
            readonly Shader shader;
            readonly GradeLab lab;
            readonly Camera camera;
            RTHandle source;
            Material material;
            static readonly int Source = Shader.PropertyToID("_GlasslineSource");
            static readonly int Viewport = Shader.PropertyToID("_GlasslineViewport");
            static readonly int Look = Shader.PropertyToID("_GlasslineLook");
            static readonly int Dawn = Shader.PropertyToID("_GlasslineDawn");
            static readonly int Drops = Shader.PropertyToID("_GlasslineDrops"), DropTime = Shader.PropertyToID("_GlasslineTime");

            public GradePass(Shader shader, GradeLab lab, Camera camera)
            {
                this.shader = shader;
                this.lab = lab;
                this.camera = camera;
                targetColorBuffer = TargetBuffer.None;
                targetDepthBuffer = TargetBuffer.None;
            }

            protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
            {
                material = CoreUtils.CreateEngineMaterial(shader);
            }

            protected override void Execute(CustomPassContext ctx)
            {
                if (ctx.hdCamera.camera != camera || (lab.Mode == 0 && LensWater.Amount <= .001f)) return;
                if (!material) material = CoreUtils.CreateEngineMaterial(shader);
                var target = ctx.cameraColorBuffer;
                var color = target.rt;
                if (!color) return;
                // After post-processing, HDRP supplies the reconstructed output. The internal DRS
                // viewport can still describe the smaller input, so bind the display rectangle explicitly.
                int width = Mathf.Min(color.width, camera.pixelWidth);
                int height = Mathf.Min(color.height, camera.pixelHeight);
                if (width < 1 || height < 1) return;
                if (source == null || source.rt == null || source.rt.width != width || source.rt.height != height
                    || source.rt.graphicsFormat != color.graphicsFormat)
                {
                    source?.Release();
                    source = RTHandles.Alloc(width, height, slices: TextureXR.slices, dimension: TextureXR.dimension,
                        colorFormat: color.graphicsFormat, name: "Glassline display color");
                }
                ctx.cmd.CopyTexture(target.nameID, 0, 0, 0, 0, width, height, source.nameID, 0, 0, 0, 0);
                ctx.cmd.SetGlobalTexture(Source, source);
                ctx.propertyBlock.SetInt(Look, lab.Mode);
                ctx.propertyBlock.SetFloat(Dawn, DawnWave.I != null ? 1 : 0);
                ctx.propertyBlock.SetFloat(Drops, LensWater.Amount); ctx.propertyBlock.SetFloat(DropTime, Time.time);
                ctx.propertyBlock.SetVector(Viewport, new Vector4(width, height, 1f / width, 1f / height));
                ctx.cmd.SetRenderTarget(target.nameID);
                ctx.cmd.SetViewport(new Rect(0,0,width,height));
                CoreUtils.DrawFullScreen(ctx.cmd, material, ctx.propertyBlock, 0);
            }

            protected override void Cleanup()
            {
                CoreUtils.Destroy(material);
                source?.Release(); source = null; material = null;
            }
        }
    }
}
