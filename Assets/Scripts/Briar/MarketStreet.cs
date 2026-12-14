using Model.Ponies;
using Model.Property;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // The shops face the south edge of the lot. None occupy a buildable tile.
    public sealed class MarketStreet : MonoBehaviour {
        private const int Ink=0x493244,Wood=0x864531,Oak=0xbc7048,Honey=0xffb84f,Cream=0xffe6b3;
        private static readonly int[] Colours={0xc34649,0x259584,0x485895};
        private static readonly int[] Tops={0xee7157,0x5bc4a2,0x748bdd};
        private readonly MeadowPony[] hosts=new MeadowPony[3];
        private Transform minute,hour,rotor;
        private readonly Light[] lanterns=new Light[3];
        private Property lot;
        internal void Answer(int n) { if(hosts[n]) hosts[n].Reply(); }
        internal MeadowPony Host(int n) => hosts[n];
        internal void Build(Property property) {
            lot=property;
            var lane=new GameObject("Lantern Market").transform;
            lane.SetParent(transform,false);
            lane.localPosition=V(20.5f,0,0);
            Part(lane,"Market square",Vector3.zero,b=>{
                for(int row=0;row<12;row++) for(int j=0;j<20;j++) {
                    var p=V(j*.827f-8.1f+.41f*(row%2),.012f,-.27f-row*.527f);
                    b.Box((row+j)%4==0?0xd89a73:(row+j)%3==0?0xce8d67:0xe9b083,p,V(.816f,.052f,.515f));
                }
                for(int i=-2;i<=1;i++) {
                    float x=2+4*i;
                    for(int s=0;s<2;s++) {
                        var basePos=V(x,.04f,-.45f-s*2.7f);
                        b.Post(0x28555a,basePos,basePos+Vector3.up*2.75f,.081f,.049f);
                        b.Post(Wood,basePos,basePos+Vector3.up*.29f,.184f,.115f,8);
                        b.Post(Honey,basePos+Vector3.up*2.4f,basePos+Vector3.up*2.51f,.116f,.128f);
                        b.Oval(0x1ffdf84,basePos+Vector3.up*2.68f,V(.146f,.211f,.146f));
                        b.Post(0x23575a,basePos+Vector3.up*2.87f,basePos+Vector3.up*3.01f,.185f,.046f,8);
                        b.Oval(Honey,basePos+Vector3.up*3.04f,V(.043f,.061f,.043f));
                    }
                    if(i==1) continue;
                    Vector3 Wire(int k) => V(x+k*.4f,2.88f-.37f*Mathf.Sin(k*Mathf.PI/10),-3.15f);
                    for(int k=1;k<=10;k++) {
                        b.Post(Ink,Wire(k-1),Wire(k),.015f,.015f,6);
                        if(k<10) b.Post(k%3==0?0x1ffbd54:k%3==1?0x1fff2ac:0x1ff8a79,Wire(k)-Vector3.up*.22f,Wire(k),.017f,.104f,5);
                    }
                }
            });
            for(int i=0;i<3;i++) {
                int n=i;
                float x=Market.Centre(i)-20;
                Part(lane,Market.Shops[n]+" kiosk",V(x,0,0),b=>Booth(b,n));
                hosts[n]=MeadowPony.Keeper(lane,n,V(x,.112f,-1.67f));
                var light=new GameObject("Stall lantern").AddComponent<Light>();
                light.transform.SetParent(lane,false);
                light.transform.localPosition=V(x,2.1f,-.21f);
                light.color=new Color(1,.61f,.28f);
                light.type=LightType.Point;
                light.renderMode=LightRenderMode.ForcePixel;
                light.range=5.3f;
                light.shadows=LightShadows.None;
                light.cullingMask=~LayerMask.GetMask("Preview","UI");
                light.enabled=false;
                lanterns[n]=light;
            }
            for(int j=-2;j<=2;j++) {
                int kind=j==0?0:j<0?1:2;
                Part(lane,"Gabled shop "+kind,V(j*4.05f,0,-5.5f),b=>Shop(b,kind));
            }
            var face=Part(lane,"Bell tower dial",V(4.05f,4.2f,-4.06f),b=>Clock(b,Vector3.zero,1,false));
            Transform Hand(string label,float length,int tint,float z) => Part(face,label,V(0,0,z),b=>{
                b.Post(tint,V(0,-.093f,0),V(0,length,0),.043f,.023f,8);
                b.Oval(Honey,Vector3.zero,V(.072f,.072f,.053f));
            });
            hour=Hand("Hour hand",.294f,Ink,.092f);
            minute=Hand("Minute hand",.465f,Wood,.118f);
            rotor=Part(lane,"Mill sails",V(-8.1f,4.72f,-3.69f),b=>{
                for(int i=0;i<4;i++) {
                    var q=Quaternion.Euler(0,0,i*90);
                    b.Post(Wood,Vector3.zero,q*V(0,1.43f,0),.051f,.042f);
                    for(int j=0;j<5;j++) b.Box(j==4?0xd95a45:Cream,q*V(.136f,.41f+.21f*j,0),V(.276f,.202f,.046f),.01f,roll:i*90);
                }
                b.Post(Oak,V(0,0,-1),V(0,0,.077f),.159f,.143f);
                b.Oval(Honey,V(0,0,.111f),V(.114f,.114f,.112f));
            });
            for(int s=-1;s<=1;s+=2) for(int j=0;j<5;j++) {
                var t=Part(lane,"Street spruce",V(s*(6.85f+.46f*j),0,-1.38f-1.42f*j),b=>Furnishings.Draw(b,CottageKit.Item.Spruce));
                t.localScale=Vector3.one*(.77f+.15f*j);
            }
        }
        private void Update() {
            if(!lot) return;
            var sky=Assets.Scripts.Controllers.DayCycleController.Instance;
            float power=sky?(1-sky.Daylight)*1.82f:0;
            foreach(var lamp in lanterns) {
                lamp.enabled=power>.015f;
                if(lamp.enabled) lamp.intensity=power;
            }
            hour.localRotation=Quaternion.Euler(0,0,(lot.GameTime%720)*.5f);
            minute.localRotation=Quaternion.Euler(0,0,(lot.GameTime%60)*6);
            rotor.Rotate(0,0,-Time.deltaTime*6.8f);
        }
        private static void Clock(Carve b,Vector3 p,float s,bool fixedHands) {
            Vector3 P(float x,float y,float z)=>p+V(x,y,z)*s;
            b.Post(Ink,P(0,0,-.17f),P(0,0,-.069f),.669f*s,.656f*s,24);
            b.Post(Honey,P(0,0,-.08f),P(0,0,0),.625f*s,.621f*s,28);
            b.Post(0x1fff0c1,P(0,0,-.01f),P(0,0,.031f),.558f*s,.562f*s,28);
            for(int k=0;k<12;k++) {
                var q=Quaternion.Euler(0,0,k*30);
                b.Box(Ink,p+q*V(0,.485f,.044f)*s,V(.038f,.083f,.028f)*s,.007f,roll:k*30);
            }
            if(fixedHands) {
                b.Post(Ink,P(0,0,.069f),P(-.288f,.294f,.069f),.054f*s,.037f*s,7);
                b.Post(Ink,P(0,0,.069f),P(.284f,.148f,.069f),.049f*s,.042f*s,7);
            }
        }
        private static void Shop(Carve b,int kind) {
            int paint=Colours[kind];
            float height=kind==2?4.7f:kind==1?4.1f:3.72f;
            b.Box(kind==2?0xa9bbc5:kind==0?0xf8c597:0xf0dda8,V(0,height*.5f,0),V(3.96f,height,2.56f));
            for(int s=-1;s<=1;s+=2) {
                b.Box(Wood,V(s*1.874f,height*.5f,1.31f),V(.184f,height,.12f));
                b.Box(Wood,V(.931f*s,height+.57f,0),V(2.51f,.158f,3.21f),roll:-31*s);
                for(int k=0;k<7;k++) {
                    float u=k*.306f;
                    b.Box(k%2==0?paint:Tops[kind],V(s*(u+.17f),height+1.285f-u*.602f,0),V(.416f,.115f,3.16f),roll:-31*s);
                }
                var pane=V(s*1.23f,height-.834f,1.32f);
                b.Box(Wood,pane,V(.89f,1.29f,.156f));
                b.Box(0x1ffc567,pane+V(0,0,.082f),V(.702f,1.107f,.06f));
                b.Box(Wood,pane+V(0,0,.138f),V(.069f,1.1f,.075f));
                b.Box(Wood,pane+V(0,.076f,.14f),V(.73f,.074f,.075f));
                b.Box(paint,pane+V(0,-.635f,.189f),V(1.075f,.125f,.392f));
                for(int j=-2;j<=2;j++) {
                    var bloom=pane+V(.166f*j,-.5f,.287f);
                    b.Oval(j%2==0?0x498150:0x70a143,bloom,V(.156f,.138f,.146f),sides:8);
                    b.Oval(j%2==0?0xffdb63:0xff7c73,bloom+V(.022f,.071f,.121f),V(.071f,.068f,.067f),sides:8);
                }
            }
            for(int j=0;j<10;j++) b.Box(Oak,V(0,height+.06f+.114f*j,0),V(3.84f-.373f*j,.135f,2.584f));
            b.Box(Wood,V(0,height,1.337f),V(3.92f,.134f,.112f));
            b.Box(Wood,V(0,height+.53f,1.326f),V(.175f,1.03f,.133f));
            b.Box(Wood,V(0,1.2f,1.34f),V(1.28f,2.43f,.144f));
            b.Box(paint,V(0,1.15f,1.44f),V(1.102f,2.306f,.11f));
            b.Oval(Honey,V(.37f,1.18f,1.54f),V(.076f,.076f,.067f));
            b.Box(0xa05645,V(1.23f,height+.71f,-.73f),V(.481f,1.842f,.494f));
            b.Box(Oak,V(1.23f,height+1.63f,-.73f),V(.653f,.159f,.663f));
        }

        private static void Booth(Carve b,int n) {
            int paint=Colours[n];
            b.Box(Wood,V(0,.056f,-1.43f),V(3.42f,.11f,2.67f));
            for(int j=0;j<9;j++) {
                float x=(j-4)*.38f;
                int tint=j%2==0?paint:Cream;
                b.Box(j%2==0?paint:Tops[n],V(x,.397f,-.47f),V(.372f,.578f,.655f));
                b.Box(tint,V(x,2.59f,-2.16f),V(.387f,.111f,1.656f),pitch:17);
                b.Box(tint,V(x,2.31f,-1.37f),V(.384f,.158f,.104f));
                b.Oval(tint,V(x,2.244f,-1.368f),V(.193f,.117f,.053f),sides:12);
            }
            b.Box(Oak,V(0,.719f,-.481f),V(3.558f,.148f,.817f));
            b.Box(Honey,V(0,.656f,-.088f),V(3.544f,.051f,.038f));
            b.Box(Wood,V(0,.15f,-.133f),V(3.466f,.108f,.088f));
            b.Box(Cream,V(0,.4f,-.108f),V(1.41f,.319f,.061f));
            for(int j=-2;j<=2;j++) b.Box(paint,V(j*.252f,.4f,-.068f),V(.144f,.144f,.04f),roll:45);
            for(int s=-1;s<=1;s+=2) {
                b.Post(Wood,V(1.531f*s,.11f,-1.656f),V(1.531f*s,2.478f,-1.656f),.075f,.066f);
                b.Post(Wood,V(1.531f*s,1.798f,-1.656f),V(1.531f*s,2.77f,-2.832f),.062f,.051f);
                b.Oval(0x1ffe28a,V(1.531f*s,1.844f,-1.449f),V(.133f,.182f,.138f));
                b.Post(Ink,V(1.531f*s,1.993f,-1.449f),V(1.531f*s,2.074f,-1.449f),.167f,.079f);
                b.Post(Ink,V(1.531f*s,2.035f,-1.449f),V(1.531f*s,2.343f,-1.449f),.018f,.018f);
                b.Box(Wood,V(s*1.027f,.849f,-.452f),V(1.09f,.116f,.62f));
                if(n==0) {
                    for(int k=-1;k<=1;k++) {
                        var loaf=V(s*1.04f+k*.32f,1.008f,-.441f);
                        b.Oval(s==1?0xbe602c:0xed9636,loaf,V(.151f,.134f,.263f),sides:14);
                        for(int j=-1;j<=1;j++) b.Oval(0xffcd78,loaf+V(0,.121f,.091f*j),V(.102f,.011f,.027f),yaw:21,sides:8);
                    }
                } else if(n==1) {
                    for(int i=-1;i<=1;i++) {
                        var p=V(s*1.021f+i*.352f,.908f,-.438f);
                        b.Post(0xb55241,p,p+Vector3.up*.211f,.113f,.159f);
                        for(int j=-1;j<=1;j++) {
                            var tip=p+V(.114f*j,.46f+.089f*Mathf.Cos(i*7+j*3),.084f*j);
                            b.Post(0x477640,p,tip,.017f,.014f,6);
                            b.Oval(0x6da743,p+V(.085f*j,.278f,0),V(.116f,.052f,.104f),roll:29*j,sides:8);
                            for(int k=0;k<5;k++) b.Oval(i==0?0xffcf57:j==0?0xffeed9:0xef6991,tip+Quaternion.Euler(0,0,k*72)*V(0,.064f,0),V(.043f,.059f,.024f),roll:k*72,sides:8);
                            b.Oval(Honey,tip+V(0,0,.024f),V(.052f,.052f,.034f),sides:8);
                        }
                    }
                } else {
                    for(int i=-1;i<=1;i++) {
                        var p=V(s*1.038f+i*.348f,.91f,-.411f);
                        b.Box(i==0?Oak:Wood,p+Vector3.up*.199f,V(.314f,.409f,.27f));
                        Clock(b,p+V(0,.242f,.163f),.232f,true);
                        b.Box(Honey,p+Vector3.up*.412f,V(.343f,.055f,.302f));
                    }
                }
            }
        }
    }
}
