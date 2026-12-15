using System;
using PoneCrafter.Model;
using UnityEngine;
using static Briar.Carve;
using Item=Briar.CottageKit.Item;

namespace Briar {
    // The 2000 PC catalog, checked against Prima's original Material Sims chapter.
    // Names, prices and ratings are historical data; meshes/descriptions are made here.
    internal static class ClassicObjects {
        internal sealed class Entry {
            internal readonly Item id;
            internal readonly string name, description, type;
            internal readonly ObjectCategory category;
            internal readonly int price, width, depth;
            internal readonly PlacementType placement;
            internal readonly NeedStats needs;
            internal Entry(Item id,string name,ObjectCategory category,int price,string description,
                string type="decor",int width=1,int depth=1,PlacementType placement=PlacementType.Ground,NeedStats needs=null) {
                this.id=id;this.name=name;this.category=category;this.price=price;this.description=description;
                this.type=type;this.width=width;this.depth=depth;this.placement=placement;this.needs=needs??new NeedStats();
            }
        }
        internal static readonly Entry[] Items={
            new Entry(Item.Piano,"Chimeway & Daughters Piano",ObjectCategory.Misc,3500,"Play the piano to improve Creativity and have fun. An upright wooden piano with its own bench.","piano",2,2,needs:new NeedStats{fun=4,room=3}),
            new Entry(Item.Exercise,"\"Exerto\" Benchpress Exercise Machine",ObjectCategory.Misc,700,"Work out to build Body. Exercise costs energy and hygiene.","exercise",1,2),
            new Entry(Item.Television,"Monochrome TV",ObjectCategory.Electronics,85,"A small black-and-white television. Watch alone or together and choose a channel.","television",needs:new NeedStats{fun=2}),
            new Entry(Item.Computer,"Moneywell Computer",ObjectCategory.Electronics,999,"A beige desktop computer for playing games. Place on a desk or table with a chair.","computer",placement:PlacementType.Surface,needs:new NeedStats{fun=3}),
            new Entry(Item.CoffeeMaker,"Mr. Regular-Joe Coffee",ObjectCategory.Appliances,85,"Brew coffee for a temporary energy boost. Coffee also fills the bladder.","coffee",placement:PlacementType.Counter,needs:new NeedStats{energy=1,bladder=-1}),
            new Entry(Item.ColorTelevision,"Trottco 27\" Color Television B94U",ObjectCategory.Electronics,500,"A color television with Action, Horror, Romance and Cartoon channels.","television",needs:new NeedStats{fun=4}),
            new Entry(Item.EspressoMachine,"Gagmia Simore Espresso Machine",ObjectCategory.Appliances,450,"A stronger energy boost and a little fun, with a larger bladder cost.","espresso",placement:PlacementType.Counter,needs:new NeedStats{energy=2,bladder=-2,fun=1}),
            new Entry(Item.Basketball,"SuperDoop Basketball Hoop",ObjectCategory.Misc,650,"Shoot baskets for fun. Playing does not teach a skill.","basketball",1,2,needs:new NeedStats{fun=4}),
            new Entry(Item.Pinball,"\"See Me, Feel Me\" Pinball Machine",ObjectCategory.Electronics,1800,"Play pinball for fun. Watch the ball bounce around the playfield.","pinball",1,2,needs:new NeedStats{fun=5}),
            new Entry(Item.PineBookcase,"Cheap Pine Bookcase",ObjectCategory.Misc,250,"Read for fun, study Cooking or study Mechanical. All bookcases teach at the same rate.","bookcase",needs:new NeedStats{fun=1}),
            new Entry(Item.ClassicMirror,"Narcisco Floor Mirror",ObjectCategory.Misc,150,"Practice speech in front of this freestanding mirror to improve Charisma.","mirror"),
            new Entry(Item.ClassicChair,"Werkbunnst All-Purpose Chair",ObjectCategory.Seating,80,"A red chair on a tubular steel frame for dining, chess or the computer.","chair",needs:new NeedStats{comfort=2}),
            new Entry(Item.ClassicTable,"NuMica Folding Card Table",ObjectCategory.Surfaces,95,"A square folding table with room for a meal or a computer.","table"),
            new Entry(Item.ClassicSofa,"Contempto Couch",ObjectCategory.Seating,200,"Sit down to recover Comfort, or take a nap to restore Energy.","couch",3,needs:new NeedStats{comfort=3,energy=5}),
            new Entry(Item.ClassicCounter,"NuMica Kitchen Counter",ObjectCategory.Surfaces,150,"A laminate kitchen counter for appliances and food preparation.","counter"),
            new Entry(Item.ClassicFridge,"Llamark Refrigerator",ObjectCategory.Appliances,600,"A basic refrigerator. Prepare a meal with a nearby stove.","fridge",needs:new NeedStats{hunger=6}),
            new Entry(Item.ClassicRange,"Dialectric Free Standing Range",ObjectCategory.Appliances,400,"A four-burner range. Cooking skill improves the food you prepare.","stove",needs:new NeedStats{hunger=5}),
            new Entry(Item.ClassicSink,"Hydronomic Kitchen Sink",ObjectCategory.Plumbing,250,"Wash your hands or clean up used dishes.","sink",placement:PlacementType.Counter,needs:new NeedStats{hygiene=2}),
            new Entry(Item.ClassicToilet,"Hygeia-O-Matic Toilet",ObjectCategory.Plumbing,300,"A basic porcelain toilet.","toilet",needs:new NeedStats{bladder=8}),
            new Entry(Item.ClassicBed,"Spartan Special",ObjectCategory.Seating,300,"A plain single bed. Sleep to restore Energy and Comfort.","singleBed",1,2,needs:new NeedStats{comfort=6,energy=7}),
            new Entry(Item.ClassicTub,"Justa Bathtub",ObjectCategory.Plumbing,800,"A simple bathtub that restores Hygiene and Comfort.","bathtub",1,2,needs:new NeedStats{comfort=3,hygiene=6}),
            new Entry(Item.ClassicLamp,"Halogen Heaven Lamp by Contempto",ObjectCategory.Lighting,50,"An upright floor lamp with a broad halogen shade.","lamp"),
            new Entry(Item.BottleLamp,"Bottle Lamp",ObjectCategory.Lighting,25,"A bottle-base table lamp for a bedside table or desk.","lamp",placement:PlacementType.Surface),
            new Entry(Item.AfricanViolet,"African Violet",ObjectCategory.Decoration,30,"Purple flowers in a small pot. A modest decoration for a table.",placement:PlacementType.Surface,needs:new NeedStats{room=1}),
            new Entry(Item.SpiderPlant,"Spider Plant",ObjectCategory.Decoration,35,"Arching green-and-cream leaves in a terracotta pot.",placement:PlacementType.Surface,needs:new NeedStats{room=1}),
            new Entry(Item.RubberTree,"Rubber Tree Plant",ObjectCategory.Decoration,120,"A tall indoor plant with broad, glossy leaves.",needs:new NeedStats{room=2}),
            new Entry(Item.Watercolor,"Watercolor by J.M.E.",ObjectCategory.Decoration,75,"A framed watercolor for the wall.",placement:PlacementType.Wall,needs:new NeedStats{room=1}),
            new Entry(Item.ClassicDresser,"Pinegulcher Dresser",ObjectCategory.Misc,250,"Change your outfit at a plain pine dresser.","briarWardrobe"),
            new Entry(Item.ClassicAquarium,"Poseidon's Adventure Aquarium",ObjectCategory.Misc,200,"Feed the fish and watch them swim for fun.","briarFish",needs:new NeedStats{fun=1,room=2}),
            new Entry(Item.ClassicBin,"Trash Can",ObjectCategory.Misc,30,"Dispose of used dishes and scraps.","trashBin")
        };
        internal static bool Contains(Item id) => Array.Exists(Items,e=>e.id==id);
        private const int Wood=0xa56a36,LightWood=0xd59656,DarkWood=0x5c3821,White=0xe8e5d9,
            Black=0x24262a,Steel=0x9ea5a8,Red=0x962633,Green=0x39734b;

