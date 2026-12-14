using UnityEngine;
namespace Briar {
    internal static class NeedArt {
        internal static readonly Color32[] Tints={
            Outfits.RGB(Outfits.Orange),Outfits.RGB(Outfits.Lilac),
            Outfits.RGB(Outfits.Honey),Outfits.RGB(Outfits.Orchid),
            Outfits.RGB(Outfits.Ice),Outfits.RGB(Outfits.Pink),
            Outfits.RGB(Outfits.Blue),Outfits.RGB(Outfits.Green),
            Outfits.RGB(Outfits.Lemon),Outfits.RGB(Outfits.Ice)
        };
        // Draw at native pixel resolution. Each button scales its sprite as one unit.
        internal enum Tool { Kitchen,Market,Skills,Voice,Clock,Roof,Save }
        private static readonly Sprite[] Tools=new Sprite[7];
        internal static Sprite Badge(Tool tool) {
            int id=(int)tool;
            if(Tools[id]) return Tools[id];
            const int size=16;
            var map=new Color32[size*size];
            var ink=OrchardUI.Rail;
            var white=OrchardUI.White;
            var gold=Outfits.RGB(Outfits.Honey);
            var red=Outfits.RGB(Outfits.Coral);
            var blue=Outfits.RGB(Outfits.Blue);
            var ice=OrchardUI.Sky;
            void Bar(int x,int y,int width,int height,Color32 paint) {
                for(int row=y;row<y+height;row++) for(int col=x;col<x+width;col++)
                    map[row*size+col]=paint;
            }
            switch(tool) {
                case Tool.Kitchen:
                    Bar(1,8,7,3,ink);
                    Bar(3,0,3,10,ink);
                    for(int i=1;i<=5;i+=2) Bar(i,10,1,5,white);
                    Bar(1,9,5,2,white);
                    Bar(3,1,2,9,ice);
                    Bar(10,6,5,7,ink);
                    Bar(12,0,3,8,ink);
                    Bar(10,7,3,6,white);
                    Bar(11,13,2,2,white);
                    Bar(12,1,2,14,gold);
                    break;
                case Tool.Market:
                    Bar(1,0,14,12,ink);
                    Bar(2,1,12,3,gold);
                    Bar(2,5,1,4,white);
                    Bar(13,5,1,4,white);
                    for(int i=0;i<5;i++) {
                        var fabric=i%2==0?red:white;
                        Bar(3+2*i,13,2,2,fabric);
                        Bar(2+2*i+i/2,11,3,2,fabric);
                        Bar(i*3,9,3,2,fabric);
                        Bar(1+i*3,8,1,1,fabric);
                    }
                    break;
                case Tool.Skills:
                    Bar(0,2,16,11,ink);
                    Bar(6,1,4,2,ink);
                    for(int i=0;i<2;i++) {
                        int x=1+i*7;
                        Bar(x,3,7,10,gold);
                        Bar(x,5,6,9,white);
                        for(int row=7;row<13;row+=2) Bar(x+1,row,4,1,blue);
                    }
                    Bar(7,3,1,10,ink);
                    Bar(11,2,2,4,red);
                    break;
                case Tool.Voice:
                    Bar(0,5,6,6,ink);
                    Bar(1,6,4,5,ice);
                    for(int i=0;i<5;i++) Bar(i+4,6-i,1,5+2*i,gold);
                    for(int i=0;i<2;i++) {
                        int x=10+i*3;
                        Bar(x,10+i,1,1,white);
                        Bar(x+1,7-i,1,3+2*i,white);
                        Bar(x,6-i,1,1,white);
                    }
                    break;
                case Tool.Clock:
                    for(int y=0;y<16;y++) for(int x=0;x<16;x++) {
                        int r=(x-8)*(x-8)+(y-8)*(y-8);
                        if(r<=55) Bar(x,y,1,1,r<30?white:r<44?gold:ink);
                    }
                    Bar(7,7,2,6,ink);
                    Bar(8,7,4,2,ink);
                    Bar(7,7,2,2,red);
                    break;
                case Tool.Roof:
                    Bar(2,1,12,8,ink);
                    Bar(3,2,10,6,white);
                    Bar(6,2,4,5,blue);
                    Bar(11,10,2,4,gold);
                    for(int i=0;i<8;i++) {
                        Bar(i,6+i,16-i*2,2,ink);
                        Bar(i,8+i,16-i*2,1,red);
                    }
                    break;
                case Tool.Save:
                    Bar(1,0,14,14,ink);
                    Bar(1,14,12,1,ink);
                    Bar(2,1,12,12,blue);
                    Bar(2,13,11,1,blue);
                    Bar(4,9,8,5,ice);
                    Bar(9,10,2,4,ink);
                    Bar(4,1,8,6,white);
                    Bar(5,5,6,1,red);
                    Bar(5,3,5,1,blue);
                    break;
            }
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                name=tool.ToString(),filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            tex.SetPixels32(map);
            tex.Apply(false,true);
            return Tools[id]=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }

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
