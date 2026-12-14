using Assets.Scripts.Util;
using Model.Property;
using UnityEngine;

namespace Controllers.Playmode {

public class CameraController : SingletonMonoBehaviour<CameraController> {
    private const float KeyboardMoveSpeed = 4f;

    public Transform holder;
    public RectTransform dragOriginIcon;
    public float minSize = 1, maxSize = 32;

    private Vector3 previousMouse;
    private bool _dragging;
    private Camera camera;
    private float standardZoom;
    private const float ZoomEpsilon = .0001f;
    private float NearZoom => Mathf.Clamp(standardZoom * .5f, minSize, maxSize);
    private float MiddleZoom => Mathf.Clamp(standardZoom, minSize, maxSize);
    private float FarZoom => Mathf.Clamp(standardZoom * 2f, minSize, maxSize);
    public bool CanZoomIn => camera && camera.orthographicSize > NearZoom + ZoomEpsilon;
    public bool CanZoomOut => camera && camera.orthographicSize < FarZoom - ZoomEpsilon;

    private bool Dragging {
        get { return _dragging; }
        set {
            _dragging = value; 
            dragOriginIcon.gameObject.SetActive(false);
        }
    }

    public CameraRotation CameraRotation => (CameraRotation) (Mathf.FloorToInt((holder.eulerAngles.y + 45f) / 90f % 4f) * 90);

    private void Start() {
        camera = Camera.main;
        var lot = PropertyController.Property;
        if (lot != null && (Briar.TownHomes.IsNewAddress(lot.id) || (lot.id==0 && lot.GetFloorTile(9,12)))) {
            holder.position = new Vector3(8.7f, holder.position.y, 10.1f);
            camera.orthographicSize = Mathf.Max(7.21f,11.38f/camera.aspect);
        } else if (lot != null && lot.id == 0 && lot.streetName == "7 Orchard Lane") {
            holder.position = new Vector3(8, holder.position.y, 8);
            camera.orthographicSize = 5.85f;
        }
        // Keep the existing lot framing as the middle stop. Factor-two spacing
        // is this renderer's choice; no original game camera units are assumed.
        standardZoom = camera.orthographicSize;
    }

    public void Update() {
        var selected=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        if (selected && selected.TryGetComponent<UnityEngine.UI.InputField>(out var input) && input.isFocused) {
            Dragging=false;
            return;
        }
        // Fire2 also maps to Ctrl in some input configurations.
        if (Input.GetMouseButtonDown(1) && !HUDController.Instance.IsMouseOverGui()) {
            previousMouse = Input.mousePosition;
            Dragging = true;
        }

        if (!Input.GetMouseButton(1) || !Application.isFocused) {
            Dragging = false;
        }

        Vector3 camForward = LevelVector(camera.transform.forward);
        Vector3 camRight = LevelVector(camera.transform.right);
        float orthographicSize = camera.orthographicSize;
        Vector3 cameraPosition = holder.position;

        if (Dragging) {
            cameraPosition += GroundDelta(camera, previousMouse, Input.mousePosition);
            previousMouse = Input.mousePosition;
        }

        // Keyboard movement
        Vector3 keyboardMovement = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        if (Mathf.Abs(keyboardMovement.x) > 0.1f && Mathf.Abs(keyboardMovement.y) > 0.1f) {
            // sqrt(1² + 1²) = 1.4142
            keyboardMovement /= 1.4142f;
        }

        keyboardMovement *= Time.unscaledDeltaTime * KeyboardMoveSpeed;

        cameraPosition += keyboardMovement.y * orthographicSize * camForward +
                          keyboardMovement.x * orthographicSize * camRight;

        MoveWithinLot(cameraPosition);
        if (!HUDController.Instance.IsMouseOverGui() && Input.mouseScrollDelta.y != 0)
            ZoomAt(Input.mouseScrollDelta.y > 0 ? 1 : -1, Input.mousePosition);
    }

    // The projected height of a tile changes with pitch. Intersect both pointer
    // rays with the lot so the point grabbed stays under the cursor on both axes.
    private static Vector3 Ground(Camera view, Vector2 pixel) {
        Ray ray = view.ScreenPointToRay(pixel);
        if (Mathf.Abs(ray.direction.y) < .0001f) return Vector3.zero;
        var point = ray.GetPoint(-ray.origin.y / ray.direction.y);
        point.y = 0;
        return point;
    }

    public static Vector3 GroundDelta(Camera view, Vector2 previous, Vector2 current) {
        return Ground(view, previous) - Ground(view, current);
    }

    private void MoveWithinLot(Vector3 position) {
        Property lot = PropertyController.Property;
        holder.position = new Vector3(
            Mathf.Clamp(position.x, 0f, lot.TerrainWidth), position.y,
            Mathf.Clamp(position.z, Briar.Market.Present(lot) ? -6f : 0f, lot.TerrainHeight)
        );
    }

    // The mouse wheel zooms about the pointer. The HUD buttons zoom about the view centre.
    public void ZoomAt(int direction, Vector2 pixel) {
        var before = Ground(camera, pixel);
        // Preserve the established wheel increments and pointer anchoring.
        float factor = direction > 0 ? .8f : direction < 0 ? 1.25f : 1f;
        camera.orthographicSize = Mathf.Clamp(camera.orthographicSize * factor, minSize, maxSize);
        MoveWithinLot(holder.position + (before - Ground(camera, pixel)));
    }

    public void Rotate(bool counterClockwise) {
        holder.Rotate(0, counterClockwise ? -90 : 90, 0);
        WallVisibilityController.Instance.UpdateWallVisibility();
    }

    // Original +/- controls have three stops. Read the actual current size
    // because wheel zoom and temporary Market/Routine framing may change it.
    public void Zoom(int zoomDir) {
        if (!camera || zoomDir == 0) return;
        float size = camera.orthographicSize;
        if (zoomDir > 0) {
            if (size > FarZoom + ZoomEpsilon) camera.orthographicSize = FarZoom;
            else if (size > MiddleZoom + ZoomEpsilon) camera.orthographicSize = MiddleZoom;
            else if (size > NearZoom + ZoomEpsilon) camera.orthographicSize = NearZoom;
        } else {
            if (size < NearZoom - ZoomEpsilon) camera.orthographicSize = NearZoom;
            else if (size < MiddleZoom - ZoomEpsilon) camera.orthographicSize = MiddleZoom;
            else if (size < FarZoom - ZoomEpsilon) camera.orthographicSize = FarZoom;
        }
    }

    private Vector3 LevelVector(Vector3 v) {
        return Vector3.ProjectOnPlane(v, Vector3.up).normalized;
    }
}

public enum CameraRotation {
    North = 0,
    East = 90,
    South = 180,
    West = 270
}

}
