using System;
using System.Collections.Generic;
using PoneCrafter.Json;
using PoneCrafter.Model;
using UnityEngine;

namespace Briar {
    internal static class Finishes {
        public static Guid Id(int n) => new Guid("ea570515-c0fe-4485-bab6-"+n.ToString("D12"));

        public static void Floors(Dictionary<Guid,FloorPreset> stock) {
            string[] names = {"Maple boards","Woven indigo","Mint checker","Herringbone brick","Rose mosaic","Pine planks"};
            for (int i=0;i<names.Length;i++) {
                int k=i+1;
                if (stock.ContainsKey(Id(k))) continue;
                var spec = new JsonFloor {uuid=Id(k).ToString(),name=names[i],price=6+i*2,
                    description="Lay by dragging across the ground."};
                stock.Add(Id(k),new FloorPreset(new Floor(spec,Swatch(k,names[i]))));
            }
        }

        public static void Walls(Dictionary<Guid,WallCoverPreset> stock) {
            string[] names = {"Apricot panel","Sea glass","Orchard stripes","Pink stucco","Garden view","Ink blue",
                "Apple orchard","Alpine meadow","Lily pond","Orchard valley"};
            for (int i=0;i<names.Length;i++) {
                int k=i+11;
                if (stock.ContainsKey(Id(k))) continue;
                var spec = new JsonWallCover {uuid=Id(k).ToString(),name=names[i],price=8+i*2,
                    description=k>=17 ? "Framed landscape on timber paneling. Apply to one side of a wall." :
                        k==15 ? "A painted garden window with an oak surround." : "A painted finish with a timber baseboard."};
                var finish = k>=17 ? Framed(k,names[i]) : Swatch(k,names[i]);
                stock.Add(Id(k),new WallCoverPreset(new WallCover(spec,finish)));
            }
        }

        static Texture2D Framed(int k,string title) {
            string[] paintings={"Orchard","Glade","Lilies","Vale"};
            var picture=Resources.Load<Texture2D>("OrchardArt/"+paintings[k-17]);
            if (!picture || !picture.isReadable) return Swatch(12,title);
            const int w=256, h=640;
            var tex = new Texture2D(w,h,TextureFormat.RGB24,true) {name=title};
            var data = new Color32[w*h];
            int height = Mathf.RoundToInt(204f*picture.height/picture.width);
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                int dx=x-128,dy=y-423;
                int rim=Mathf.Max(Mathf.Abs(dx)-102,Mathf.Abs(dy)-height/2);
                if(rim<0) {
                    data[w*y+x]=picture.GetPixelBilinear(.5f+dx/204f,.5f+dy/(float)height);
                    continue;
                }
                int ink=rim<5 ? 0xfff2cd : rim<8 ? 0xf5b14c : rim<15 ? 0x653c32 :
                    WallColor(k==19 ? 16 : k==17 ? 11 : 12,x/2,y*256/h);
                data[w*y+x]=new Color32((byte)(ink>>16),(byte)(ink>>8),(byte)ink,255);
            }
            tex.SetPixels32(data);
            tex.Apply(true,true);
            return tex;
        }

        static int FloorColor(int n,int x,int y) {
            switch(n) {
                case 2:
                    int r=Mathf.Abs(x-64)+Mathf.Abs(y-64);
                    if (Mathf.Abs(r-54)<3 || r<10) return 0xf1b967;
                    if (Mathf.Abs(r-30)<2 || r>116) return 0xf7debb;
                    return r<30 ? 0x417c96 : 0x345870;
                case 3:
                    if (x%64<3 || y%64<3) return 0xfff6df;
                    return (x/64+y/64)%2==0 ? 0x81bda7 : 0xf6ebd0;
                case 4:
                    bool vertical=(x/64+y/64)%2==0;
                    int u=vertical ? y:x, v=vertical ? x:y;
                    if (u%64<3 || v%32<3) return 0xdbbe93;
                    return (v/32)%2==0 ? 0xc77555 : 0xb35c47;
                case 5:
                    if (x%32<2 || y%32<2) return 0xffe6d3;
                    return (x/32+y/32)%2==0 ? 0xdf7770 : 0xc46366;
                default:
                    int plank=y/32;
                    if (y%32<2 || (x+plank*47)%128<2) return n==6?0x663827:0xa96a47;
                    if (y%32==2) return n==6?0xca8a65:0xffdb94;
                    return n==6 ? (plank%2==0?0x9c5b46:0xb26e49) : (plank%2==0?0xf5bd7f:0xe9a869);
            }
        }

        static int WallColor(int n,int x,int y) {
            if (y<11 || y>245 || (y>=76 && y<85)) return 0x764331;
            if (y<76) return (x%32<3 || y<17 || y>70)?0xac694a:0xcf9266;
            if (n==15 && y>94 && y<231 && x>7 && x<120) {
                if (x<15 || x>112 || y<104 || y>222) return 0x945636;
                if (x<19 || x>108 || y<108 || y>218 || Mathf.Abs(x-64)<3 || Mathf.Abs(y-162)<3) return 0xffefcb;
                if (y<132+11*Mathf.Sin(x*.07f)) return 0x8bc175;
                if (y<154+10*Mathf.Sin(x*.07f+3)) return 0x639c83;
                return (x-81)*(x-81)+(y-191)*(y-191)<196 ? 0xffe79d:0x9edce4;
            }
            if (n==12) return 0x91cebb;
            if (n==13) return (x/16)%2==0 ? 0xce9869 : 0xffce8f;
            if (n==14) return 0xe9a39c;
            if (n==16) return 0x466481;
            return 0xffdfa1;
        }

        static Texture2D Swatch(int n,string name) {
            int height = n>10 ? 256:128;
            var texture = new Texture2D(128,height,TextureFormat.RGB24,true) { name=name };
            var pixels = new Color32[128*height];
            var rand = new System.Random(n);
            for (int y=0;y<height;y++) {
                for (int x=0;x<128;x++) {
                    int c=n>10 ? WallColor(n,x,y) : FloorColor(n,x,y);
                    int d=rand.Next(-4,5);
                    if(n==1 || n==6) d+=(int)(4*Mathf.Sin(y*1.6f+Mathf.Sin(x*.09f)));
                    pixels[128*y+x]=new Color32((byte)Mathf.Clamp((c>>16)+d,0,255),
                        (byte)Mathf.Clamp(((c>>8)&255)+d,0,255),(byte)Mathf.Clamp((c&255)+d,0,255),255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }
    }
}
