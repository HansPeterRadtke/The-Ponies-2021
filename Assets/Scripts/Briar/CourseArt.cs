using UnityEngine;

namespace Briar {
    // Small ink silhouettes on the six subject tabs. Cache the textures at high DPI.
    internal static class CourseArt {
        internal static readonly Color32[] Tints={
            new Color32(255,171,119,255), new Color32(125,194,249,255), new Color32(244,145,163,255),
            new Color32(166,217,129,255), new Color32(203,171,254,255), new Color32(255,208,104,255)
        };
        private static readonly Sprite[] Cache=new Sprite[Academy.Count];
        internal static Sprite Icon(int index) {
            if(Cache[index]) return Cache[index];
            const int size=96;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true) {name=Academy.Titles[index],wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float u=(x-47.5f)/2,v=(y-47.5f)/2;
                float r=Mathf.Sqrt(u*u+v*v);
                bool Disk(float a,float b,float w) => (u-a)*(u-a)+(v-b)*(v-b)<w*w;
                bool Box(float a,float b,float w,float h) => Mathf.Abs(u-a)<w && Mathf.Abs(v-b)<h;
                bool icon=false;
                switch((Skill)index) {
                    case Skill.Cooking:
                        icon=Disk(-8,4,6)||Disk(8,4,6)||Disk(0,7,7)||Box(0,0,9,7)||Box(0,-10,9,1.5f);
                        break;
                    case Skill.Mechanical:
                        icon=r>4 && (r<10 || r<13 && Mathf.Cos(8*Mathf.Atan2(v,u))>.13f);
                        break;
                    case Skill.Charisma:
                        icon=(u*u*.62f+v*v<104 || u<0 && u>-9 && v<0 && v>-10+u*.53f && v>u-6)
                            && !Disk(0,0,1.75f) && !Disk(6,0,1.75f) && !Disk(-6,0,1.75f);
                        break;
                    case Skill.Body:
                        icon=Box(0,0,12,2)||Box(-8,0,2,8)||Box(8,0,2,8)||Box(-12,0,1.5f,5)||Box(12,0,1.5f,5);
                        break;
                    case Skill.Logic:
                        icon=Disk(0,4,9)||Box(0,-4,5,3)||Box(0,-10,4,1.5f);
                        if(Mathf.Abs(u)<1 && v<4) icon=false;
                        break;
                    case Skill.Creativity:
                        icon=r<13 && !Disk(9,-9,7) && !Disk(-7,1,2.4f) && !Disk(-3,7,2.4f) &&
                            !Disk(4,6,2.4f) && !Disk(-4,-6,2.3f);
                        break;
                }
                pixels[y*size+x]=r>=23?new Color32(0,0,0,0):icon?new Color32(34,54,60,255):Tints[index];
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            Cache[index]=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f));
            return Cache[index];
        }
    }
}
