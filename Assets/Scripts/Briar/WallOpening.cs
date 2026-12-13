using System.Linq;
using Model.Property;
using UnityEngine;

namespace Briar {
    // The entire wall span is modelled on both sides. Keep the wall for room and route logic.
    // Preview and move markers temporarily parent the model outside the PropertyObject.
    public sealed class WallOpening : MonoBehaviour {
        private PropertyObject owner;
        private Wall span;
        private Renderer frame;
        private Collider hit;
        private Vector2Int tile;
        private ObjectRotation facing;

        private void Awake() {
            frame = GetComponentInChildren<MeshRenderer>();
            hit = GetComponentInChildren<BoxCollider>();
        }

        private void OnTransformParentChanged() {
            Release();
            owner = transform.parent ? transform.parent.GetComponent<PropertyObject>() : null;
        }

        private void LateUpdate() {
            if (!owner) return;
            if (!span || tile!=owner.TilePosition || facing!=owner.Rotation) {
                Release();
                tile=owner.TilePosition;
                facing=owner.Rotation;
                span=PropertyController.Property.GetWalls(owner.GetRequiredWallBorders()).FirstOrDefault();
            }
            if (!span) return;
            span.meshRenderer.enabled = span.Lowered;
            frame.enabled = hit.enabled = !span.Lowered;
        }

        private void OnDisable() { Release(); }

        private void Release() {
            if (span) span.meshRenderer.enabled=true;
            span=null;
            if (frame) frame.enabled=true;
            if (hit) hit.enabled=true;
        }
    }
}
