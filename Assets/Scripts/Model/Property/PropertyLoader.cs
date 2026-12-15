using System;
using System.IO;
using Assets.Scripts.Controllers;
using Model.Data;
using UnityEngine;

namespace Model.Property {

public class PropertyLoader {
    const string propertyPrefix = "Property";
    private static string SaveDataPath = Application.dataPath + "/../SaveData/";
    private static string PropertyPath = SaveDataPath + "Property/";

    public PropertyLoader() {
        TryCreateDirectory(PropertyPath);
    }

    public bool PropertyExists(int id) {
        return File.Exists(PropertyPath + propertyPrefix + id);
    }

    public void SaveProperty(PropertyData propertyData) {
        SavePropertyData(propertyData);
    }

    public PropertyData LoadOrCreateProperty(int id) {
        if (PropertyExists(id))
            return LoadProperty(id);
        return CreateEmptyProperty(id, 64, 64);
    }

    private PropertyData CreateEmptyProperty(int id, int width, int height) {
        TerrainTileData[] terrainTileDatas = new TerrainTileData[width * height];
        FloorTileData[] floorTileDatas = new FloorTileData[0];
        WallData[] wallDatas = new WallData[0];
        RoofData[] roofDatas = new RoofData[0];
        PropertyObjectData[] propertyObjectDatas = new PropertyObjectData[0];

        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                terrainTileDatas[y * width + x] = new TerrainTileData(x, y, 0, 0);
            }
        }

        HouseholdData householdData = null;
        string[] ponyUuids = {Guid.NewGuid().ToString(), Guid.NewGuid().ToString()};
        long time = 0;
        if (id == 0 || Briar.TownHomes.IsNewAddress(id)) {
            PonyInfoData[] ponyInfos = {
                new PonyInfoData(ponyUuids[0], "Orange Butt", 2, 2, 1),
                new PonyInfoData(ponyUuids[1], "Gilheart", 3, 1, 1),
            };
            householdData = new HouseholdData("The Placeholders", 20000, ponyInfos);
            time = TimeController.StartingTime;
        }

        GamePonyData[] ponyDatas = {
            new GamePonyData(ponyUuids[0], 4, 6),
            new GamePonyData(ponyUuids[1], 4, 3)
        };
        
        var lot = new PropertyData(id, "untitled", "", "untitled street " + id, 0, time, terrainTileDatas, floorTileDatas,
            wallDatas, roofDatas, propertyObjectDatas, ponyDatas, householdData);
        if (id == 0 || Briar.TownHomes.IsNewAddress(id)) Briar.CottageKit.Furnish(lot);
        return lot;
    }

    public PropertyData LoadProperty(int id) {
        return LoadPropertyData(id);
    }

    // Creating residents is separate from buying a property. A saved vacant lot
    // keeps every building/object field; an occupied one may never be replaced.
    public void StartHousehold(PropertyData lot) {
        if(lot==null||lot.id<=0)throw new ArgumentException("Expected a complete household at an unoccupied address.");
        Briar.HouseholdLibrary.Validate(new Briar.FamilyRecord {
            id=Guid.NewGuid().ToString("N"),household=lot.householdData,ponies=lot.ponies
        });
        lock(typeof(PropertyLoader)) {
            bool exists=PropertyExists(lot.id);
            var current=exists?LoadProperty(lot.id):lot;
            if(exists&&current.householdData!=null)
                throw new InvalidOperationException("This home already has a family.");
            if(exists&&Briar.HouseholdLibrary.AskingPrice(current)!=Briar.HouseholdLibrary.AskingPrice(lot))
                throw new InvalidOperationException("This home's price changed. Choose it again.");
            current.householdData=lot.householdData;
            current.ponies=lot.ponies;
            current.time=lot.time;
            if(exists&&JsonUtility.ToJson(current)!=JsonUtility.ToJson(lot))
                throw new InvalidOperationException("This home changed. Choose it again.");
            WriteFile(PropertyPath+propertyPrefix+lot.id,JsonUtility.ToJson(current),exists);
        }
    }

    void SavePropertyData(PropertyData propertyData) {
        WriteFile(PropertyPath + propertyPrefix + propertyData.id, JsonUtility.ToJson(propertyData));
    }

    PropertyData LoadPropertyData(int id) {
        return JsonUtility.FromJson<PropertyData>(ReadFile(PropertyPath + propertyPrefix + id));
    }

    void WriteFile(string path, string data, bool allowReplace=true) {
        // A failed write must never remove the last playable household.
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false), 4096, true)) {
                    writer.WriteLine(data);
                }
                stream.Flush(true);
            }
            if (allowReplace && File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        } finally {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    string ReadFile(string path) {
        return File.ReadAllText(path);
    }

    void TryCreateDirectory(string path) {
        if (!Directory.Exists(path)) {
            Debug.Log("Created directory: " + path);
            Directory.CreateDirectory(path);
        }
    }
}

}
