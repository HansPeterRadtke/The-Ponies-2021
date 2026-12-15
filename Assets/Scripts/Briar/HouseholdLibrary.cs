using Path=System.IO.Path;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Model.Data;
using Model.Ponies;
using Model.Property;
using UnityEngine;

namespace Briar {
    [Serializable]
    public sealed class FamilyRecord {
        public int version=1;
        public string id;
        public HouseholdData household;
        public GamePonyData[] ponies;
        public bool deleted;
    }

    // Unplaced families are independent of property saves. Opening or canceling
    // either editor never creates a record. A move writes the complete property
    // once; existing resident UUIDs suppress the source record after that write.
    public sealed class HouseholdLibrary {
        public const int MaximumMembers=8, StartingFunds=20000;
        public const string ManeSixId="a3f6b9c15e8d4a47a0a8000000000006";
        private const int MaximumFileBytes=524288;
        private static readonly object MoveGate=new object();
        private readonly string saveRoot;
        public int ReadErrors { get; private set; }
        public string DirectoryPath => Path.Combine(saveRoot,"Families");
        public HouseholdLibrary(string saveDirectory=null) {
            saveRoot=Path.GetFullPath(saveDirectory??Path.Combine(Application.dataPath,"../SaveData"));
        }
        public string PathFor(string id) {
            if(!Guid.TryParseExact(id,"N",out _))throw new ArgumentException("Invalid family identifier.");
            return Path.Combine(DirectoryPath,"Family-"+id+".json");
        }
        public static FamilyRecord Copy(FamilyRecord family) =>
            JsonUtility.FromJson<FamilyRecord>(JsonUtility.ToJson(family));

