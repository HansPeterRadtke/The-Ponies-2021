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
            Board=81, Breakfast=82, Puddle=83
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
                int width=1, int depth=1, bool tabletop=false, NeedStats needs=null) {
                Guid key = Key(id);
                if (stock.ContainsKey(key)) return;
                var tiles = new Vector2Int[width*depth];
                for (int i=0;i<tiles.Length;i++) tiles[i] = new Vector2Int(i%width,i/width);
                bool opening = id==Item.Passage || id==Item.Casement;
                var spec = new JsonFurniture {
                    uuid=key.ToString(), name=name, category=category, price=price, description=description,
                    tags=new[]{new JsonFurniture.TagJson {name="type", value=tag}},
                    pickupable=true, sellable=true, occupiedTiles=tiles,
                    placementType=opening ? PlacementType.ThroughWall :
                        tabletop ? PlacementType.GroundOrSurface : PlacementType.Ground,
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
                    if (opening) model.AddComponent<WallOpening>();
                    if (id==Item.Planter) model.AddComponent<KitchenGarden.Display>();
                    if (id==Item.BerryTree) OrchardTree.Plant(model.transform);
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
            Add(Item.Books,"Library ladder",ObjectCategory.Decoration,185,"Read for fun, study any course or rehearse a speech.");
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
            Add(Item.Passage,"Orchard doorway",ObjectCategory.Doors,115,"An open passage. Straddle a wall with two clear tiles. Rotate with Q or E.","door",1,2);
            Add(Item.Casement,"Sage casement",ObjectCategory.Windows,95,"A framed window. Straddle a wall with two clear tiles. Rotate with Q or E.","window",1,2);
            for(int i=0;i<Academy.Count;i++) {
                Add((Item)((int)Item.Cart+i),Academy.Stations[i],ObjectCategory.Misc,165+20*i,
                    Academy.Activities[i]+". Earn one extra "+Academy.Titles[i]+" XP per practice minute.");
            }
            Add(Item.Planter,"Kitchen box",ObjectCategory.Gardening,85,"Sow berries, tomatoes or squash. Water, then eat or sell. Rain waters outdoor boxes.");
            Add(Item.Spring,"Song fountain",ObjectCategory.Gardening,198,"Rest and enjoy the trickling water to restore comfort and fun.");
            Add(Item.Roses,"Rose trellis",ObjectCategory.Gardening,56,"Climbing roses on a cedar frame. Brightens the garden or a room.");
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
            Place(Item.Loveseat,6,10);
            Place(Item.EndTable,7,10);
            Place(Item.Lamp,8,10);
            Place(Item.Pot,4,9);
            Place(Item.Fridge,10,10,4);
            Place(Item.Range,10,9,4);
            Place(Item.Cupboard,10,8,4);
            Place(Item.Bin,10,7,4);
            Place(Item.Hearth,10,6,4);
            Place(Item.Passage,10,5,2);
            Place(Item.Stereo,10,4,4);
            Place(Item.OakTable,5,5);
            Place(Item.Chair,4,4,1);
            Place(Item.Chair,5,4,1);
            Place(Item.AppleCrate,4,8);
            Place(Item.Pot,8,4);
            for (int i=4;i<=10;i++) {
                if (i<6 || i>7) {
                    // The end chair needs a clear approach from (3,4).
                    if(i==4) Place(Item.Border,2,9);
                    else Place(i==5 ? Item.Lantern : Item.Border,3,i);
                    Place(i==8 ? Item.Lantern : Item.Border,i,3);
                }
                Place(Item.Fence,i,13);
                Place(Item.Fence,13,i,4);
            }
            Place(Item.BerryTree,2,11);
            Place(Item.BerryTree,12,3);
            Place(Item.BerryTree,7,14);
            Place(Item.Spruce,3,13);
            Place(Item.Spruce,12,12);
            Place(Item.Spruce,14,6);
            Place(Item.Spruce,1,8);
            Place(Item.Spruce,9,1);
            Place(Item.Border,2,10); Place(Item.Border,11,2); Place(Item.Border,12,4);
            lot.floorTileDatas=floors.ToArray();
            lot.wallDatas=walls.ToArray();
            lot.roofDatas=new[]{new RoofData(4,4,10,10,2,2)};
            foreach(var tile in lot.terrainTileDatas) {
                if (tile.x>=1 && tile.x<=2 && tile.y>=3 && tile.y<=5 && tile.x+tile.y<7)
                    tile.type = tile.x==2 && tile.y==4 || tile.x==1 && tile.y==3 ? Landscape.Lilies : Landscape.Pool;
            }
            lot.propertyObjectDatas=objects.ToArray();
        }
    }
}
