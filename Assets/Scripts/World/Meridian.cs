using UnityEngine;
using System.Collections.Generic;
namespace NightShift {
 public partial class City {
  void Meridian(int i,int j,bool hall){
   var b=new MeshBuilder();var boxes=new List<Bounds>();
   var stone=M("Wall_concrete");var glass=M("Curtain");var edge=M("Frame");
   var iron=M("Metal");var dark=M("Fascia");var gold=M("LanternW");var warm=M("WinLitWarm");
   var cool=M("WinLitCool");var lamp=M("Lamp");
   var origin=new Vector3((i+.5f)*P,0,(j+.5f)*P);
   int seed=7919*i+131*j+31*i*j;
   var rng=new System.Random(seed);
   bool flip=!hall && i>=9 && (j<9 || i%2==0);
   Vector3 V(float x,float y,float z)=>origin+(flip?new Vector3(z,y,-x):new Vector3(x,y,z));
   void Part(Material m,float x,float y,float z,float w,float h,float d,bool solid=false){
    var c=V(x,y+h*.5f,z);var s=flip?new Vector3(d,h,w):new Vector3(w,h,d);
    b.Box(m,c-s*.5f,c+s*.5f);
    if(solid)boxes.Add(new Bounds(c,s));
   }
   void Shaft(float x,float y,float z,float w,float d,int floors,int style){
    float h=floors*3.45f;
    Part(glass,x,y,z,w,h,d,true);
    for(int f=0;f<floors;f++){
     float level=y+f*3.45f;
     bool band=f%6==0;
     float extra=band?1.46f:.36f;
     Part(band?stone:edge,x,level,z,w+extra,band?.94f:.46f,d+extra);
     for(int k=-1;k<=1;k+=2){
      if(rng.NextDouble()<.46)Part(rng.Next(5)==0?cool:warm,x+k*w*.5f,level+1.42f,z+d*(rng.Next(3)-1)*.24f,.09f,1.28f,d*.19f);
      if(rng.NextDouble()<.36)Part(rng.Next(3)==0?warm:cool,x+w*(rng.Next(3)-1)*.25f,level+1.22f,z+k*d*.5f,w*.2f,1.47f,.09f);
     }
    }
    for(int k=-1;k<=1;k+=2){
     for(int t=-2;t<=2;t++){
      float rib=style==1?1.24f:.41f;
      Part(style==2?iron:stone,x+k*(w*.5f+.32f),y,z+t*d*.216f,.83f,h+1,rib);
      Part(style==1?dark:iron,x+t*w*.213f,y,z+k*(d*.5f+.29f),rib,h+.4f,.79f);
     }
    }
    Part(iron,x,y+h,z,w+.32f,.57f,d+.32f);
    Part(stone,x-w*.17f,y+h+.57f,z,w*.46f,3.8f,d*.68f,true);
    Part(edge,x-w*.17f,y+h+4.37f,z,.19f,6,.19f);
    Part(gold,x-w*.17f,y+h+10.37f,z,.17f,.32f,.17f);
   }
   if(hall){
    Part(stone,-11,0,0,36,15,58,true);
    Part(iron,14,0,0,14,.24f,56,true);
    Part(stone,14,12.3f,0,14,2.7f,58,true);
    for(int k=-1;k<=1;k+=2)Part(stone,14,0,k*28,14,12.3f,1,true);
    for(int t=-13;t<=13;t++){
     Part(t%3==0?warm:glass,7.09f,.32f,t*2,.16f,10.8f,1.78f);
     Part(edge,21.21f,.18f,t*2+1,.26f,12,.12f);
     Part(iron,7.4f,.24f,t*2+1,.68f,12,.27f);
    }
    Part(stone,10,5.15f,0,6, .61f,55,true);
    Part(gold,13.04f,5.46f,0,.09f,.055f,54);
    Part(iron,13,6.77f,0,.11f,.09f,54);
    for(int r=-26;r<=26;r++)Part(edge,13,5.76f,r,.06f,1.01f,.06f);
    for(int r=-3;r<=3;r++){
     float z=r*7.5f;
     Part(edge,16,8,z,.068f,4.3f,.068f);
     Part(iron,16,7.94f,z,1.7f,.17f,1.7f);
     Part(gold,16,7.49f,z,1.26f,.45f,1.26f);
     Part(iron,16,7.38f,z,1.44f,.11f,1.44f);
     SpillLight(V(16,7.2f,z),new Color(1,.54f,.22f),10,4900);
     Part(dark,10,.25f,z,2,1.13f,5);
     Part(iron,10,1.38f,z,2.2f,.14f,5.22f);
     Part(dark,10,2.7f,z,.23f,1.53f,5);
     for(int row=0;row<6;row++)for(int col=0;col<4;col++)
      Part((col==0||row==2)?warm:cool,10.13f,2.91f+row*.211f,z+col*1.13f-1.7f,.046f,.063f,.29f+.64f*(float)rng.NextDouble());
     Part(iron,18,.24f,z,1.2f,.49f,3.7f);
     Part(M("Wood"),18,.73f,z,1.28f,.11f,3.85f);
    }
    Part(edge,21.22f,4.66f,0,.23f,.32f,55);
    Part(edge,21.22f,10.9f,0,.23f,.46f,55);
    for(int z=-26;z<=26;z+=4) {
     Part(iron,21.2f,.25f,z,.22f,.24f,1.84f);
     Part(iron,21.2f,1.24f,z,.09f,.085f,1.84f);
    }
    // Raised monoline lettering, read along the east facade toward the south.
    void Letter(string path,float start){
     foreach(var stroke in path.Split(' ')){
      var pts=new List<Vector3>();
      foreach(char code in stroke){int v=code-'0';pts.Add(V(29.22f,14.23f-v/3*.48f,start+v%3*.396f));}
      b.Tube(gold,pts,.042f,7);
     }
    }
    string[] name={"60428","602 35 68","602543 48","17","601576","17","618 35","6082"};

    for(int l=0;l<name.Length;l++)Letter(name[l],-6.68f+l*1.78f);
    for(int t=-4;t<=4;t++){
     float z=t*6.6f;
     Part(stone,26.8f,0,z,1.25f,14,1.14f,true);
     Part(edge,27.48f,.42f,z,.17f,11.7f,.46f);
     Part(gold,27.6f,1.18f,z,.083f,3.37f,.115f);
     Part(iron,24.38f,11.76f,z,6.3f,.74f,1.35f);
     if(t<4)Part(lamp,24.4f,12.12f,z+3.3f,.22f,.13f,4.95f);
    }
    Part(stone,23,12.3f,0,12,2.7f,58,true);
    Part(iron,23,15,0,12.4f,.26f,58.4f);
    Part(dark,29.07f,12.93f,0,.18f,1.55f,56);
    for(int t=-2;t<=2;t++)SpillLight(V(25,5,t*12),new Color(1,.48f,.19f),11,2800);
    // South frontage: clerestory lights, fluted bays and recessed metal shutters.
    for(int u=0;u<6;u++){
     float x=-25.5f+u*5.9f;
     Part(iron,x,.23f,-29.15f,5.12f,10.4f,.27f);
     Part(dark,x,.38f,-29.33f,4.78f,4.14f,.14f);
     for(int r=0;r<12;r++)Part(edge,x,.58f+r*.312f,-29.427f,4.66f,.07f,.06f);
     for(int row=0;row<2;row++)for(int g=-1;g<=1;g++)
      Part((u+row)%3==1?warm:glass,x+g*1.51f,5.1f+row*2.52f,-29.32f,1.38f,2.34f,.11f);
     Part(stone,x+2.81f,0,-29.37f,.44f,13,.79f);
     Part(iron,x,4.57f,-29.57f,5.23f,.29f,1.14f);
     Part(gold,x,4.49f,-30.17f,2.82f,.058f,.065f);
    }
    Part(edge,-11,11,-29.33f,36.1f,.48f,.69f);
    for(int t=-2;t<=2;t++){
     Part(edge,15+t*2.45f,15,-26.19f,.64f,10,.43f);
     Part(iron,15+t*2.45f,15,-26.51f,.21f,9.3f,.28f);
    }
    Part(iron,15,38.9f,-20,14.32f,.36f,12.32f);
    Part(stone,15,39.26f,-20,12.2f,.72f,10.2f);
    Part(iron,15,39.98f,-20,.18f,7,.18f);
    Part(gold,15,46.98f,-20,.17f,.28f,.17f);
    Shaft(-13,15,9,24,31,12,2);
    Part(stone,15,15,-20,14,24,12,true);
    for(int t=-3;t<=3;t++)Part(iron,22.1f,16,-20+t*1.53f,.43f,10,.5f);
    // Double brass chapter ring and enamel clock face above the southern entrance.
    for(int face=0;face<2;face++){
     Vector3 At(float r,float a,float dep)=>face==0?V(22+dep,32+r*Mathf.Cos(a),-20+r*Mathf.Sin(a)):V(15+r*Mathf.Sin(a),32+r*Mathf.Cos(a),-26-dep);
     for(int m=0;m<2;m++){
      var ring=new List<Vector3>();
      for(int s=0;s<=64;s++)ring.Add(At(4.62f+m*.24f,s*Mathf.PI/32,.21f));
      b.Tube(m==0?gold:iron,ring,m==0?.047f:.15f,8);
     }
     for(int t=0;t<60;t++){
      float a=t*Mathf.PI/30;
      b.Tube(t%5==0?gold:iron,new[]{At(t%5==0?3.6f:4.09f,a,.19f),At(4.32f,a,.19f)},t%5==0?.093f:.046f,6);
     }
     b.Tube(gold,new[]{At(2.62f,-1.04f,.32f),At(0,0,.32f),At(3.5f,.88f,.32f)},.105f,8);
    }
   }else{
    bool docks=j>=9 && i<9;
    float h=docks?6:9;
    float len=34+4*rng.Next(5);
    Part(stone,-5,0,0,44,h,len,true);
    for(int k=-1;k<=1;k+=2){
     Part(iron,-5,h-.83f,k*len*.5f,45,.58f,2.4f);
     for(int q=-2;q<=2;q++){
      Part(docks?dark:glass,-5+q*8,.28f,k*(len*.5f+.07f),7.22f,h-1.72f,.18f);
      Part(q%2==0?warm:cool,-5+q*8,h-2.03f,k*(len*.5f+.2f),6.92f,.44f,.12f);
     }
     Part(dark,-5+k*22.12f,1,0,.26f,h-2,len-1);
     for(int t=-3;t<=3;t++)Part(stone,-5+k*22.48f,0,t*(len-3)/6,.89f,h,1);
     Part(gold,-5+k*22.65f,h-.81f,0,.12f,.12f,len-2);
    }
    if((i+j*2)%5==0){
     for(int k=-1;k<=1;k+=2)for(int t=-1;t<=1;t+=2){
      float cx=-5+k*10,cz=t*8;
      float top=h+10+(seed%4)*4;
      var axis=new[]{V(cx,h,cz),V(cx,top,cz)};
      b.Tube(iron,axis,6.3f,32);
      boxes.Add(new Bounds((axis[0]+axis[1])*.5f,new Vector3(11.4f,top-h,11.4f)));
      for(int l=0;l<=4;l++){
       float y=h+(top-h)*l/4;
       b.Tube(l==4?edge:dark,new[]{V(cx,y-.14f,cz),V(cx,y+.14f,cz)},6.46f,32);
      }
      for(int a=0;a<32;a++){
       float phi=a*Mathf.PI/16,theta=(a+1)*Mathf.PI/16;
       var u=V(cx+6.46f*Mathf.Cos(phi),top+.14f,cz+6.46f*Mathf.Sin(phi));
       var v=V(cx+6.46f*Mathf.Cos(theta),top+.14f,cz+6.46f*Mathf.Sin(theta));
       b.QuadW(stone,u,v,V(cx,top+1,cz),V(cx,top+1,cz));
      }
      Part(edge,cx,top+1,cz,2,.67f,2);
     }
    }else if(docks){
     for(int t=-2;t<=2;t++){
      Part(iron,-5+t*8,h,0,6,1.65f,len-2);
      Part(glass,-5+t*8,h+1.65f,0,4,.23f,len-4);
     }
     Shaft(-17,h+1.9f,0,8,12,2+rng.Next(4),1);
    }else{
     int count=7+rng.Next(19);
     Shaft(-13,h,0,22,len-6,count,seed%3);
     if(i%2==0)Shaft(9,h,5,12,18,4+rng.Next(7),2);
     if(count>18){
      for(int q=-1;q<=1;q+=2)Part(iron,-13+q*9,h+count*3.45f,0,1,7,5);
     }
    }
   }
   var go=b.Bake(hall?"Meridian Hall":"North Works "+i+"."+j,root);go.layer=10;
   foreach(var box in boxes){buildings.Add(box);AddBox(go,box.center,box.size);}
  }
 }
}