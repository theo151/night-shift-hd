using UnityEngine;
using System.Collections.Generic;
namespace NightShift{
 public partial class City{
    readonly List<(MeshRenderer renderer,Bounds box,float range)> scenery=new();
    Vector3 lastEye=new(-900,0,-900);
    readonly List<Mesh> generated=new();
    void IndexScenery(){
        foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)){
            var mesh=mf.sharedMesh;
            if(mesh && mesh.name==mf.name && !mesh.name.Contains("/") && mesh.name!="Motion billboard")generated.Add(mesh);
        }
        foreach(var mr in root.GetComponentsInChildren<MeshRenderer>()){
            if(mr.TryGetComponent<PavementSurface>(out _))continue;
            float range=mr.name switch{
                "Bloom"=>135,"Furniture" or "StreetDetail"=>165,"Signs" or "SignFrames"=>245,
                _=>0
            };
            if(range>0)scenery.Add((mr,mr.bounds,range));
        }
        RefreshScenery();
    }
    void RefreshScenery(){
        var pos=Look.I.cam.transform.position;
        if((pos-lastEye).sqrMagnitude<64)return;
        lastEye=pos;
        float aerialDetail = Mathf.Clamp((pos.y - 12) * 1.2f, 0, 120);
        foreach(var item in scenery){
            if (!item.renderer) continue;
            float reach=item.range+aerialDetail+(item.renderer.enabled?28:0);
            item.renderer.enabled=item.box.SqrDistance(pos)<reach*reach;
        }
    }
 }
}
