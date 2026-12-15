using System;
using System.Collections.Generic;
using Model.Data;
using Model.Property;
using PoneCrafter.Json;
using PoneCrafter.Model;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // IDs are save-file keys. Never renumber them when changing the order in the store.
    internal static class CottageKit {
        internal enum Item {
            Chair=1, Loveseat=2, OakTable=3, EndTable=4, Cupboard=5, Pot=6, Clock=7, Lamp=8,
            Books=9, BerryTree=10, Border=11, Spruce=12, Fence=13, Hearth=14, Bath=15, Bed=16,
            Fridge=17, Range=18, Bin=19, Stereo=20, Toilet=21, Mug=22, AppleCrate=23, Lantern=24,
            Passage=25, Casement=26, Cart=27, Workshop=28, Mirror=29, Barre=30, Chess=31, Easel=32, Planter=33, Spring=34, Roses=35,
            CanopyBed=36, Shower=37, Basin=38, Wardrobe=39, NightLight=40, Aquarium=41,
            Piano=42, Exercise=43, Television=44, Computer=45, CoffeeMaker=46,
            ColorTelevision=47, EspressoMachine=48, Basketball=49, Pinball=50, PineBookcase=51,
            ClassicMirror=52, ClassicChair=53, ClassicTable=54, ClassicSofa=55, ClassicCounter=56,
            ClassicFridge=57, ClassicRange=58, ClassicSink=59, ClassicToilet=60, ClassicBed=61,
            ClassicTub=62, ClassicLamp=63, BottleLamp=64, AfricanViolet=65, SpiderPlant=66,
            RubberTree=67, Watercolor=68, ClassicDresser=69, ClassicAquarium=70, ClassicBin=71,
            Board=81, Breakfast=82, Puddle=83,
            PartyCannon=100, SewingMachine=101, LibraryLectern=102, DressForm=103,
            AppleBarrel=104, DaringDoBook=105, BirdPerch=106
        }

        // Match the existing cooking and needs action identifiers, with mod assets taking precedence.
        internal static Guid Key(Item item) {
            switch (item) {
                case Item.Board: return new Guid("0000418e-663a-c38b-4deb-182df032981e");
                case Item.Breakfast: return new Guid("000001ee-ffd5-c794-1cda-cf42be44ae72");
                case Item.Puddle: return new Guid("00000100-0000-0000-0022-000000034601");
                default: return new Guid("ac5f7c09-d2c3-4013-b7ba-"+((int)item).ToString("D12"));
            }
        }

        internal static void Stock(Dictionary<Guid,FurniturePreset> stock) {
            void Add(Item id, string name, ObjectCategory category, int price, string description, string tag="decor",
                int width=1, int depth=1, bool tabletop=false, NeedStats needs=null,PlacementType? placement=null) {
                Guid key = Key(id);
                if (stock.ContainsKey(key)) return;
                var tiles = new Vector2Int[width*depth];
                for (int i=0;i<tiles.Length;i++) tiles[i] = new Vector2Int(i%width,i/width);
                bool opening = id==Item.Passage || id==Item.Casement;
                var spec = new JsonFurniture {
                    uuid=key.ToString(), name=name, category=category, price=price, description=description,
                    tags=new[]{new JsonFurniture.TagJson {name="type", value=tag}},
                    pickupable=true, sellable=true, occupiedTiles=tiles,
                    placementType=placement??(opening ? PlacementType.ThroughWall :
                        tabletop ? PlacementType.GroundOrSurface : PlacementType.Ground),
                    needStats=needs ?? new NeedStats(), skillStats=Lessons.Stats(id), requiredAge=RequiredAge.Any
                };
                var furniture = new Furniture(spec,null,Array.Empty<Texture2D>());
                stock.Add(key,new FurniturePreset(furniture, () => {
                    var model = new GameObject(name);
                    var shape = Part(model.transform,"Briar "+id,Vector3.zero,b => Furnishings.Draw(b,id));
                    var bounds = shape.GetComponent<MeshFilter>().sharedMesh.bounds;
                    var box = shape.gameObject.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = V(Mathf.Min(width-.025f,bounds.size.x),bounds.size.y,Mathf.Min(depth-.025f,bounds.size.z));
                    if (opening) {
                        var lower = Part(model.transform,"Briar "+id+" lowered",Vector3.zero,
                            b => Furnishings.DrawOpening(b,id==Item.Casement,true));
                        model.AddComponent<WallOpening>().Prepare(lower);
                    }
                    if (id==Item.Planter) model.AddComponent<KitchenGarden.Display>();
                    if (id==Item.Basin || id==Item.Shower || id==Item.Aquarium)
                        model.AddComponent<HouseDetails>().Prepare(id);
                    if (id==Item.BerryTree) OrchardTree.Plant(model.transform);
                    if (id==Item.Chess || tag=="chess") ChessBoard.Prepare(model);
                    if (id>=Item.Piano && id<=Item.Pinball || id==Item.ClassicAquarium)
                        model.AddComponent<ClassicFixture>().Prepare(id);
                    if (PonyObjects.Contains(id))model.AddComponent<PonyObjectDetails>().Prepare(id);
                    return model;
                }));
            }
            Add(Item.Chair,"Bramble chair",ObjectCategory.Seating,85,"A woven cushion on turned oak legs.","chair",needs:new NeedStats{comfort=6});
            Add(Item.Loveseat,"Lagoon settee",ObjectCategory.Seating,380,"A soft place for two, with honey and rose cushions.","couch",2,needs:new NeedStats{comfort=9});
            Add(Item.OakTable,"Breakfast table",ObjectCategory.Surfaces,155,"A solid plank top with room for two place settings.","table",2);
            Add(Item.EndTable,"Acorn table",ObjectCategory.Surfaces,70,"A small round stand for a mug or a plant.","endTable");
            Add(Item.Cupboard,"Sage dresser",ObjectCategory.Surfaces,240,"A painted kitchen counter with brass pulls.","counter");
            Add(Item.Pot,"Fern in clay",ObjectCategory.Decoration,26,"A spray of glossy leaves in a glazed pot.",tabletop:true);
            Add(Item.Clock,"Copper clock",ObjectCategory.Decoration,75,"A miniature mantelpiece clock.",tabletop:true);
            Add(Item.Lamp,"Honey lamp",ObjectCategory.Lighting,94,"Pleated gold shade on a dark spindle.");
            Add(Item.Books,"Library ladder",ObjectCategory.Misc,185,"Read for fun, study Cooking or study Mechanical.","bookcase",needs:new NeedStats{fun=1});
            Add(Item.BerryTree,"Orchard apple",ObjectCategory.Gardening,110,"Eat an apple or sell the harvest. Fruit returns at 6 AM.");
            Add(Item.Border,"Cottage flowers",ObjectCategory.Gardening,18,"A border of daisies and pink blossoms.");
            Add(Item.Spruce,"Blue spruce",ObjectCategory.Gardening,72,"A layered evergreen with a copper trunk.");
            Add(Item.Fence,"Garden rail",ObjectCategory.Gardening,16,"A single length of painted timber fencing.");
            Add(Item.Hearth,"Ember hearth",ObjectCategory.Fireplaces,550,"A stone surround, split logs and a glowing fire.");
            Add(Item.Bath,"Rosewater tub",ObjectCategory.Plumbing,320,"A porcelain soaking tub with a copper tap.","bathtub",needs:new NeedStats{hygiene=9,comfort=5});
            Add(Item.Bed,"Patchwork bed",ObjectCategory.Seating,420,"A quilt, a pillow and a quiet place to sleep.","singleBed",1,2,needs:new NeedStats{energy=10,comfort=8});
            Add(Item.Fridge,"Mint icebox",ObjectCategory.Appliances,390,"Start breakfast here. Place a range nearby to cook.","fridge");
            Add(Item.Range,"Baker's range",ObjectCategory.Appliances,360,"A small oven with twin hotplates.","stove");
            Add(Item.Bin,"Lidded bin",ObjectCategory.Misc,38,"A tidy spot for used dishes.","trashBin");
            Add(Item.Stereo,"Valley radio",ObjectCategory.Electronics,155,"Turn it on and dance to the music.","stereo",needs:new NeedStats{fun=7});
            Add(Item.Toilet,"Pearl porcelain",ObjectCategory.Plumbing,120,"A simple ceramic fixture with a brass handle.","toilet",needs:new NeedStats{bladder=9,comfort=2});
            Add(Item.Mug,"Tea for one",ObjectCategory.Decoration,8,"A hand-thrown mug on a little saucer.",tabletop:true);
            Add(Item.AppleCrate,"Orchard crate",ObjectCategory.Misc,45,"Picked this morning at the orchard.");
            Add(Item.Lantern,"Path lantern",ObjectCategory.Lighting,56,"A warm light for the garden gate.");
            Add(Item.Passage,"Orchard doorway",ObjectCategory.Doors,115,"An open passage. Straddle a wall with two clear tiles. Rotate with comma or period.","door",1,2);
            Add(Item.Casement,"Sage casement",ObjectCategory.Windows,95,"A framed window. Straddle a wall with two clear tiles. Rotate with comma or period.","window",1,2);
            for(int i=0;i<Academy.Count;i++) {
                if(i==4 || i==5)continue;
                Add((Item)((int)Item.Cart+i),Academy.Stations[i],ObjectCategory.Misc,165+20*i,
                    i==2?"Practice speech to improve Charisma.":i==3?"A wooden training barre.":i==0?"A kitchen worktable.":"A clock-making workbench.",i==2?"mirror":i==3?"exercise":"decor");
            }
            Add(Item.Chess,"Chuck Matewell Chess Set",ObjectCategory.Misc,500,"Play chess to improve Logic and have fun. Add two opposite chairs to play together.","chess",needs:new NeedStats{fun=2});
            Add(Item.Easel,"\"Dimanche\" Folding Easel",ObjectCategory.Misc,250,"Paint to improve Creativity and have fun.","easel",needs:new NeedStats{fun=2});
            Add(Item.Planter,"Kitchen box",ObjectCategory.Gardening,85,"Sow berries, tomatoes or squash. Water, then eat or sell. Rain waters outdoor boxes.");
            Add(Item.Spring,"Song fountain",ObjectCategory.Gardening,198,"Rest and enjoy the trickling water to restore comfort and fun.");
            Add(Item.Roses,"Rose trellis",ObjectCategory.Gardening,56,"Climbing roses on a cedar frame. Brightens the garden or a room.");
            Add(Item.CanopyBed,"Willow bed",ObjectCategory.Seating,615,"A carved bed with a rose quilt. Sleep, nap or choose it as your own.","singleBed",1,2,needs:new NeedStats{energy=12,comfort=10});
            Add(Item.Shower,"Rainfall shower",ObjectCategory.Plumbing,460,"A copper rain head and a blue tiled wall. Keep the front clear.","shower",needs:new NeedStats{hygiene=13});
            Add(Item.Basin,"Swan basin",ObjectCategory.Plumbing,180,"Wash up or brush your teeth at the mirror.","briarBasin",needs:new NeedStats{hygiene=5});
            Add(Item.Wardrobe,"Painted wardrobe",ObjectCategory.Decoration,240,"Choose a new outfit or change into your favourite colours.","briarWardrobe");
            Add(Item.NightLight,"Moon lamp",ObjectCategory.Lighting,94,"A crescent night light on a drawer chest.");
            Add(Item.Aquarium,"Finchglass aquarium",ObjectCategory.Decoration,325,"Watch the fish for fun. Feed them daily for a bigger boost.","briarFish");
            foreach(var e in ClassicObjects.Items)Add(e.id,e.name,e.category,e.price,e.description,e.type,e.width,e.depth,needs:e.needs,placement:e.placement);
            foreach(var e in PonyObjects.Items)Add(e.id,e.name,e.category,e.price,e.description,e.type,e.width,e.depth,needs:e.needs,placement:e.placement);
            Add(Item.Board,"Mixing board",ObjectCategory.None,0,"Ingredients for pancakes.","board",tabletop:true);
            Add(Item.Breakfast,"Berry pancakes",ObjectCategory.None,0,"A warm stack of pancakes.","food",tabletop:true);
            Add(Item.Puddle,"Puddle",ObjectCategory.None,0,"A little spill.","puddle");
        }

        internal static void Furnish(PropertyData lot) {
            var floors = new List<FloorTileData>();
            var walls = new List<WallData>();
            var objects = new List<PropertyObjectData>();
            void Place(Item id,int x,int z,int direction=3) {
                var preset = FurniturePresets.Instance.GetFurniturePreset(Key(id));
                objects.Add(new PropertyObjectData(objects.Count+1,x,z,direction,preset.guid.ToString(),0,
                    preset.price,Array.Empty<DataPair>(),null,Array.Empty<string>(),Array.Empty<ChildObjectData>()));
            }
            void Floor(int x,int z,int palette) {
                floors.Add(new FloorTileData(x,z,Finishes.Id(palette).ToString()));
            }
            lot.name="Briar Cottage";
            lot.streetName="7 Orchard Lane";
            lot.householdData.householdName="Briar Cottage";
            lot.householdData.ponies[0].ponyName="Sorrel";
            lot.householdData.ponies[1].ponyName="Clover";
            lot.ponies[0].x=6; lot.ponies[0].y=7;
            lot.ponies[1].x=8; lot.ponies[1].y=6;

            for (int x=4;x<=10;x++)
                for (int z=4;z<=10;z++)
                    Floor(x,z,x>=6 && x<=8 && z>=6 && z<=8 ? 2 : x>=9 && z>=8 ? 3 : 1);
            for (int i=4;i<=10;i++) {
                string a = Finishes.Id(i==7 ? 17 : i==9 ? 15 : 11).ToString();
                string b = Finishes.Id(i==7 ? 19 : i==8 ? 18 : 12).ToString();
                walls.Add(new WallData(i,11,1,a,a));
                walls.Add(new WallData(11,i,2,b,b));
            }
            for (int j=0;j<4;j++) {
                Floor(6,j,4); Floor(7,j,4); Floor(j,6,4); Floor(j,7,4);
            }
            Place(Item.Books,4,10);
            Place(Item.Loveseat,7,10);
            Place(Item.EndTable,8,9);
            Place(Item.Lamp,8,10);
            Place(Item.Pot,3,1);
            Place(Item.Fridge,10,10,4);
            Place(Item.Range,10,9,4);
            Place(Item.Cupboard,10,8,4);
            Place(Item.Bin,10,7,4);
            Place(Item.Hearth,10,6,4);
            Place(Item.Passage,10,5,2);
            Place(Item.Stereo,10,4,4);
            Place(Item.OakTable,5,5);
            // Leave an approach on the inside, even with both exterior walls up.
            Place(Item.Chair,4,6,3);
            Place(Item.Chair,5,4,1);
            Place(Item.AppleCrate,3,2);
            Place(Item.Pot,8,4);
            for (int i=4;i<=10;i++) {
                if (i<6 || i>7) {
                    // Keep the corner and the west windows free.
                    if(i==4) Place(Item.Border,2,9);
                    else if(i==9 && TownHomes.IsNewAddress(lot.id)) Place(Item.Border,2,8);
                    else Place(i==5 ? Item.Lantern : Item.Border,3,i);
                    Place(i==8 ? Item.Lantern : Item.Border,i,3);
                }
                Place(Item.Fence,i,18);
                if(!TownHomes.IsNewAddress(lot.id) || i==4 || i==7) Place(Item.Fence,13,i,4);
            }
            Place(Item.BerryTree,1,14);
            Place(Item.BerryTree,12,3);
            Place(Item.BerryTree,7,19);
            Place(Item.Spruce,1,17);
            Place(Item.Spruce,12,12);
            Place(Item.Spruce,15,6);
            Place(Item.Spruce,1,8);
            Place(Item.Spruce,8,1);
            Place(Item.Border,2,10); Place(Item.Border,11,2); Place(Item.Border,12,4);
            // Rooms are stamped only into a new lot. Existing saves use their own floor plan.
            bool custom=TownHomes.IsNewAddress(lot.id);
            bool willow=lot.id==TownHomes.Willow;
            void Wall(int x,int z,int direction,int shade) {
                var paint=Finishes.Id(shade).ToString();
                walls.Add(new WallData(x,z,direction,paint,paint));
            }
            for(int x=4;x<=10;x++) {
                for(int z=11;z<=15;z++) Floor(x,z,x>=8?3:(x==5 || x==6) && z<=13?5:6);
                Wall(x,16,1,x>=8?12:x==6?18:willow?13:14);
            }
            for(int z=11;z<=15;z++) {
                Wall(4,z,2,13);
                Wall(8,z,2,14);
                Wall(11,z,2,z==14?19:12);
            }
            Place(Item.Passage,5,10,1);
            Place(Item.Passage,9,10,1);
            Place(Item.Casement,5,15,1);
            Place(Item.Casement,9,15,1);
            Place(Item.CanopyBed,4,15);
            Place(Item.Bed,7,15);
            Place(Item.NightLight,4,13);
            Place(Item.Wardrobe,7,12,4);
            Place(Item.Pot,4,11);
            Place(Item.Shower,8,15);
            Place(Item.Bath,10,15);
            Place(Item.Toilet,10,12,4);
            Place(Item.Basin,10,13,4);
            Place(Item.Border,11,15);
            Place(Item.Roses,12,15);
            Place(Item.Spruce,3,16);
            Place(Item.Aquarium,4,8,3);
            if(custom) {
                for(int i=4;i<=10;i++) {
                    Wall(i,4,1,willow?13:11);
                    Wall(4,i,2,willow?12:11);
                }
                Place(Item.Passage,6,3,1);
                Place(Item.Passage,3,7,2);
                Place(Item.Casement,7,3,1);
                Place(Item.Casement,3,4,2);
                Place(Item.Casement,3,9,2);
                Place(Item.Planter,9,1);
                Place(Item.Planter,10,1);
                Place(Item.Planter,11,1);
                Place(Item.Spring,13,9);
                Place(Item.Lantern,12,6);
                Place(Item.Lantern,14,9);
                Place(Item.Border,12,9);
                if(willow)Place(Item.Border,14,8);
                Place(Item.Roses,11,10);
                Place(Item.Roses,12,10);
                Place(Item.Roses,13,10);
                Place(willow?Item.Easel:Item.Chess,14,7);
                if(!willow){Place(Item.ClassicChair,14,6,1);Place(Item.ClassicChair,14,8,3);}
                Place(willow?Item.Mirror:Item.Workshop,14,5);
                for(int x=11;x<=14;x++) for(int z=5;z<=9;z++)
                    Floor(x,z,x==13 && z==7?2:4);
                lot.name=TownHomes.Address(lot.id);
                lot.streetName=willow?"9 Willow Bend":"11 Maple Rise";
                lot.householdData.householdName=lot.name;
            }
            lot.floorTileDatas=floors.ToArray();
            lot.wallDatas=walls.ToArray();
            lot.roofDatas=new[]{new RoofData(4,4,10,15,2,custom?(willow?0:1):2)};
            foreach(var tile in lot.terrainTileDatas) {
                if (tile.x>=1 && tile.x<=2 && tile.y>=3 && tile.y<=5 && tile.x+tile.y<7)
                    tile.type = tile.x==2 && tile.y==4 || tile.x==1 && tile.y==3 ? Landscape.Lilies : Landscape.Pool;
            }
            lot.propertyObjectDatas=objects.ToArray();
        }
    }
}
