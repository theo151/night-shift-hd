using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace NightShift {
 public partial class City {
  static Material bay, lightbox;
  void Estuary(int i,int j) {
   if(!bay){
    var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
    tex.LoadImage(File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath,"Estuary.png")),true);
    tex.anisoLevel=9;tex.filterMode=FilterMode.Trilinear;
    bay=new Material(M("Sign"));bay.SetTexture("_BaseColorMap",tex);bay.SetTexture("_EmissiveColorMap",tex);
    bay.SetColor("_EmissiveColor",Color.white*3.6f);
    lightbox=new Material(bay);lightbox.SetColor("_EmissiveColor",Color.white*27);
   }
   var mesh=new MeshBuilder();var solids=new List<Bounds>();
   var rnd=new System.Random(371+i*47+j*913);
   Material cast=M("Wall_concrete"),black=M("Fascia"),steel=M("Metal"),rim=M("Frame"),gold=M("LanternW"),ice=M("LampCool");
   var up=Vector3.up;var o=new Vector3((i+.5f)*P,0,(j+.5f)*P);
   void Cube(Material m,Vector3 c,float w,float h,float d,bool solid=false){
    var s=new Vector3(w,h,d);mesh.Box(m,c-s*.5f,c+s*.5f);
    if(solid)solids.Add(new Bounds(c,s));
   }
   void Line(Material m,Vector3 a,Vector3 b,float r){mesh.Tube(m,new[]{a,b},r,8);}
   void Print(Vector3 a,Vector3 b,float h,int key,float u=0,float end=1,int strip=-1){
    float x=key%4*.25f,y=1-key/4*.25f;
    float top=y-(strip<0?0:strip*.0625f)-.001f,bot=top-(strip<0?.248f:.0605f);
    float l=x+.001f+.248f*u,r=x+.001f+.248f*end;
    mesh.Quad(key>=10?lightbox:bay,a,b,b+up*h,a+up*h,new(l,bot),new(r,bot),new(r,top),new(l,top));
   }
   void Slab(Vector3 c,float w,float d,float h,int style){
    Cube(style==0?cast:black,c+up*h*.5f,w,h,d,true);
    for(int side=0;side<4;side++){
     Vector3 n=side==0?Vector3.back:side==1?Vector3.right:side==2?Vector3.forward:Vector3.left;
     var x=Vector3.Cross(n,up);float span=side%2==0?w:d;
     var face=c+n*((side%2==0?d:w)*.5f+.045f);
     int cols=Mathf.Max(1,Mathf.RoundToInt(span/8)),rows=Mathf.Max(1,Mathf.RoundToInt(h/9));
     float dx=span/cols,dy=h/rows;
     void Trim(Material m,float u,float y,float z,float sw,float sh,float sd){
      Cube(m,face+x*u+up*y+n*z,side%2==0?sw:sd,sh,side%2==0?sd:sw);
     }
     for(int k=0;k<cols;k++){
      float u=(k+.5f)*dx-span*.5f;
      for(int t=0;t<rows;t++){
       float y=dy*t;var a=face+x*(u-dx*.46f)+up*(y+.42f);
       int id=rnd.Next(10);
       Print(a,a+x*dx*.92f,dy-.79f,id);
       if(style==0 && rnd.Next(3)!=0){
        float oy=y+dy*.55f;
        Trim(steel,u+dx*.28f,oy,.31f,1.34f,.81f,.63f);
        for(int q=-2;q<=2;q++)Trim(black,u+dx*.28f,oy+q*.122f,.656f,1.12f,.05f,.077f);
        Trim(rim,u-dx*.425f,oy,.14f,.09f,dy,.24f);
       }
       if(style==1 && k%3==0 && t%3==1)Trim(steel,u,y+dy*.5f,.33f,dx*.91f,dy-.72f,.68f);
      }
      Trim(style==1?steel:cast,u-dx*.5f+.16f,h*.5f,.21f,style==1?.65f:.32f,h+.62f,style==1?1.1f:.55f);
     }
     for(int f=0;f<=rows;f++){
      Trim(steel,0,f*dy,.37f,span+.57f,.29f,.92f);
      if(style==0){
       Trim(black,0,f*dy+.12f,.89f,span+.58f,.16f,.14f);
       Trim(rim,0,f*dy+.98f,.79f,span,.076f,.073f);
       for(float t=1;t<span;t+=2.1f)Trim(rim,t-span*.5f,f*dy+.56f,.8f,.069f,.87f,.071f);
      }
     }
    }
    Cube(steel,c+up*(h+.43f),w+1,.64f,d+1);
    for(int k=0;k<4;k++){
     var p=c+new Vector3((float)(rnd.NextDouble()-.5)*w*.65f,h+.7f,(float)(rnd.NextDouble()-.5)*d*.66f);
     float z=2+rnd.Next(4);Cube(cast,p+up*(z*.5f),3,z,3.6f);
     if(k==0){Line(steel,p,p+up*11,.094f);Cube(gold,p+up*11,.17f,.27f,.17f);}
    }
   }
   // The market follows a continuous radius around the corner of the tram approach.
   void Market(){
    var center=o+new Vector3(-18,0,-18);
    var curve=new List<Vector3>{center+new Vector3(-11,0,47),center+new Vector3(-11,0,32),center+new Vector3(-11,0,18),center+new Vector3(-11,0,9)};
    for(int t=0;t<=16;t++){
     float a=t*Mathf.PI/32;curve.Add(center-new Vector3(11*Mathf.Cos(a),0,11*Mathf.Sin(a)));
    }
    curve.Add(center+new Vector3(14,0,-11));curve.Add(center+new Vector3(47,0,-11));
    Cube(black,o+new Vector3(6,4,6),45,8,45);
    solids.Add(new Bounds(o+new Vector3(0,4,5.5f),new Vector3(58,8,47)));
    solids.Add(new Bounds(o+new Vector3(5.5f,4,-23.5f),new Vector3(47,8,11)));
    for(int step=0;step<5;step++){
     float dz=step*2.2f+1.1f;
     float width=Mathf.Sqrt(121-dz*dz);
     solids.Add(new Bounds(o+new Vector3(-18-width*.5f,4,-18-dz),new Vector3(width,8,2.2f)));
    }
    for(int k=0;k<7;k++){
     float a=(k+.5f)*Mathf.PI/14;
     var pt=center-new Vector3(8*Mathf.Cos(a),0,8*Mathf.Sin(a));
     Line(steel,pt+up*2.48f,pt+up*4,.03f);
     Cube(gold,pt+up*2.44f,.38f,.37f,.38f);
     Cube(black,pt+up*2.69f,.62f,.15f,.62f);
    }
    SpillLight(center+new Vector3(-4,2.9f,-4),new Color(1,.42f,.17f),10,3200);
    Cube(rim,o+new Vector3(0,.21f,0),57.9f,.075f,57.9f);
    Cube(black,o+new Vector3(0,3.98f,0),57.9f,.12f,57.9f);
    for(int wall=0;wall<2;wall++){
     var n=wall==0?Vector3.left:Vector3.back;
     var x=wall==0?Vector3.forward:Vector3.right;
     void Fit(Material m,float u,float y,float z,float w,float h,float d){
      Cube(m,o+n*z+up*y+x*u,wall==0?d:w,h,wall==0?w:d);
     }
     for(int t=0;t<14;t++){
      Fit(steel,4+t*1.78f,5.96f,29.11f,1.68f,2.75f,.15f);
      for(int q=-4;q<=4;q++)Fit(black,4+t*1.78f,5.96f+q*.279f,29.24f,1.53f,.171f,.1f);
     }
     for(int row=0;row<9;row++){
      float pos=-15+row*5;
      Fit(steel,pos,1.97f,22,4.42f,3.42f,.39f);
      Fit(gold,pos,3.86f,25.3f,3.66f,.07f,.32f);
      if(row%4==3){
       Fit(black,pos,2,28.94f,4.35f,3.72f,.19f);
       for(int k=-1;k<=1;k+=2){
        Fit(M("Curtain"),pos+k*.87f,1.96f,29.07f,1.61f,3.2f,.097f);
        Fit(steel,pos+k*.17f,1.63f,29.21f,.061f,1.19f,.13f);
       }
      }
      for(int q=0;q<5;q++){
       float y=.48f+q*.59f;
       Fit(rim,pos,y,22.48f,4.35f,.093f,.82f);
       for(int t=-5;t<=5;t++){
        float h=.22f+.23f*(float)rnd.NextDouble();
        Fit(rnd.Next(4)==0?M("PaintRed"):rnd.Next(2)==0?M("PaintYellow"):M("PaintWhite"),pos+t*.37f,y+h*.5f+.051f,22.54f,.29f,h,.31f);
       }
      }
      if(row%2==1)SpillLight(o+n*25+x*pos+up*3.31f,new Color(1,.55f,.23f),8,2950);
     }
    }
    
    Cube(steel,o+new Vector3(0,8.15f,0),58,.44f,58,true);
    for(int k=0;k<curve.Count-1;k++){
     var a=curve[k];var b=curve[k+1];var n=Vector3.Cross(up,b-a).normalized;
     bool arc=k>=4&&k<20;
     void Band(Material m,float low,float high,float dep){
      var s=a+n*dep;var t=b+n*dep;
      mesh.QuadW(m,s+up*low,t+up*low,t+up*high,s+up*high);
     }
     Band(steel,.18f,.71f,.01f);Band(black,3.95f,8.1f,0);
     int bays=Mathf.Max(1,Mathf.RoundToInt((b-a).magnitude/2.7f));
     for(int f=0;f<bays;f++){
      var p=Vector3.Lerp(a,b,(float)f/bays);var q=Vector3.Lerp(a,b,(f+1f)/bays);
      Line(rim,p+up*3.42f,q+up*3.42f,.056f);
      Line(steel,p+up*.75f,q+up*.75f,.051f);
      if(arc && k%2==0){
       var centerPost=p-n*2.9f;
       Cube(steel,centerPost+up*.88f,.85f,1.2f,.84f);
       Cube(M("Wood"),centerPost+up*1.5f,.94f,.095f,.94f);
      }
      Line(steel,p+up*.21f,p+up*4,.091f);
     }
     if(arc)Print(a+n*.052f+up*4.31f,b+n*.052f+up*4.31f,3.31f,12,(k-4)/16f,(k-3)/16f,1);
     else if(k==3||k==20)Print(a+n*.052f+up*4.31f,b+n*.052f+up*4.31f,3.31f,12,0,1,0);
     foreach(float y in new[]{4.05f,7.93f}){
      Line(rim,a+up*y,b+up*y,.17f);
      Line(gold,a+up*y+n*.18f,b+up*y+n*.18f,.041f);
     }
     if(k%5==0)SpillLight((a+b)*.5f+n*1.35f+up*3.9f,new Color(1,.41f,.16f),10,4700);
    }
    Slab(o+new Vector3(-12,8.4f,5),29,47,17,0);
    Slab(o+new Vector3(15,8.4f,-6),19,40,39,1);
    Slab(o+new Vector3(9,8.4f,22),18,10,15,2);
    var corner=o+new Vector3(-27.84f,10,-14.83f);
    // The old tide gauge doubles as a wayfinding landmark, facing the opening approach.
    var gauge=o+new Vector3(-21,13.7f,-26.5f);
    var face = new Vector3(-.77f,0,-.64f).normalized;
    var across = Vector3.Cross(face,up);
    Vector3 Dial(float a,float r,float depth) =>
     gauge + (up * Mathf.Cos(a) + across * Mathf.Sin(a)) * r + face * depth;
    Cube(cast,gauge-up*3.1f+Vector3.right*.8f,3.6f,4.7f,3.4f,true);
    for(int k=0;k<48;k++){
     float a=k*Mathf.PI/24,b=(k+1)*Mathf.PI/24;
     mesh.QuadW(black,gauge+face*.19f,Dial(b,2.35f,.19f),Dial(a,2.35f,.19f),gauge+face*.19f);
     mesh.QuadW(steel,Dial(b,2.35f,.27f),Dial(b,2.60f,.27f),Dial(a,2.60f,.27f),Dial(a,2.35f,.27f));
     mesh.QuadW(rim,Dial(a,2.60f,.27f),Dial(a,2.60f,-.54f),Dial(b,2.60f,-.54f),Dial(b,2.60f,.27f));
     if(k>=5 && k<=40)
      Line(k%4==0?gold:ice,Dial(a,k%4==0?1.94f:2.15f,.30f),Dial(a,2.28f,.30f),k%4==0?.029f:.016f);
    }
    Line(gold,Dial(1.8f,.38f,.36f),Dial(4.68f,1.88f,.36f),.051f);
    Line(steel,Dial(4.68f,.18f,.37f),Dial(1.8f,.70f,.37f),.11f);
    WallWash(gauge-up*2.5f+face*1.05f,up,new Color(.95f,.65f,.36f),7,1250,94);
    StreetSound.Add(root, "market", center+new Vector3(-5,2,-8), .48f, 41);
    StreetSound.Add(root, "market", o+new Vector3(-25,2,12), .33f, 30, .87f);
    for(int k=0;k<6;k++){
     var planter=o+new Vector3(-23+8.4f*k,8.78f,-25.8f);
     Cube(cast,planter,6.4f,.78f,2.4f);
     Cube(rim,planter+up*.39f,6.52f,.12f,2.52f);
     Cube(black,planter+up*.457f,6.2f,.02f,2.19f);
     vines.Curtain(planter+up*.45f+new Vector3(-2.8f,0,-1.2f),planter+up*.45f+new Vector3(2.8f,0,-1.2f),1.55f,Vector3.back,.95f);
    }
    for(int k=0;k<3;k++){
     var drain=corner+Vector3.forward*(6+7*k)+Vector3.left*.16f;
     Line(steel,drain-up*6,drain+up*3,.095f);
    }
   }
   if(i==1&&j==1)Market();
   if(i==0&&j==1){
    Slab(o+new Vector3(-9,0,0),29,52,38,0);
    for(int q=-2;q<=2;q++){
     var p=o+new Vector3(21.68f,0,q*4.9f-13);
     Cube(steel,p+up*2.43f,.36f,4.86f,4.74f);
     for(int t=0;t<16;t++)Cube(black,p+up*(.49f+t*.25f)+Vector3.right*.24f,.14f,.15f,4.5f);
     Cube(rim,p+up*4.77f+Vector3.right*.5f,1.71f,.34f,4.84f);
     Cube(gold,p+up*4.56f+Vector3.right*1.21f,.11f,.087f,2.1f);
     if(q%2==0)SpillLight(p+Vector3.right*1.27f+up*4.35f,new Color(1,.38f,.18f),8,1150);
    }
    for(int k=0;k<3;k++){
     float y=9.59f-k*.31f;
     var start=o+new Vector3(28.24f,y,-28);
     Line(steel,start,start+Vector3.forward*71,.121f);
     for(float z=0;z<70;z+=4.6f)Line(rim,start+Vector3.forward*z,start+Vector3.forward*(z+.12f),.17f);
    }
    Slab(o+new Vector3(14,0,-13),13,26,23,2);
    Slab(o+new Vector3(14,0,17),14,19,31,0);
    var face=o+new Vector3(5.5f,9,-26.92f);
    Print(face,face+Vector3.right*13,13,14);
    SpillLight(face+Vector3.right*6+Vector3.back*2,new Color(1,.24f,.09f),15,3700);
   }
   if(i==0&&j==2){
    Slab(o+new Vector3(-8,0,0),34,47,19,2);
    Slab(o+new Vector3(15,0,8),11,38,39,0);
    Slab(o+new Vector3(-10,19.9f,7),18,18,88,1);
   }
   if(i==1&&j==2){
    Slab(o+new Vector3(0,0,-16),54,23,22,0);
    Slab(o+new Vector3(-12,0,12),26,29,13,2);
    Slab(o+new Vector3(14,0,12),18,26,58,1);
    var a=o+new Vector3(-28.02f,3.95f,-9);
    Cube(steel,a+new Vector3(.35f,1.59f,-7.5f),.62f,3.41f,15.35f);
    Cube(black,a+new Vector3(-.18f,-.22f,-7.5f),2.15f,.29f,15.82f);
    for(int q=0;q<6;q++){
     var v=a+new Vector3(.21f,-3.68f,-q*2.5f);
     Print(v,v-Vector3.forward*2.47f,3.34f,q==2?8:10,.09f,.72f);
     Cube(steel,v+up*1.67f,.32f,3.4f,.14f);
     Cube(gold,v+new Vector3(-1,3.31f,-1.25f),.12f,.07f,1.75f);
    }
    // Enclosed footbridge between the port offices and the freight terminal.
    var deck=new Vector3(P-2.25f,10.4f,o.z+10);
    Cube(rim,deck,40.6f,.66f,4.35f);
    Cube(black,deck+up*3.71f,40.6f,.38f,4.4f);
    solids.Add(new Bounds(deck+up*1.78f,new Vector3(40.6f,4.34f,4.4f)));
    for(int k=-1;k<=1;k+=2){
     var rail=deck+Vector3.forward*(k*2.04f);
     for(int t=0;t<10;t++){
      var aa=rail+Vector3.right*(t*4-20);
      var bb=aa+Vector3.right*4;
      var panel=Vector3.forward*(-k*.18f)+up*.32f;
      Print((k==1?aa:bb)+panel,(k==1?bb:aa)+panel,3.22f,t==4||t==5?11:7,0,1);
      Line(steel,aa,aa+up*3.67f,.14f);
      Line(rim,aa+up*(t%2==0?.21f:3.56f),bb+up*(t%2==0?3.56f:.21f),.13f);
      Cube(steel,aa+Vector3.right*2+up*.57f,4,.54f,.24f);
      if(t%2==0)Cube(gold,aa+Vector3.right*2-up*.376f,2.36f,.098f,.146f);
     }
    }
    for(int r=-1;r<=1;r++){
     var p=deck+new Vector3(-20,-.57f,r*.84f);
     Line(steel,p,p+Vector3.right*40,.21f);
    }
    SpillLight(deck-up*.92f,new Color(.52f,.77f,.92f),15,7800);
    Print(a,a+Vector3.back*15,3.16f,12,0,1,2);
    SpillLight(a+Vector3.back*7+Vector3.left*1.9f,new Color(1,.46f,.16f),12,4200);
   }
   if(j==3){
    Slab(o,53,53,17,0);
    float y=i==1?118:148;
    Slab(o+up*17.9f,34,38,y,1);
    Slab(o+new Vector3(i==0?6:-7,y+18.8f,0),17,32,34,2);
    // Pump galleries break the two tower silhouettes into inhabited terraces.
    float side=i==0?1:-1;
    for(int tier=0;tier<4;tier++){
     float height=34+tier*22;
     float depth=tier%2==0?-5:4;
     var terrace=o+new Vector3(side*17,height,depth);
     Cube(cast,terrace+new Vector3(side*2.55f,0,0),6.1f,1.15f,27,true);
     Cube(steel,terrace+new Vector3(side*5.66f,.61f,0),.25f,.25f,27.2f);
     Cube(black,terrace-up*.77f+Vector3.right*(side*3),5.1f,.38f,26.8f);
     for(int bayIndex=-2;bayIndex<=2;bayIndex++){
      float z=bayIndex*5.2f;
      var edge=terrace+new Vector3(side*5.28f,.74f,z);
      Cube(cast,edge,1.12f,.52f,4.85f);
      var start=edge+Vector3.right*(side*.58f)+up*.24f;
      var end=start+Vector3.forward*2.16f;
      vines.Curtain(start-Vector3.forward*2.16f,end,3.4f,Vector3.right*side,.8f);
      var knee=terrace+Vector3.forward*z;
      Line(steel,knee-up*3.7f,knee+new Vector3(side*4.9f,-.55f,0),.16f);
      if((bayIndex+tier)%2==0)
       Cube(gold,knee+new Vector3(side*5.7f,-.1f,0),.07f,.075f,1.44f);
     }
    }
   }
   if(i==0){
    // District heating main with an inspection walk and suspension hangers.
    var p=o+new Vector3(26,11,0);
    float start=j==1?-28:-43,end=j==3?28:43;
    var mid=p+Vector3.forward*((start+end)*.5f);float len=end-start;
    Cube(cast,mid,5,1.34f,len,true);
    Cube(steel,mid-up*.87f,3.65f,.41f,len);
    var plant=p+new Vector3(.6f,-8.4f,-12);
    var boiler=M("Wall_metal");var copper=M("Wall_brick");var footing=M("Wall_concrete");
    Cube(footing,plant-up*2.26f,3.1f,.34f,6.2f,true);
    Cube(boiler,plant-up*1.18f,2.32f,2.08f,5.12f,true);
    for(int vent=-1;vent<=1;vent++){
     var joint=plant+Vector3.forward*(vent*1.6f);
     Cube(steel,joint-up*.12f,1.94f,.31f,1.17f);
     for(int blade=0;blade<6;blade++)
      Cube(black,joint+new Vector3(1.178f,-1.92f+blade*.246f,0),.093f,.092f,1.22f);
     var mouth=joint+Vector3.right*1.26f+up*1.42f;
     mesh.Tube(copper,new[]{joint-up*.4f,joint+up*.68f,joint+Vector3.right*.27f+up*1.1f,mouth},.196f,14);
     mesh.Tube(rim,new[]{mouth-Vector3.right*.19f-up*.055f,mouth},.264f,15);
     var outlet=new Vector3(.92f,.68f,.18f*vent).normalized;
     if (vent != 0) Steam.Vent(mouth, root, outlet, 2.3f, true);
    }
    for(int bolt=-2;bolt<=2;bolt++){
     var anchor=plant+new Vector3(1.18f,-.33f,bolt*.93f);
     Cube(steel,anchor,.14f,.16f,.16f);
    }
    Cube(gold,plant+new Vector3(1.24f,-.54f,2.15f),.032f,.10f,.30f);
    WallWash(plant+new Vector3(1.05f,2.52f,-1.8f),new Vector3(.76f,.10f,.5f),new Color(.73f,.84f,1),14,4200,94);
    SpillLight(plant+new Vector3(1.63f,1.2f,2.1f),new Color(1,.58f,.29f),8,710);
    StreetSound.Add(root, "plant", plant, .49f, 47, .86f+j*.052f);
    for(int t=-1;t<=1;t++){
     var a=p+new Vector3(1.36f*t,1.28f,start);var z=a+Vector3.forward*len;
     Line(steel,a,z,.55f);
     for(float f=1;f<len;f+=5.5f)Line(rim,a+Vector3.forward*f,a+Vector3.forward*(f+.21f),.62f);
    }
    for(int k=-1;k<=1;k+=2){
     var a=p+new Vector3(k*2.34f,1.86f,start);
     Line(steel,a,a+Vector3.forward*len,.071f);
     for(float f=1;f<len;f+=2.2f)Line(rim,a+Vector3.forward*f-up*1.22f,a+Vector3.forward*f,.04f);
     for(float f=4;f<len;f+=11)Cube(gold,a+Vector3.forward*f-up*2.56f,.12f,.09f,2.1f);
    }
    for(int k=-1;k<=1;k+=2){
     var q=p+Vector3.forward*k*22;
     Cube(cast,q-up*6,2.05f,10.4f,1.92f,true);
     Cube(steel,q-up*1.47f,4.73f,.82f,2.36f);
     Line(steel,q-up*5,q+Vector3.right*2-up*1.4f,.27f);
    }
   }
   
   var go=mesh.Bake("Estuary / "+i+"-"+j,root);go.layer=10;
   foreach(var s in solids){buildings.Add(s);AddBox(go,s.center,s.size);}
  }
 }
}
