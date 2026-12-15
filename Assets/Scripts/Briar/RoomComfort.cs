using Model.Property;
using Model.Ponies;
using UnityEngine;

namespace Briar {
    public static class RoomComfort {
        // Only count objects in the same room and within a few steps.
        public static float At(Pony pony) {
            var lot=PropertyController.Property;
            var here=pony.TilePosition;
            var room=lot.GetRoom(here);
            float score=lot.GetFloorTile(here.x,here.y) ? .49f : .41f;
            float gardens=0,decor=0,light=0,mess=0;
            foreach(var obj in lot.propertyObjects.Values) {
                if(!obj || obj.ParentSlot is HoofSlot) continue;
                var tile=obj.TilePosition;
                int distance=(tile-here).sqrMagnitude;
                if(distance>25 || lot.GetRoom(tile)!=room) continue;
                float weight=1f-distance/32f;
                if(obj.Type=="puddle") mess+=.28f*weight;
                else if(obj.preset.needStats.room>0) decor+=.028f*obj.preset.needStats.room*weight;
                else if(obj.preset.category==ObjectCategory.Gardening) gardens+=.044f*weight;
                else if(obj.preset.category==ObjectCategory.Decoration) decor+=.085f*weight;
                else if(obj.preset.category==ObjectCategory.Lighting || obj.preset.category==ObjectCategory.Fireplaces)
                    light+=.103f*weight;
            }
            return Mathf.Clamp01(score+Mathf.Min(.13f,gardens)+Mathf.Min(.18f,decor)+Mathf.Min(.14f,light)-mess);
        }
    }
}
