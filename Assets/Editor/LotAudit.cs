using UnityEngine;
using UnityEditor;
using System.Linq;
namespace NightShift.EditorTools
{
    public static class LotAudit
    {
        // Exercise the same name collision as the Windows player without destroying any project mesh.
        [MenuItem("Night Shift/Diagnostics/Check shared building meshes")]
        public static void CheckOwnership()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            Mesh baked = null;
            try
            {
                var root = new GameObject("Lot audit");
                root.SetActive(false);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var city = root.AddComponent<City>();
                var prefab = Resources.Load<GameObject>("Kit/NEC_BldgLG_B");
                if (!prefab) throw new System.InvalidOperationException("NEC_BldgLG_B missing");
                var kit = Object.Instantiate(prefab, root.transform);
                var parts = kit.GetComponentsInChildren<MeshFilter>(true);
                var shared = parts.First(f => f.sharedMesh && f.name == f.sharedMesh.name);
                var builder = new MeshBuilder();
                builder.Box(shared.GetComponent<MeshRenderer>().sharedMaterial, Vector3.zero, Vector3.one);
                baked = builder.Bake(shared.name, root.transform).GetComponent<MeshFilter>().sharedMesh;
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var owned = (System.Collections.Generic.List<Mesh>)typeof(City).GetField("generated", flags).GetValue(city);
                if (owned.Count != 1 || owned[0] != baked || parts.Any(f => owned.Contains(f.sharedMesh)))
                    throw new System.InvalidOperationException("Shared mesh in district cleanup or generated mesh leaked");
                Debug.Log($"[Lot] {parts.Length} shared filters protected, one generated mesh owned. Kit colliders {kit.GetComponentsInChildren<Collider>(true).Length}");
            }
            finally
            {
                if (baked) Object.DestroyImmediate(baked);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        [MenuItem("Night Shift/Diagnostics/Survey lots")]
        static void Survey()
        {
            var city=City.I;
            if (!city) return;
            Physics.SyncTransforms();
            var rs=city.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.bounds.max.y>3 && r.bounds.min.y<6 && r.bounds.size.x<100 && r.bounds.size.z<100).ToArray();
            for(int i=0;i<city.nx;i++) for(int j=0;j<city.nz;j++)
            {
                var p=new Vector3((i+.5f)*City.P,1,(j+.5f)*City.P);
                var box=new Bounds(p,new Vector3(59,6,59));
                var count=rs.Count(r=>box.Intersects(r.bounds));
                var hits=Physics.OverlapBox(p,new Vector3(30,.6f,30),Quaternion.identity,1<<10,QueryTriggerInteraction.Ignore);
                if(count<8) Debug.Log($"[Lot] {i},{j} renderers {count} collisions "+string.Join(", ",hits.Select(c=>c.name).Distinct().Take(6)));
            }
        }
    }
}