        public static FamilyRecord ManeSix() {
            var family=new FamilyRecord {
                id=ManeSixId,
                household=new HouseholdData("Mane Six",StartingFunds,new PonyInfoData[6]),
                ponies=new GamePonyData[6]
            };
            var nature=new[]{4,2,1,4,3,1};
            for(int i=0;i<6;i++) {
                int appearance=i+1;
                string uuid="c6a9df31-49ab-4e42-9f60-"+appearance.ToString("D12",CultureInfo.InvariantCulture);
                family.household.ponies[i]=new PonyInfoData(uuid,OriginalPonies.Names[appearance],
                    (int)OriginalPonies.Race(appearance),(int)Gender.Female,(int)PonyAge.Adult);
                family.ponies[i]=new GamePonyData(uuid,0,0) {
                    homeLife=new LifeRecord {appearance=appearance,nature=nature[i],biography="",personality=new SimsPersonality()}
                };
            }
            return family;
        }
        public static bool ValidName(string name,int limit=32) =>
            !string.IsNullOrWhiteSpace(name)&&name.Trim().Length<=limit&&!name.Any(char.IsControl);
        public static string ValidationError(FamilyRecord family) {
            if(family==null||family.version!=1||!Guid.TryParseExact(family.id,"N",out _))
                return "This family record is not valid.";
            if(!ValidName(family.household?.householdName))return "Enter a family name.";
            var info=family.household.ponies;
            if(info==null||info.Length<1||info.Length>MaximumMembers||family.ponies==null||family.ponies.Length!=info.Length)
                return "A family needs one to eight ponies.";
            if(family.household.money<0)return "This family has invalid funds.";
            var ids=new HashSet<Guid>();
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var pony in info) {
                if(pony==null||!ValidName(pony.ponyName,32))return "Enter a name for every pony.";
                if(!names.Add(pony.ponyName.Trim()))return "Choose a different name for each pony.";
                if(!Guid.TryParse(pony.uuid,out var id)||id==Guid.Empty||!ids.Add(id))
                    return "Every pony needs its own identity.";
                if(pony.race<1||pony.race>3||pony.gender<1||pony.gender>2||pony.age<1||pony.age>2)
                    return "This pony has invalid character settings.";
                var matching=family.ponies.Where(p=>p!=null&&p.uuid==pony.uuid).ToArray();
                if(matching.Length>1)return "Every pony needs its own identity.";
                var data=matching.FirstOrDefault();
                if(data==null||data.needs==null)return "A pony's saved state is missing.";
                var personality=data.homeLife?.personality;
                if(personality!=null && personality.Version==1 && !personality.IsValid)
                    return "Keep each trait between 0 and 10 and use at most 25 points.";
                int appearance=data.homeLife?.appearance??0;
                if(!OriginalPonies.Compatible(appearance,(PonyRace)pony.race))
                    return "The selected character and pony kind do not match.";
            }
            if(family.ponies.Select(p=>p?.uuid).Distinct(StringComparer.Ordinal).Count()!=info.Length)
                return "Every pony needs its own identity.";
            return null;
        }
        public static void Validate(FamilyRecord family) {
            string error;
            try {error=ValidationError(family);}
            catch(InvalidOperationException) {error="Every pony needs its own identity.";}
            if(error!=null)throw new ArgumentException(error);
        }
        private FamilyRecord Read(string path) {
            var file=new FileInfo(path);
            if(file.Length==0||file.Length>MaximumFileBytes)throw new InvalidDataException("This family record is not valid.");
            var record=JsonUtility.FromJson<FamilyRecord>(File.ReadAllText(path));
            Validate(record);
            if(!string.Equals(Path.GetFileName(path),"Family-"+record.id+".json",StringComparison.Ordinal))
                throw new InvalidDataException("The family identifier does not match its saved record.");
            return record;
        }
        private HashSet<string> PlacedMembers(IEnumerable<PropertyData> loaded=null) {
            var ids=new HashSet<string>(StringComparer.Ordinal);
            var known=new HashSet<int>();
            void ReadHome(PropertyData home) {
                if(home==null)return;
                known.Add(home.id);
                // Willow and Maple are furnished templates until first saved.
                bool saved=File.Exists(Path.Combine(saveRoot,"Property","Property"+home.id));
                if(home.id!=0&&!saved)return;
                foreach(var pony in home.householdData?.ponies??Array.Empty<PonyInfoData>())
                    if(pony!=null&&!string.IsNullOrEmpty(pony.uuid))ids.Add(pony.uuid);
            }
            // A menu may stay open while a save changes. Use disk for every
            // saved home; only the unsaved starter family comes from its preview.
            foreach(var home in loaded??Enumerable.Empty<PropertyData>())
                if(home!=null&&home.id==0&&!File.Exists(Path.Combine(saveRoot,"Property","Property0")))ReadHome(home);
            string properties=Path.Combine(saveRoot,"Property");
            if(Directory.Exists(properties))foreach(var path in Directory.GetFiles(properties,"Property*")) {
                string name=Path.GetFileName(path);
                if(!int.TryParse(name.Substring("Property".Length),out int id)||id<0||known.Contains(id))continue;
                var home=JsonUtility.FromJson<PropertyData>(File.ReadAllText(path));
                if(home==null||home.id!=id||home.terrainTileDatas==null||home.terrainTileDatas.Length==0)
                    throw new InvalidDataException("A saved home could not be read.");
                ReadHome(home);
            }
            return ids;
        }
        public FamilyRecord[] ListAvailable(IEnumerable<PropertyData> loaded=null) {
            ReadErrors=0;
            var result=new List<FamilyRecord>();
            HashSet<string> placed;
            try {placed=PlacedMembers(loaded);}
            catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException) {
                ReadErrors++;
                // Do not offer a possibly already placed template when an
                // occupied-house inventory cannot be read safely.
                return Array.Empty<FamilyRecord>();
            }
            var paths=Directory.Exists(DirectoryPath)?Directory.GetFiles(DirectoryPath,"Family-*.json"):Array.Empty<string>();
            foreach(var path in paths.OrderBy(p=>p,StringComparer.Ordinal)) {
                try {
                    var family=Read(path);
                    if(!family.deleted&&!family.household.ponies.Any(p=>placed.Contains(p.uuid)))result.Add(family);
                } catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is InvalidOperationException) {
                    ReadErrors++;
                }
            }
            if(!File.Exists(PathFor(ManeSixId))) {
                var original=ManeSix();
                if(!original.household.ponies.Any(p=>placed.Contains(p.uuid)))result.Insert(0,original);
            }
            return result.OrderBy(f=>f.id==ManeSixId?0:1)
                .ThenBy(f=>f.household.householdName,StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
        public void Create(FamilyRecord family) {
            Validate(family);
            if(family.deleted)throw new ArgumentException("This family has been deleted.");
            Write(family,false);
        }
        public void Delete(FamilyRecord family) {
            lock(MoveGate) {
            Validate(family);
            if(PlacedMembers().Overlaps(family.household.ponies.Select(p=>p.uuid)))
                throw new InvalidOperationException("This family is already living in a home.");
            var current=File.Exists(PathFor(family.id))?Read(PathFor(family.id)):
                family.id==ManeSixId?ManeSix():throw new FileNotFoundException("This family could not be found.");
            if(current.deleted)throw new InvalidOperationException("This family has been deleted.");
            current.deleted=true;
            Write(current,true);
            }
        }
        private void Write(FamilyRecord family,bool replace) {
            string path=PathFor(family.id);
            Directory.CreateDirectory(DirectoryPath);
            string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false),4096,true))
                        writer.WriteLine(JsonUtility.ToJson(family));
                    stream.Flush(true);
                }
                if(replace&&File.Exists(path))File.Replace(temporary,path,path+".bak");
                else File.Move(temporary,path);
            } finally {if(File.Exists(temporary))File.Delete(temporary);}
        }
        public static bool CanMoveInto(PropertyData home,bool saved) =>
            home!=null&&home.id!=0&&home.id>=0&&(!saved||home.householdData==null);
        public static int AskingPrice(PropertyData home) {
            if(home==null)return 0;
            long price=(home.propertyObjectDatas??Array.Empty<PropertyObjectData>()).Sum(o=>(long)Mathf.Max(0,o.value));
            int wallPrice=CatalogItemProvider.GetCatalogItems(ObjectCategory.Wall).First().price;
            foreach(var floor in home.floorTileDatas??Array.Empty<FloorTileData>())
                if(Guid.TryParse(floor.floorGuid,out var id))price+=Mathf.Max(0,FloorPresets.Instance.GetFloorPreset(id)?.price??0);
            foreach(var wall in home.wallDatas??Array.Empty<WallData>()) {
                price+=Mathf.Max(0,wallPrice);
                foreach(var cover in new[]{wall.coverFrontUuid,wall.coverBackUuid})
                    if(Guid.TryParse(cover,out var id))price+=Mathf.Max(0,WallCoverPresets.Instance.GetWallCoverPreset(id)?.price??0);
            }
            var roofs=Landscape.Menu(ObjectCategory.Roofs);
            foreach(var roof in home.roofDatas??Array.Empty<RoofData>())
                if(roof.skin>=0&&roof.skin<roofs.Count)
                    price+=(long)roofs[roof.skin].price*(Math.Abs(roof.x2-roof.x1)+1)*(Math.Abs(roof.y2-roof.y1)+1);
            // These are the game's existing paid landscaping choices. Bare land
            // has no independent valuation in the saved-property schema.
            var terrain=Landscape.Menu(ObjectCategory.Terrain);
            var water=Landscape.Menu(ObjectCategory.Water);
            foreach(var tile in home.terrainTileDatas??Array.Empty<TerrainTileData>()) {
                if(tile.type>=Landscape.Soil&&tile.type<=Landscape.Clover)price+=terrain[tile.type-Landscape.Soil].price;
                else if(tile.type>=Landscape.Pool&&tile.type<=Landscape.Lilies)price+=water[tile.type-Landscape.Pool].price;
            }
            return (int)Math.Min(int.MaxValue,Math.Max(0,price));
        }
        public static PropertyData PrepareMove(FamilyRecord family,PropertyData target,bool saved) {
            Validate(family);
            if(family.deleted)throw new InvalidOperationException("This family has been deleted.");
            if(!CanMoveInto(target,saved))throw new InvalidOperationException("This home already has a family.");
            int price=AskingPrice(target);
            if(family.household.money<price)throw new InvalidOperationException("This family cannot afford this home.");
            var home=JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(target));
            var copy=Copy(family);
            var blocked=new HashSet<Vector2Int>();
            foreach(var obj in home.propertyObjectDatas??Array.Empty<PropertyObjectData>()) {
                if(!Guid.TryParse(obj.furnitureGuid,out var id))continue;
                var preset=FurniturePresets.Instance.GetFurniturePreset(id);
                if(preset==null) {blocked.Add(new Vector2Int(obj.x,obj.y));continue;}
                foreach(var tile in preset.GetOccupiedTiles(new Vector2Int(obj.x,obj.y),(ObjectRotation)obj.rotation))blocked.Add(tile);
            }
            var places=(home.terrainTileDatas??Array.Empty<TerrainTileData>())
                .Where(t=>t.height==0&&!Landscape.IsWater(t.type)&&!blocked.Contains(new Vector2Int(t.x,t.y)))
                .OrderBy(t=>Math.Abs(t.x-6)+Math.Abs(t.y-2)).ThenBy(t=>t.y).ThenBy(t=>t.x)
                .Take(copy.ponies.Length).ToArray();
            if(places.Length!=copy.ponies.Length)throw new InvalidOperationException("There is not enough clear ground for this family.");
            for(int i=0;i<copy.ponies.Length;i++) {
                // Pony.TilePosition rounds world coordinates, so stand on the
                // integer tile centers used by movement, rather than mesh edges.
                copy.ponies[i].x=places[i].x;copy.ponies[i].y=places[i].y;
                copy.ponies[i].actionQueue=Array.Empty<PonyActionData>();copy.ponies[i].hoofObject=null;
            }
            copy.household.money-=price;
            home.householdData=copy.household;home.ponies=copy.ponies;
            home.time=Assets.Scripts.Controllers.TimeController.StartingTime;
            return home;
        }
        public PropertyData MoveIn(FamilyRecord family,int id,PropertyLoader loader,int expectedPrice=-1) {
            lock(MoveGate) {
            Validate(family);
            var path=PathFor(family.id);
            var current=File.Exists(path)?Read(path):
                family.id==ManeSixId?ManeSix():throw new FileNotFoundException("This family could not be found.");
            if(current.deleted)throw new InvalidOperationException("This family has been deleted.");
            if(PlacedMembers().Overlaps(current.household.ponies.Select(p=>p.uuid)))
                throw new InvalidOperationException("This family is already living in a home.");
            bool saved=loader.PropertyExists(id);
            var target=loader.LoadOrCreateProperty(id);
            if(expectedPrice>=0&&AskingPrice(target)!=expectedPrice)
                throw new InvalidOperationException("This home's price changed. Choose it again.");
            var home=PrepareMove(current,target,saved);
            loader.StartHousehold(home);
            // The property now owns the residents and their money. The original
            // bin record is retained for recovery but filtered by those UUIDs.
            return home;
            }
        }
    }
}
