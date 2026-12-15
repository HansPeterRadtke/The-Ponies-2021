using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using ThePoniesBehaviour.Extensions;
using UnityEngine;
using Util;

namespace ThePoniesBehaviour.Actions {

/// <summary>
/// Reusable action for picking up an item and throwing it in the trash can, sink, or dishwasher.
/// </summary>
public class CleanUpAction : ObjectAction {
    private const string TrashBin = "trashBin";
    
    private const string DataDestination = "destination";
    private const string DataAttempt = "attempt";

    private const int MaxAttempts = 3;
    
    // Keep fresh portions for hungry residents. Deliberate cleanup orders are still available.
    public override int AutonomyScore {
        get {
            if (target.users.Count > 0 || target.ParentSlot is HoofSlot) return 0;
            if (target.Type == "food" && target.data.GetFloat("foodLeft", 1f) > 0) return 0;
            return Mathf.Clamp(100 - Mathf.RoundToInt(pony.needs.Room * 150), 0, 42);
        }
    }

    public CleanUpAction(string identifier, Pony pony, PropertyObject target, string name = "Clean up") :
        base(identifier, pony, target, name) { }

    public override bool Tick() {
        if (pony.HoofSlot.SlotObject != target) {
            ActionResult walkResult = this.WalkNextTo(target.TilePosition, maxUsers: 1);
            if (walkResult == ActionResult.Busy)
                return false;
            if (walkResult == ActionResult.Failed)
                return true;
            pony.PickUp(target);
            return false;
        }

        if (canceled) {
            pony.DropHoofItem();
            return true;
        }

        PropertyObject destination = data.GetPropertyObjectOrNull(DataDestination);
        int attempt = data.GetInt(DataAttempt, 0);

        // Get a target object, if we have none.
        if (destination == null) {
            destination = FindBin();
            if (destination == null || attempt >= MaxAttempts) {
                pony.DropHoofItem();
                return true;
            }
            data.Put(DataDestination,destination);
            data.Put("washTicks",0);
            data.Put(DataAttempt, ++attempt);
        }

        ActionResult result = this.WalkToClosest(Approach(destination).ToArray());
        if (result == ActionResult.Busy)
            return false;
        if (result == ActionResult.Failed) {
            // A newly blocked approach can invalidate an already-reserved sink.
            destination.users.Remove(pony);
            data.Put(DataDestination, null);
            return false;
        }

        if (destination.users.Count > 0 && !destination.users.Contains(pony)) {
            data.Put(DataDestination, null);
            return false;
        }
        destination.users.Add(pony);
        if (destination.Type == "sink" || destination.Type == "briarBasin") {
            int washing = data.GetInt("washTicks", 0) + 1;
            data.Put("washTicks", washing);
            if (washing < 5) return false;
        }
        destination.users.Remove(pony);
        target.ClearParent();
        PropertyController.Property.RemovePropertyObject(target);
        return true;
    }

    protected override void OnFinish() {
        PropertyObject destination = data.GetPropertyObjectOrNull(DataDestination);
        if (destination) destination.users.Remove(pony);
        if (target) target.users.Remove(pony);
    }

    private static IEnumerable<Vector2Int> Approach(PropertyObject item) {
        PropertyObject support=item.ParentSlot is SurfaceSlot slot && slot.SlotOwner ? slot.SlotOwner : item;
        var lot=PropertyController.Property;
        var occupied=support.GetOccupiedTiles().ToArray();
        foreach(var tile in occupied) {
            var next=tile.GetNeighbourTile(support.Rotation);
            if(!occupied.Contains(next) && lot.CanPassBorder(tile,next))yield return next;
        }
    }
    [CanBeNull]
    private PropertyObject FindBin() {
        Property property = PropertyController.Property;
        return pony.GetClosestObjectWhere(
            obj => (obj.Type == TrashBin || obj.Type == "sink" || obj.Type == "briarBasin") && obj.users.Count == 0,
            obj => Approach(obj).ToArray());
    }
}

}
