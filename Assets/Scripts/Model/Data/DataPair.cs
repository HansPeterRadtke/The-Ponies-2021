using System;
using System.Globalization;
using System.Linq;
using Model.Ponies;
using Model.Property;
using UnityEngine;

namespace Model.Data {

[Serializable]
public class DataPair {
    public string key;
    public string valueType;
    public string value;

    private DataPair(string key, string valueType, string value) {
        this.key = key;
        this.valueType = valueType;
        this.value = value;
    }

    /// <summary>
    /// Check whether the type of an object is supported.
    /// Note that null values are always considered supported, even if their actual type is not.
    /// </summary>
    public static bool IsTypeSupported(object value) {
        return value is string || value is int || value is float || value is bool || value == null ||
               value is PropertyObject || value is Pony || value is Vector2Int;
    }

    public static DataPair FromValues(string key, object valueValue) {
        return new DataPair(
            key,
            GetValueType(valueValue),
            GetValueValue(valueValue)
        );
    }

    private static string GetValueType(object value) {
        switch (value) {
            case string v:
                return "string";
            case int v:
                return "int";
            case float v:
                return "float";
            case bool v:
                return "bool";
            case null:
                return "null";
            case PropertyObject v:
                return "propertyObject";
            case Pony v:
                return "pony";
            case Vector2Int v:
                return "tilePosition";
            default:
                throw new ArgumentOutOfRangeException(value.GetType().ToString());
        }
    }
    
    private static string GetValueValue(object value) {
        switch (value) {
            case String v:
                return v;
            case int v:
                return v.ToString(CultureInfo.InvariantCulture);
            case float v:
                return v.ToString(CultureInfo.InvariantCulture);
            case bool v:
                return v.ToString();
            case null:
                return "null";
            case PropertyObject propertyObject:
                return propertyObject.id.ToString(CultureInfo.InvariantCulture);
            case Pony pony:
                return pony.uuid.ToString();
            case Vector2Int v:
                return v.x.ToString(CultureInfo.InvariantCulture) + "," + v.y.ToString(CultureInfo.InvariantCulture);
            default:
                throw new ArgumentOutOfRangeException(value.GetType().ToString());
        }
    }
    
    public object GetValue(Property.Property property) => GetValue(valueType, value, property);

    private object GetValue(string type, string value, Property.Property property) {
        switch (type) {
            case "string":
                return value;
            case "int":
                return int.Parse(value, CultureInfo.InvariantCulture);
            case "float":
                // The writer uses invariant decimals. A locale that treats "." as a
                // grouping separator used to turn 0.7999998 portions into 7999998.
                return float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
            case "bool":
                return bool.Parse(value);
            case "null":
                return null;
            case "propertyObject":
                return property.GetPropertyObject(int.Parse(value, CultureInfo.InvariantCulture));
            case "pony":
                return property.GetPony(new Guid(value));
            case "tilePosition":
                string[] split = value.Split(',');
                return new Vector2Int(int.Parse(split[0], CultureInfo.InvariantCulture), int.Parse(split[1], CultureInfo.InvariantCulture));
            default:
                throw new ArgumentOutOfRangeException(type);
        }
    }
}

}