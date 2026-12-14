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
            float range=mr.name switch{
                "Bloom"=>105,"Furniture" or "StreetDetail"=>119,"Signs" or "SignFrames"=>178,
                _=>mr.gameObject.layer==10 && mr.name!="Ground" ? 300:0
            };
            if(range>0)scenery.Add((mr,mr.bounds,range));
        }
        RefreshScenery();
    }
    void RefreshScenery(){
        var pos=Look.I.cam.transform.position;
        if((pos-lastEye).sqrMagnitude<16)return;
        lastEye=pos;
        foreach(var item in scenery){
            float reach=item.range+(item.renderer.enabled?10:0);
            item.renderer.enabled=item.box.SqrDistance(pos)<reach*reach;
        }
    }
 }
}
