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
    }

    public void Update() {
        var selected=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        if (selected && selected.TryGetComponent<UnityEngine.UI.InputField>(out var input) && input.isFocused) {
            Dragging=false;
            return;
        }
        bool control=Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        int turn=Shortcut(control,Input.GetKeyDown(KeyCode.LeftArrow),Input.GetKeyDown(KeyCode.RightArrow));
        if(turn!=0) HUDController.Instance.Rotate(turn>0);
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
            control ? 0f : Input.GetAxisRaw("Horizontal"),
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
        Zoom(direction);
        MoveWithinLot(holder.position + (before - Ground(camera, pixel)));
    }

    // The sign matches the existing left and right buttons in the live controls.
    public static int Shortcut(bool control,bool leftPressed,bool rightPressed) =>
        !control || leftPressed==rightPressed ? 0 : leftPressed ? -1 : 1;

    public void Rotate(bool counterClockwise) {
        holder.Rotate(0, counterClockwise ? -90 : 90, 0);
        WallVisibilityController.Instance.UpdateWallVisibility();
    }

    public void Zoom(int zoomDir) {
        float zoom = 1;
        if (zoomDir > 0)
            zoom = .8f;
        if (zoomDir < 0)
            zoom = 1.25f;

        camera.orthographicSize *= zoom;
        camera.orthographicSize = Mathf.Clamp(camera.orthographicSize, minSize, maxSize);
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
