using System.Linq;
using Model.Property;
using UnityEngine;

namespace Briar {
    // The entire wall span is modelled on both sides. Keep the wall for room and route logic.
    // Preview and move markers temporarily parent the model outside the PropertyObject.
    public sealed class WallOpening : MonoBehaviour {
        private PropertyObject owner;
        private Wall span;
        private Renderer frame, loweredFrame;
        private BoxCollider hit;
        private Vector3 fullCenter, fullSize, lowCenter, lowSize;
        private bool lowered;
        private Vector2Int tile;
        private ObjectRotation facing;

        private void Awake() {
            frame = GetComponentInChildren<MeshRenderer>();
            hit = GetComponentInChildren<BoxCollider>();
            if (hit) {
                fullCenter = hit.center;
                fullSize = hit.size;
            }
        }

        internal void Prepare(Transform lower) {
            loweredFrame = lower.GetComponent<MeshRenderer>();
            loweredFrame.enabled = false;
            var bounds = lower.GetComponent<MeshFilter>().sharedMesh.bounds;
            lowCenter = new Vector3(fullCenter.x,bounds.center.y,fullCenter.z);
            lowSize = new Vector3(fullSize.x,bounds.size.y,fullSize.z);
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
            // Both representations include the wall edges; the plain wall would fill the doorway.
            span.meshRenderer.enabled = false;
            // The first game's doors stay standing when adjacent walls are cut down.
            // Windows keep their cutaway; the door's real portal and selection bounds stay whole.
            SetLowered(span.Lowered && owner.preset.category!=ObjectCategory.Doors);
        }

        private void SetLowered(bool value, bool force=false) {
            if (!force && lowered==value) return;
            lowered=value;
            if (frame) frame.enabled=!value || !loweredFrame;
            if (loweredFrame) loweredFrame.enabled=value;
            if (hit) {
                hit.enabled=true;
                hit.center=value && loweredFrame ? lowCenter : fullCenter;
                hit.size=value && loweredFrame ? lowSize : fullSize;
            }
        }

        private void OnDisable() { Release(); }

        private void Release() {
            if (span) span.meshRenderer.enabled=true;
            span=null;
            SetLowered(false,true);
        }
    }
}