        internal static void Draw(Carve b,Item id) {
            switch(id) {
                case Item.Piano: Piano(b);break;
                case Item.Exercise: Exercise(b);break;
                case Item.Television: Television(b,false);break;
                case Item.ColorTelevision: Television(b,true);break;
                case Item.Computer: Computer(b);break;
                case Item.CoffeeMaker: Coffee(b,false);break;
                case Item.EspressoMachine: Coffee(b,true);break;
                case Item.Basketball: Basketball(b);break;
                case Item.Pinball: Pinball(b);break;
                case Item.PineBookcase: Bookcase(b);break;
                case Item.ClassicMirror: Mirror(b);break;
                case Item.ClassicChair: Chair(b);break;
                case Item.ClassicTable:
                    b.Box(0x84bfc0,V(0,.965f,0),V(.96f,.07f,.96f));
                    Speckle(b,V(0,1.003f,0),.91f,.91f);
                    b.Box(White,V(0,.92f,0),V(1,.04f,1));Legs(b,.405f,.405f,.92f,Steel,.026f);break;
                case Item.ClassicSofa: Sofa(b);break;
                case Item.ClassicCounter: Counter(b);break;
                case Item.ClassicFridge: Fridge(b);break;
                case Item.ClassicRange: Range(b);break;
                case Item.ClassicSink: Sink(b);break;
                case Item.ClassicToilet: Toilet(b);break;
                case Item.ClassicBed: Bed(b);break;
                case Item.ClassicTub: Tub(b);break;
                case Item.ClassicLamp:
                    b.Post(Black,V(0,.01f,0),V(0,.09f,0),.24f,.24f);
                    b.Post(Black,V(0,.07f,0),V(0,1.79f,0),.033f,.027f);
                    b.Post(Black,V(0,1.75f,0),V(0,1.87f,0),.07f,.29f);
                    b.Post(0x1fff7ce,V(0,1.87f,0),V(0,1.875f,0),.263f,.263f);break;
                case Item.BottleLamp:
                    b.Oval(0x8f1717,V(0,.19f,0),V(.13f,.18f,.13f));
                    b.Post(0x8f1717,V(0,.27f,0),V(0,.4f,0),.07f,.035f);
                    b.Post(0xe4dbb8,V(0,.38f,0),V(0,.65f,0),.23f,.07f);
                    for(int i=0;i<24;i++){float a=i*Mathf.PI/12;b.Post(0xc5bb97,V(Mathf.Sin(a)*.23f,.38f,Mathf.Cos(a)*.23f),V(Mathf.Sin(a)*.07f,.65f,Mathf.Cos(a)*.07f),.003f,.003f);}
                    b.Post(0x1f6d69d,V(0,.375f,0),V(0,.38f,0),.205f,.205f);break;
                case Item.AfricanViolet: Plant(b,0);break;
                case Item.SpiderPlant: Plant(b,1);break;
                case Item.RubberTree: Plant(b,2);break;
                case Item.Watercolor: Painting(b);break;
                case Item.ClassicDresser: Dresser(b);break;
                case Item.ClassicAquarium: Aquarium(b);break;
                case Item.ClassicBin:
                    b.Box(0x687d8e,V(0,.32f,0),V(.43f,.62f,.40f));
                    b.Box(Black,V(0,.635f,0),V(.39f,.014f,.36f));
                    foreach(int x in new[]{-1,1})b.Box(0x536574,V(x*.207f,.65f,0),V(.025f,.035f,.42f));
                    foreach(int z in new[]{-1,1})b.Box(0x536574,V(0,.65f,z*.195f),V(.43f,.035f,.025f));break;
            }
        }
        private static void Legs(Carve b,float x,float z,float h,int tint=Wood,float radius=.042f) {
            foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})b.Post(tint,V(s*x,0,t*z),V(s*x,h,t*z),radius,radius);
        }
        private static void Piano(Carve b) {
            b.Box(Wood,V(0,.79f,-.45f),V(1.75f,1.55f,.5f));
            b.Box(LightWood,V(0,1.59f,-.45f),V(1.83f,.09f,.57f));
            b.Box(DarkWood,V(0,1.28f,-.18f),V(1.62f,.47f,.025f));
            for(int s=-1;s<=1;s+=2)b.Box(LightWood,V(s*.4f,1.28f,-.145f),V(.73f,.4f,.052f));
            b.Box(Wood,V(0,.96f,-.055f),V(1.79f,.13f,.64f));
            b.Box(Black,V(0,1.035f,.055f),V(1.57f,.026f,.35f));
            for(int i=0;i<52;i++)b.Box(White,V((i-25.5f)*.0298f,1.055f,.079f),V(.028f,.028f,.3f),0);
            for(int i=0;i<51;i++)if(i%7!=2 && i%7!=6)b.Box(Black,V((i-25)*.0298f,1.08f,-.015f),V(.017f,.045f,.17f),0);
            foreach(int s in new[]{-1,1}){
                b.Post(Wood,V(s*.80f,.02f,.16f),V(s*.8f,.94f,.16f),.036f,.052f);
                b.Box(LightWood,V(s*.8f,.08f,-.26f),V(.105f,.09f,1));
            }
            for(int i=-1;i<=1;i++)b.Box(0xc5ac71,V(i*.085f,.13f,-.08f),V(.045f,.025f,.18f));
            b.Box(LightWood,V(0,.55f,.65f),V(1.01f,.10f,.38f));
            foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})b.Post(Wood,V(s*.42f,0,.65f+t*.13f),V(s*.42f,.52f,.65f+t*.13f),.031f,.036f);
        }
        private static void Exercise(Carve b) {
            b.Box(Black,V(0,.055f,-.74f),V(.94f,.11f,.15f));b.Box(Black,V(0,.055f,.75f),V(.9f,.11f,.15f));
            b.Box(Black,V(0,.08f,0),V(.13f,.12f,1.7f));
            foreach(int s in new[]{-1,1})b.Box(Steel,V(s*.25f,1.04f,-.72f),V(.10f,2.01f,.13f));
            b.Box(Black,V(0,2.04f,-.72f),V(.66f,.11f,.2f));
            for(int i=0;i<10;i++)b.Box(Black,V(0,.25f+i*.092f,-.71f),V(.39f,.075f,.28f));
            b.Post(Steel,V(0,.12f,.58f),V(0,.55f,.58f),.05f,.05f);
            b.Post(Steel,V(0,.16f,-.35f),V(0,.55f,-.35f),.05f,.05f);
            b.Box(Black,V(0,.55f,.15f),V(.44f,.13f,1.3f));b.Box(Red,V(0,.63f,.15f),V(.41f,.08f,1.29f),.06f);
            foreach(int s in new[]{-1,1}) {
                b.Post(Steel,V(s*.15f,1.42f,-.65f),V(s*.48f,1.08f,-.31f),.029f,.029f);
                b.Post(Black,V(s*.48f,1.08f,-.31f),V(s*.48f,1.08f,-.13f),.043f,.043f);
            }
            b.Post(Black,V(0,1.04f,-.72f),V(0,2,-.72f),.011f,.011f);
        }
        internal static float ScreenHeight(Item id) => id==Item.ColorTelevision?1.06f:id==Item.Computer?.36f:1.13f;
        internal static float ScreenFront(Item id) => id==Item.ColorTelevision?.435f:id==Item.Computer?.14f:.255f;
        private static void Television(Carve b,bool colour) {
            float y=ScreenHeight(colour?Item.ColorTelevision:Item.Television),w=colour?.88f:.63f,h=colour?.75f:.47f;
            if(colour){b.Box(0x535756,V(0,.37f,0),V(.76f,.70f,.57f));b.Box(0x676c6b,V(0,.69f,0),V(.96f,.07f,.76f));b.Box(0x4b504f,V(0,.05f,0),V(.87f,.1f,.66f));}
            else{Legs(b,.28f,.20f,.90f,DarkWood,.017f);b.Box(DarkWood,V(0,.88f,0),V(.68f,.03f,.52f));foreach(int s in new[]{-1,1})b.Post(DarkWood,V(s*.28f,.40f,-.2f),V(s*.28f,.40f,.2f),.014f,.014f);b.Post(DarkWood,V(-.28f,.40f,.2f),V(.28f,.4f,.2f),.014f,.014f);}
            b.Box(colour?0x303636:0x4d5650,V(0,y,0),V(w,h,colour?.80f:.48f),.045f);
            b.Box(Black,V(-w*.08f,y,ScreenFront(colour?Item.ColorTelevision:Item.Television)),V(w*.72f,h*.75f,.025f),.12f);
            for(int j=0;j<2;j++)b.Post(Steel,V(w*.39f,y+.09f-j*.16f,.25f),V(w*.39f,y+.09f-j*.16f,.29f),.036f,.036f);
            for(int j=0;j<4;j++)b.Box(Black,V(w*.40f,y-.16f+j*.018f,.26f),V(w*.12f,.009f,.017f));
            if(!colour)foreach(int s in new[]{-1,1})b.Post(Steel,V(0,1.38f,0),V(s*.3f,1.73f,-.04f),.007f,.004f);
        }
        private static void Computer(Carve b) {
            b.Box(0xc7c6ad,V(-.34f,.26f,-.04f),V(.24f,.52f,.51f));
            for(int i=0;i<2;i++)b.Box(0x6a6e67,V(-.34f,.40f-i*.095f,.226f),V(.18f,.026f,.02f));
            b.Box(0xd7d6bf,V(.06f,.36f,-.11f),V(.49f,.44f,.47f),.045f);
            b.Box(0xc7c6ad,V(.06f,.10f,-.11f),V(.31f,.10f,.31f));
            b.Box(Black,V(.06f,.36f,.134f),V(.40f,.30f,.027f),.08f);
            b.Box(0xdedbc8,V(0,.035f,.37f),V(.64f,.055f,.22f),.02f,pitch:6);
            for(int y=0;y<4;y++)for(int x=0;x<11;x++)b.Box(0xa6a699,V((x-5)*.052f,.071f,.30f+y*.042f),V(.043f,.013f,.034f),0);
            b.Box(0x464d48,V(.39f,.035f,.24f),V(.16f,.06f,.16f));b.Post(Black,V(.39f,.06f,.24f),V(.39f,.20f,.24f),.018f,.018f);b.Oval(Black,V(.39f,.21f,.24f),V(.033f,.033f,.033f));
        }
        private static void Coffee(Carve b,bool espresso) {
            if(espresso) {
                // The original Gagmia is a copper lever machine, not a modern box machine.
                int copper=0xaa7147, brass=0xc7a173;
                b.Box(copper,V(0,.045f,0),V(.47f,.09f,.48f),.055f);
                b.Post(copper,V(-.08f,.08f,-.085f),V(-.08f,.49f,-.085f),.115f,.115f);
                b.Post(brass,V(-.08f,.47f,-.085f),V(-.08f,.52f,-.085f),.127f,.103f);
                b.Oval(Black,V(-.08f,.535f,-.085f),V(.035f,.025f,.035f));
                b.Post(brass,V(-.08f,.38f,-.035f),V(-.08f,.38f,.135f),.052f,.052f);
                b.Post(Black,V(-.08f,.37f,.12f),V(-.08f,.37f,.28f),.023f,.023f);
                b.Post(Steel,V(-.08f,.44f,.04f),V(.05f,.76f,.04f),.014f,.014f);
                b.Post(Black,V(.05f,.76f,.04f),V(.14f,.87f,.04f),.021f,.021f);
                b.Post(Steel,V(.07f,.36f,-.08f),V(.18f,.25f,.1f),.012f,.012f);
                b.Post(White,V(-.08f,.09f,.125f),V(-.08f,.20f,.125f),.058f,.066f);
                b.Post(Black,V(.17f,.09f,-.11f),V(.17f,.43f,-.11f),.055f,.055f);
                b.Post(Steel,V(.17f,.43f,-.11f),V(.17f,.49f,-.11f),.062f,.05f);
                return;
            }
            int c=0xd7d8cd;
            b.Box(c,V(0,.23f,-.06f),V(.35f,.46f,.28f));
            b.Box(Black,V(0,.033f,.04f),V(.48f,.07f,.42f));
            b.Box(c,V(0,.39f,.14f),V(.43f,.16f,.2f));
            b.Post(Black,V(0,.295f,.15f),V(0,.32f,.15f),.05f,.05f);
            b.Oval(0x648292,V(0,.17f,.13f),V(.15f,.12f,.14f));
            b.Post(Black,V(0,.26f,.13f),V(0,.275f,.13f),.127f,.13f);
            b.Post(Black,V(.14f,.12f,.13f),V(.14f,.25f,.13f),.025f,.025f);
            b.Box(0x1b7dd73,V(.13f,.34f,.248f),V(.035f,.04f,.011f));
        }
        private static void Basketball(Carve b) {
            b.Box(Black,V(0,.06f,-.68f),V(.72f,.13f,.43f));
            b.Post(Steel,V(0,.1f,-.69f),V(0,2.38f,-.69f),.045f,.045f);
            b.Box(White,V(0,2.20f,-.55f),V(.97f,.65f,.06f));
            foreach(int s in new[]{-1,1})b.Box(Red,V(s*.22f,2.17f,-.512f),V(.022f,.26f,.012f));
            b.Box(Red,V(0,2.30f,-.51f),V(.46f,.022f,.012f));
            b.Box(Red,V(0,2.04f,-.51f),V(.46f,.022f,.012f));
            for(int i=0;i<20;i++){
                float a=i*Mathf.PI/10,aa=(i+1)*Mathf.PI/10;
                b.Post(Red,V(.24f*Mathf.Cos(a),1.98f,-.25f+.24f*Mathf.Sin(a)),V(.24f*Mathf.Cos(aa),1.98f,-.25f+.24f*Mathf.Sin(aa)),.013f,.013f);
                if(i%2==0)b.Post(White,V(.23f*Mathf.Cos(a),1.97f,-.25f+.23f*Mathf.Sin(a)),V(.14f*Mathf.Cos(aa),1.62f,-.25f+.14f*Mathf.Sin(aa)),.006f,.006f);
            }
        }
        private static void Pinball(Carve b) {
            Legs(b,.34f,.66f,.72f,Steel,.026f);
            b.Box(0x343b72,V(0,.89f,.08f),V(.86f,.43f,1.55f),.025f,pitch:7);
            b.Box(Black,V(0,1.145f,.08f),V(.78f,.026f,1.46f),0,pitch:7);
            b.Box(0x509093,V(0,1.165f,.04f),V(.70f,.012f,1.30f),0,pitch:7);
            b.Box(0x404678,V(0,1.52f,-.67f),V(.90f,.83f,.20f));
            b.Box(0x1d7c48a,V(0,1.61f,-.556f),V(.78f,.48f,.018f));
            for(int i=0;i<5;i++)b.Box(i%2==0?0x1cd4f70:0x1589dbb,V((i-2)*.14f,1.61f,-.54f),V(.08f,.30f,.011f),roll:i*14-28);
            for(int i=0;i<5;i++)b.Post(i%2==0?0xc84350:0xf2bc59,V((i%3-1)*.22f,1.20f,-.27f+i*.16f),V((i%3-1)*.22f,1.28f,-.27f+i*.16f),.07f,.06f);
            foreach(int s in new[]{-1,1})b.Box(White,V(s*.14f,1.10f,.61f),V(.25f,.035f,.055f),yaw:s*22);
        }
        private static void Bookcase(Carve b) {
            b.Box(0xc0ad81,V(0,1,0),V(.92f,2,.34f));
            b.Box(DarkWood,V(0,1,.177f),V(.79f,1.82f,.02f));
            for(int y=0;y<5;y++){
                b.Box(0xd0bb90,V(0,.16f+y*.39f,.1f),V(.9f,.06f,.39f));
                for(int x=0;x<8;x++)b.Box(new[]{0x854639,0x365b6b,0x657447,0xb7a06c,0x544d77}[(x+y)%5],V((x-3.5f)*.09f,.31f+y*.39f,.17f),V(.071f,.24f+(x%3)*.024f,.18f),.002f,roll:x==7?-8:0);
            }
        }
        private static void Mirror(Carve b) {
            foreach(int s in new[]{-1,1}){
                b.Box(0x8e6829,V(s*.33f,.07f,0),V(.14f,.1f,.62f));
                b.Post(0xc49433,V(s*.33f,.05f,0),V(s*.33f,1.65f,0),.035f,.035f);
                b.Oval(0xdebc57,V(s*.33f,1.67f,0),V(.055f,.055f,.055f));
            }
            b.Oval(0xc49433,V(0,1.12f,0),V(.33f,.73f,.075f));
            b.Oval(0xadbfc0,V(0,1.12f,.065f),V(.28f,.66f,.015f));
            b.Box(0xd1dcda,V(-.08f,1.26f,.081f),V(.02f,.62f,.006f),roll:-25);
        }
        private static void Chair(Carve b) {
            foreach(int s in new[]{-1,1}){
                b.Post(Steel,V(s*.29f,.035f,-.30f),V(s*.29f,.035f,.29f),.020f,.020f);
                b.Post(Steel,V(s*.29f,.035f,.29f),V(s*.29f,.51f,.29f),.020f,.020f);
                b.Post(Steel,V(s*.29f,.51f,.29f),V(s*.29f,.51f,-.28f),.020f,.020f);
                b.Post(Steel,V(s*.29f,.51f,-.28f),V(s*.29f,1.16f,-.28f),.020f,.020f);
            }
            b.Box(0x892d29,V(0,.55f,0),V(.65f,.075f,.62f));
            b.Box(0x892d29,V(0,.99f,-.28f),V(.64f,.35f,.055f));
        }
        private static void Sofa(Carve b) {
            Legs(b,1.31f,.29f,.19f,Black,.05f);
            b.Box(0x9ca66a,V(0,.4f,0),V(2.93f,.52f,.87f),.1f);
            b.Box(0xadb77b,V(0,.86f,-.34f),V(2.92f,.65f,.24f),.14f);
            for(int i=-1;i<=1;i++)b.Box(0xb8c38b,V(i*.83f,.67f,.06f),V(.80f,.23f,.63f),.12f);
            foreach(int s in new[]{-1,1})b.Box(0x9da96f,V(s*1.35f,.71f,0),V(.22f,.55f,.93f),.16f);
            for(int i=-13;i<=13;i++){
                b.Box(0xd3d9aa,V(i*.10f,.86f,-.211f),V(.035f,.64f,.008f));
                if(Mathf.Abs(i)<=12)b.Box(0xd3d9aa,V(i*.10f,.79f,.06f),V(.035f,.008f,.63f));
            }
        }
        private static void Counter(Carve b) {
            b.Box(0x9c8258,V(0,.49f,0),V(.94f,.96f,.90f));
            b.Box(0x84bfc0,V(0,.99f,0),V(1,.07f,1));Speckle(b,V(0,1.028f,0),.94f,.94f);
            foreach(int s in new[]{-1,1}){
                b.Box(0xad9367,V(s*.22f,.49f,.46f),V(.40f,.84f,.03f));
                b.Oval(Black,V(s*.08f,.67f,.492f),V(.025f,.025f,.019f));
            }
            b.Box(Black,V(0,.04f,.44f),V(.94f,.08f,.08f));
        }
        private static void Speckle(Carve b,Vector3 c,float w,float d) {
            // Fixed geometry, not Random: identical catalog previews and save reloads.
            for(int i=0;i<140;i++){
                float x=((i*43)%139)/139f-.5f,z=((i*79)%137)/137f-.5f;
                b.Box(i%3==0?0xc2dddd:0x549292,c+V(x*w,0,z*d),V(.008f,.002f,.011f),0);
            }
        }
        private static void Fridge(Carve b) {
            b.Box(0x3e7778,V(0,.94f,0),V(.93f,1.87f,.88f),.055f);
            b.Box(0x659b99,V(0,.97f,.44f),V(.91f,1.78f,.06f),.05f);
            b.Box(0xacc5be,V(-.32f,1.02f,.49f),V(.026f,.37f,.046f));
            b.Box(0x234f50,V(0,.065f,.453f),V(.90f,.075f,.02f));
            b.Box(0x9cbbb2,V(0,1.91f,0),V(.91f,.025f,.85f));
        }
        private static void Range(Carve b) {
            b.Box(White,V(0,.49f,0),V(.96f,.96f,.89f));
            b.Box(Black,V(0,.46f,.46f),V(.73f,.47f,.027f));
            b.Box(0x6c7475,V(0,.46f,.48f),V(.59f,.30f,.018f));
            b.Box(Steel,V(0,.73f,.50f),V(.72f,.034f,.046f));
            b.Box(White,V(0,1.07f,-.4f),V(.95f,.25f,.09f));
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
                b.Post(Black,V(x*.23f,.98f,z*.21f),V(x*.23f,1.001f,z*.21f),.16f,.16f);
                for(int j=0;j<20;j++){float a=j*Mathf.PI/10,aa=(j+1)*Mathf.PI/10;b.Post(0x67605c,V(x*.23f+Mathf.Cos(a)*.11f,1.014f,z*.21f+Mathf.Sin(a)*.11f),V(x*.23f+Mathf.Cos(aa)*.11f,1.014f,z*.21f+Mathf.Sin(aa)*.11f),.009f,.009f);}
            }
            for(int i=-2;i<=1;i++)b.Post(Black,V(i*.17f+.08f,1.10f,-.34f),V(i*.17f+.08f,1.10f,-.31f),.035f,.035f);
        }
        private static void Sink(Carve b) {
            // Counter-mounted bowl: the supporting counter belongs to placement, not this mesh.
            b.Box(0x657173,V(0,.015f,0),V(.78f,.03f,.64f));
            b.Box(0x293d43,V(0,.034f,.015f),V(.62f,.012f,.43f),.035f);
            foreach(int x in new[]{-1,1})b.Box(Steel,V(x*.33f,.044f,.01f),V(.05f,.035f,.51f));
            foreach(int z in new[]{-1,1})b.Box(Steel,V(0,.044f,z*.25f),V(.68f,.035f,.05f));
            b.Post(Steel,V(0,.04f,-.28f),V(0,.30f,-.28f),.023f,.023f);
            b.Post(Steel,V(0,.30f,-.28f),V(0,.30f,-.06f),.023f,.023f);
            foreach(int x in new[]{-1,1})b.Box(Steel,V(x*.21f,.09f,-.28f),V(.12f,.03f,.035f));
        }
        private static void Toilet(Carve b) {
            b.Box(White,V(0,.65f,-.32f),V(.57f,.84f,.25f),.065f);
            b.Box(0xf8f5e9,V(0,1.09f,-.32f),V(.62f,.055f,.29f));
            b.Post(White,V(0,.02f,.08f),V(0,.43f,.08f),.17f,.31f);
            b.Oval(0xebe6d8,V(0,.44f,.09f),V(.35f,.12f,.38f));
            b.Oval(0x648590,V(0,.548f,.11f),V(.23f,.012f,.25f));
            b.Box(Steel,V(.22f,.98f,-.18f),V(.10f,.027f,.03f));
            b.Oval(0xc59561,V(0,.82f,-.16f),V(.285f,.35f,.026f));
            for(int i=-2;i<=2;i++)b.Box(0xa97846,V(i*.083f,.82f,-.128f),V(.008f,.56f,.007f));
        }
        private static void Bed(Carve b) {
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})b.Post(0x69757a,V(x*.42f,0,z*.92f),V(x*.42f,z<0?1.05f:.7f,z*.92f),.027f,.027f);
            foreach(int z in new[]{-1,1}){
                b.Post(0x69757a,V(-.42f,z<0?1.03f:.68f,z*.92f),V(.42f,z<0?1.03f:.68f,z*.92f),.027f,.027f);
                for(int x=-2;x<=2;x++)b.Post(0x69757a,V(x*.13f,.35f,z*.92f),V(x*.13f,z<0?1.02f:.67f,z*.92f),.012f,.012f);
            }
            b.Box(0x4d565b,V(0,.31f,0),V(.91f,.08f,1.88f));
            b.Box(White,V(0,.46f,0),V(.88f,.24f,1.82f),.08f);
            b.Box(0x713b22,V(0,.61f,.24f),V(.90f,.08f,1.32f),.06f);
            b.Box(0xf2edde,V(0,.64f,-.62f),V(.68f,.18f,.35f),.09f);
        }
        private static void Tub(Carve b) {
            b.Box(0xd9ded8,V(0,.33f,0),V(.94f,.65f,1.91f),.12f);
            b.Box(0x648b9c,V(0,.66f,0),V(.72f,.02f,1.61f),.11f);
            foreach(int s in new[]{-1,1}){
                b.Box(White,V(s*.41f,.68f,0),V(.13f,.08f,1.93f),.08f);
                b.Box(White,V(0,.68f,s*.90f),V(.79f,.08f,.13f),.08f);
            }
            b.Post(Steel,V(0,.66f,-.84f),V(0,.92f,-.84f),.025f,.025f);
            b.Post(Steel,V(0,.92f,-.84f),V(0,.92f,-.65f),.025f,.025f);
        }
        private static void Plant(Carve b,int kind) {
            float r=kind==2?.25f:.14f,h=kind==2?.38f:.22f;
            b.Post(0x9d573c,V(0,0,0),V(0,h,0),r*.75f,r);
            b.Post(0xb76c4a,V(0,h-.03f,0),V(0,h+.025f,0),r*1.05f,r*1.05f);
            b.Post(DarkWood,V(0,h+.026f,0),V(0,h+.03f,0),r*.90f,r*.9f);
            if(kind==2){
                b.Post(Wood,V(0,h,0),V(.04f,1.45f,0),.035f,.015f);
                for(int i=0;i<9;i++){
                    float a=i*2.39f,y=.55f+i*.12f;var end=V(Mathf.Sin(a)*.40f,y+.12f,Mathf.Cos(a)*.40f);
                    b.Post(Green,V(0,y,0),end,.018f,.007f);
                    b.Leaf(Green,V(0,y,0),end,V(Mathf.Cos(a)*.1f,0,-Mathf.Sin(a)*.1f),.06f);
                }
            }else for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;var tip=V(Mathf.Sin(a)*(kind==1?.36f:.22f),h+(kind==1?.13f:.09f),Mathf.Cos(a)*(kind==1?.36f:.22f));
                b.Leaf(i%2==0?Green:0x75924f,V(0,h,0),tip,V(Mathf.Cos(a)*(kind==1?.035f:.085f),0,-Mathf.Sin(a)*(kind==1?.035f:.085f)),kind==1?.18f:.055f);
                if(kind==0 && i%2==0){var c=tip*.6f+Vector3.up*.12f;for(int j=0;j<5;j++)b.Oval(0x795192,c+V(Mathf.Sin(j*1.256f)*.037f,0,Mathf.Cos(j*1.256f)*.037f),V(.035f,.012f,.034f));b.Oval(0xe4c36e,c,V(.014f,.016f,.014f));}
            }
        }
        private static void Painting(Carve b) {
            // The original inexpensive watercolor is a vertical set of three floral pictures.
            for(int i=0;i<3;i++) {
                float y=1.03f+i*.41f;
                b.Box(0x9b8659,V(0,y,-.455f),V(.29f,.36f,.04f));
                b.Box(0xe5dfb9,V(0,y,-.430f),V(.25f,.32f,.012f));
                b.Post(0x5d7141,V(-.035f,y-.11f,-.418f),V(.025f,y+.08f,-.418f),.009f,.009f);
                for(int j=0;j<5;j++)b.Oval(i==1?0x68608c:0x9c6188,V(.025f+Mathf.Sin(j*1.257f)*.045f,y+.07f+Mathf.Cos(j*1.257f)*.045f,-.415f),V(.035f,.034f,.006f));
                b.Oval(0x56743f,V(-.06f,y-.04f,-.415f),V(.053f,.023f,.006f));
                b.Oval(0x69824d,V(.045f,y-.08f,-.415f),V(.045f,.021f,.006f));
            }
        }
        private static void Dresser(Carve b) {
            Legs(b,.37f,.25f,.16f,Wood);
            b.Box(Wood,V(0,.57f,0),V(.87f,.91f,.63f));b.Box(LightWood,V(0,1.06f,0),V(.96f,.08f,.72f));
            for(int y=0;y<3;y++){
                b.Box(LightWood,V(0,.29f+y*.28f,.327f),V(.80f,.25f,.04f));
                foreach(int s in new[]{-1,1})b.Oval(DarkWood,V(s*.23f,.30f+y*.28f,.365f),V(.033f,.033f,.025f));
            }
        }
        private static void Aquarium(Carve b) {
            // Tall six-sided tank with black plinth and rim, as in Poseidon's Adventure.
            b.Post(Black,V(0,0,0),V(0,.20f,0),.39f,.39f,sides:6);
            b.Post(0x488b9b,V(0,.20f,0),V(0,1.28f,0),.355f,.355f,sides:6);
            b.Post(0x557174,V(0,.20f,0),V(0,.30f,0),.36f,.36f,sides:6);
            b.Post(Black,V(0,1.28f,0),V(0,1.41f,0),.39f,.39f,sides:6);
            b.Post(0x2a6472,V(0,1.412f,0),V(0,1.418f,0),.33f,.33f,sides:6);
            for(int i=0;i<6;i++) {float a=i*Mathf.PI/3;b.Post(Black,V(Mathf.Cos(a)*.36f,.19f,Mathf.Sin(a)*.36f),V(Mathf.Cos(a)*.36f,1.3f,Mathf.Sin(a)*.36f),.014f,.014f);}
            for(int i=-2;i<=2;i++)b.Post(Green,V(i*.085f,.29f,.31f),V(i*.085f+.025f,.58f+(i%2)*.10f,.31f),.014f,.007f);
        }
    }
}
