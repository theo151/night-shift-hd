using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NightShift
{
    /// <summary>
    /// Scanned people: the Renderpeople bodies in Resources/People, driven by the motion-captured clips in Resources/Anim
    /// through a small Playables mixer (no controller asset). Each person picks their own walk and idle from the set, so
    /// the crowd doesn't move in step. When the library is missing, Peds falls back to the old puppets.
    /// </summary>
    public partial class Peds
    {
        GameObject[] humanModels; Material[] humanMats; readonly Dictionary<string, List<AnimationClip>> moves = new(); bool humansLooked;
        static readonly (string group, string[] names)[] MoveSets =
        {
            // everyday motion only: the exaggerated clips (Happy, Nervous, Dizzy idles, Swagger, Drunk) are kept for comic beats
            ("Walk", new[] { "Walking", "Standard Walk", "Walking B", "Sad Walk" }),
            ("Idle", new[] { "Neutral Idle", "Neutral Idle", "Sad Idle" }),
            ("Run", new[] { "Running", "Running B", "Run Forward C" }),
            ("Talk", new[] { "Neutral Idle" }),
            ("Shrug", new[] { "Neutral Idle" }),
            ("Lean", new[] { "Sad Idle", "Neutral Idle" }),
            ("Wave", new[] { "Neutral Idle" }),
            ("Comic", new[] { "Happy Idle", "Nervous Idle", "Dizzy Idle" }),
            ("Scared", new[] { "Running Scared" }),
            ("Guard", new[] { "Neutral Idle" }),
            ("Android", new[] { "Android Walk", "Cyborg Walk", "Walking" }),
        };

        public bool Humans { get { LookForHumans(); return humanModels != null && humanModels.Length > 0 && moves.ContainsKey("Walk") && moves.ContainsKey("Idle"); } }

        void LookForHumans()
        {
            if (humansLooked) return; humansLooked = true;
            var models = new List<GameObject>(); var mats = new List<Material>();
            foreach (var g in Resources.LoadAll<GameObject>("People"))
            {
                if (!g.GetComponentInChildren<SkinnedMeshRenderer>(true)) continue;
                var a = g.GetComponent<Animator>(); if (!a || !a.avatar || !a.avatar.isHuman) { Debug.LogWarning("[NightShift] person without a humanoid avatar: " + g.name); continue; }
                string key = g.name.Replace("_u3d", "");
                var dif = Resources.Load<Texture2D>($"People/{key}/{key}_dif"); var nrm = Resources.Load<Texture2D>($"People/{key}/{key}_norm");
                var m = new Material(Mats.City("Wall_metal")) { name = key + " skin" };
                m.SetTexture("_MaskMap", null); m.DisableKeyword("_MASKMAP");
                m.SetTexture("_BaseColorMap", dif); m.SetColor("_BaseColor", Color.white); m.SetTextureScale("_BaseColorMap", Vector2.one);
                m.SetTexture("_NormalMap", nrm); m.SetFloat("_NormalScale", 1);
                m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .34f);
                foreach (string k in new[] { "Albedo", "Normal", "Smoothness" }) if (m.HasProperty("_Detail" + k + "Scale")) m.SetFloat("_Detail" + k + "Scale", 0);
                wardrobe.Add(m); models.Add(g); mats.Add(m);
            }
            humanModels = models.ToArray(); humanMats = mats.ToArray();
            var byName = new Dictionary<string, AnimationClip>();
            foreach (var c in Resources.LoadAll<AnimationClip>("Anim")) if (!c.name.StartsWith("__preview")) byName[c.name] = c;
            foreach (var (group, names) in MoveSets)
            {
                var list = new List<AnimationClip>(); foreach (var n in names) if (byName.TryGetValue(n, out var c)) list.Add(c);
                if (list.Count > 0) moves[group] = list;
            }
            Debug.Log($"[NightShift] people: {humanModels.Length} bodies, {byName.Count} motions");
        }

        /// <summary>A placed character (depot staff, story people): a given scanned body standing at a spot, playing a motion.
        /// Returns null when the people library isn't there.</summary>
        public GameObject Actor(int body, int seed, string group, Vector3 pos, float yawDeg, Transform parent, Color? tint = null)
        {
            if (!Humans) return null;
            body = Mathf.Abs(body) % humanModels.Length;
            var go = Instantiate(humanModels[body], parent); go.name = "Actor " + humanModels[body].name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yawDeg, 0));
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var arr = smr.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = humanMats[body]; smr.sharedMaterials = arr;
                smr.motionVectorGenerationMode = MotionVectorGenerationMode.Object; smr.quality = SkinQuality.Bone4; smr.updateWhenOffscreen = true;
                if (tint.HasValue) { var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", tint.Value); smr.SetPropertyBlock(mpb); }
            }
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var h = go.AddComponent<HumanAnim>(); h.Init(an, moves, seed); h.Set(group, 1);
            return go;
        }
        /// <summary>A character from Resources/Cast (the Adam pack: Guard, Adam, Android, Lu) with its own materials.</summary>
        public GameObject CastActor(string name, int seed, string group, Vector3 pos, float yawDeg, Transform parent)
        {
            LookForHumans(); var src = Resources.Load<GameObject>("Cast/" + name); if (!src) return null;
            var go = Instantiate(src, parent); go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yawDeg, 0));
            var an = go.GetComponent<Animator>(); if (!an || !an.avatar || !an.avatar.isHuman) return go;
            an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var h = go.AddComponent<HumanAnim>(); h.Init(an, moves, seed); h.Set(group, 1);
            return go;
        }
        public int BodyCount { get { LookForHumans(); return humanModels?.Length ?? 0; } }
        public string BodyName(int i) { LookForHumans(); return humanModels != null && humanModels.Length > 0 ? humanModels[Mathf.Abs(i) % humanModels.Length].name : ""; }

        /// <summary>A scanned person for this kind: the body follows the kind (so a regular always looks the same), the
        /// walk and idle follow the individual.</summary>
        GameObject HumanBody(string kind, int seed, out Transform head)
        {
            int body = Mathf.Abs(kind.GetHashCode() ^ (seed * 7919)) % humanModels.Length;
            var go = Instantiate(humanModels[body], transform); go.name = kind;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var arr = smr.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = humanMats[body]; smr.sharedMaterials = arr;
                smr.updateWhenOffscreen = false; smr.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
                smr.quality = SkinQuality.Bone4;
            }
            var an = go.GetComponent<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var h = go.AddComponent<HumanAnim>(); h.Init(an, moves, seed);
            head = an.GetBoneTransform(HumanBodyBones.Head);
            return go;
        }
    }

    /// <summary>Two-slot cross-fading player for one person's motion clips.</summary>
    public sealed class HumanAnim : MonoBehaviour
    {
        PlayableGraph graph; AnimationMixerPlayable mix; int active = -1; float fade = 1; const float FadeTime = .3f;
        Dictionary<string, List<AnimationClip>> moves; int seed; string current;

        public void Init(Animator an, Dictionary<string, List<AnimationClip>> moves, int seed)
        {
            this.moves = moves; this.seed = seed;
            graph = PlayableGraph.Create("Person " + name); graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mix = AnimationMixerPlayable.Create(graph, 2);
            AnimationPlayableOutput.Create(graph, "Body", an).SetSourcePlayable(mix);
            graph.Play();
            Set("Idle", 1);
        }

        AnimationClip Pick(string group)
        {
            if (!moves.TryGetValue(group, out var list) && !moves.TryGetValue("Idle", out list)) return null;
            return list[Mathf.Abs(seed * 31 + group.Length) % list.Count];
        }

        /// <summary>Play the clip group (Walk, Idle, Talk...) at this rate; cross-fades when the group changes.</summary>
        public void Set(string group, float rate)
        {
            float speed = Mathf.Clamp(rate, .3f, 2.5f);
            if (group == current && active >= 0) { mix.GetInput(active).SetSpeed(speed); return; }
            var clip = Pick(group); if (!clip) return; current = group;
            int slot = active < 0 ? 0 : 1 - active;
            var old = mix.GetInput(slot);
            if (old.IsValid()) { graph.Disconnect(mix, slot); old.Destroy(); }
            var p = AnimationClipPlayable.Create(graph, clip); p.SetTime(Mathf.Repeat(seed * .37f, clip.length)); p.SetSpeed(speed);
            graph.Connect(p, 0, mix, slot);
            fade = active < 0 ? 1 : 0; active = slot;
            Weights();
        }

        /// <summary>How fast this person's clip for the group travels at playback speed 1 (metres per second), from the
        /// clip's own root motion; walking speed and playback rate are matched with it so feet never skate.</summary>
        public float NaturalSpeed(string group)
        {
            var c = Pick(group); if (!c) return 1.35f;
            float v = new Vector2(c.averageSpeed.x, c.averageSpeed.z).magnitude;
            return v > .2f ? v : group == "Run" ? 3.2f : 1.35f;
        }
        public string Current => current;

        // ---- feet on the ground: after the pose is evaluated, lift or drop the hips so the lowest sole meets the ground
        Animator anim; Transform hips, lFoot, rFoot, lToe, rToe; float footFix; public float groundY = float.NaN;
        void LateUpdate()
        {
            if (!anim) { anim = GetComponent<Animator>(); if (!anim || !anim.isHuman) { enabled = false; return; } hips = anim.GetBoneTransform(HumanBodyBones.Hips); lFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot); rFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot); lToe = anim.GetBoneTransform(HumanBodyBones.LeftToes); rToe = anim.GetBoneTransform(HumanBodyBones.RightToes); }
            if (!hips || !lFoot || !rFoot) return;
            float ground = float.IsNaN(groundY) ? transform.position.y : groundY;
            float sole = Mathf.Min(lFoot.position.y - .085f, rFoot.position.y - .085f);
            if (lToe) sole = Mathf.Min(sole, lToe.position.y - .025f); if (rToe) sole = Mathf.Min(sole, rToe.position.y - .025f);
            float want = Mathf.Clamp(ground - sole, -.25f, .35f);
            footFix = Mathf.Lerp(footFix, want, 1 - Mathf.Exp(-Time.deltaTime * 18));
            hips.position += Vector3.up * footFix;
        }

        void Weights() { if (active < 0) return; mix.SetInputWeight(active, fade); mix.SetInputWeight(1 - active, 1 - fade); }

        void Update()
        {
            if (fade >= 1) return;
            fade = Mathf.Min(1, fade + Time.deltaTime / FadeTime); Weights();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}

namespace NightShift
{
    /// <summary>K-7 between jobs: idles, and every so often pulls the lift lever.</summary>
    public class RobotFidget : MonoBehaviour
    {
        Animation an; float next;
        void Start() { an = GetComponentInChildren<Animation>(); next = Time.time + Random.Range(5f, 9f); }
        void Update()
        {
            if (!an || Time.time < next) return;
            next = Time.time + Random.Range(9f, 16f);
            foreach (AnimationState st in an)
                if (st.name.Contains("Lever")) { an.CrossFade(st.name, .3f); foreach (AnimationState idle in an) if (idle.name.Contains("Idle")) { an.CrossFadeQueued(idle.name, .3f); break; } break; }
        }
    }
}
