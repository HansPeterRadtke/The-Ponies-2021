using UnityEngine;
namespace Briar {
    internal static class NeedArt {
        internal static readonly Color32[] Tints={
            new Color32(255,154,121,255),new Color32(180,172,255,255),
            new Color32(248,191,111,255),new Color32(255,146,181,255),
            new Color32(110,208,244,255),new Color32(151,221,192,255),
            new Color32(137,188,255,255),new Color32(192,219,120,255),
            new Color32(255,205,105,255),new Color32(141,198,231,255)
        };
        private static readonly Sprite[] Cache=new Sprite[10];
        internal static Sprite Symbol(int id) {
            if(Cache[id]) return Cache[id];
            const int size=96;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Household symbol "+id,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float u=(x-47.5f)*.5f, v=(y-47.5f)*.5f, r=Mathf.Sqrt(u*u+v*v);
                bool O(float a,float b,float w,float h) => (u-a)*(u-a)/(w*w)+(v-b)*(v-b)/(h*h)<1;
                bool B(float a,float b,float w,float h) => Mathf.Abs(u-a)<w && Mathf.Abs(v-b)<h;
                bool icon=false;
                switch(id) {
                    case 0:
                        icon=O(4,-2,8,10)||O(-4,-2,8,10)||O(-4,11,5,2)||B(0,8,1,6);
                        if(O(-6,2,1.5f,3.3f)) icon=false;
                        break;
                    case 1: icon=O(-2,-1,12,12) && !O(4,4,11,11) || O(8,7,2,2); break;
                    case 2: icon=B(0,-5,13,4)||B(0,5,9,5)||B(0,0,9,1)||B(-12,-1,2,5)||B(12,-1,2,5)||B(-8,-9,2,3)||B(8,-9,2,3);break;
                    case 3: icon=O(-8,-7,5,4)||O(6,-5,5,4)||B(-4,1,1.5f,8)||B(10,4,1.5f,9)||B(3,8+u*.16f,8,2);break;
                    case 4: icon=O(-4,-4,8,8)||O(6,7,5,5)||O(8,-6,3,3)||O(-8,9,2.4f,2.4f);
                        if(O(-6,0,2,1.5f)||O(5,9,1,1)) icon=false;break;
                    case 5: icon=O(-5,5,5,5)||O(6,4,4,4)||(O(-5,-9,8,7)||O(6,-8,6,6))&&v>-9;break;
                    case 6: icon=O(0,-4,9,9) || v>=-1 && Mathf.Abs(u)<(13-v)*.65f;
                        if(O(-4,-5,1.6f,3)) icon=false;break;
                    case 7: icon=(B(0,-5,10,6)||v>=0 && v<13-Mathf.Abs(u))&&!B(0,-8,3,5);break;
                    case 8: icon=r<8 || (r>10 && r<15 && Mathf.Cos(8*Mathf.Atan2(v,u))>.43f);break;
                    case 9: icon=O(0,6,8,7)||O(-7,3,6,5)||O(8,3,6,5)||O(-7,-8,1.5f,3.6f)||O(0,-9,1.5f,3.6f)||O(7,-8,1.5f,3.6f);break;
                }
                int edge=Mathf.Min(Mathf.Min(x,y),Mathf.Min(size-1-x,size-1-y));
                pixels[y*size+x]=icon?Tints[id]:edge<3?OrchardUI.Sky:edge<6?OrchardUI.Switch:OrchardUI.Rail;
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);
            return Cache[id]=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f));
        }
    }
}
