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
        if (Input.GetButtonDown("Fire2") && !HUDController.Instance.IsMouseOverGui()) {
            previousMouse = Input.mousePosition;
            Dragging = true;
        }

        if (!Input.GetButton("Fire2") || !Application.isFocused) {
            Dragging = false;
        }

        Vector3 camForward = LevelVector(camera.transform.forward);
        Vector3 camRight = LevelVector(camera.transform.right);
        float orthographicSize = camera.orthographicSize;
        Vector3 cameraPosition = holder.position;

        // Drag movement
        if (Dragging) {
            // Translate a screen-space delta once, independent of frame rate or window aspect.
            Vector3 pixels = Input.mousePosition - previousMouse;
            previousMouse = Input.mousePosition;
            cameraPosition -= (camForward * pixels.y + camRight * pixels.x) * (2 * orthographicSize / Screen.height);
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

        // Put camera within bounds
        Property property = PropertyController.Instance.property;
        holder.position = new Vector3(
            Mathf.Clamp(cameraPosition.x, 0f, property.TerrainWidth),
            cameraPosition.y,
            Mathf.Clamp(cameraPosition.z, Briar.Market.Present(property) ? -6f : 0f, property.TerrainHeight)
        );

        // Scrolling
        if (!HUDController.Instance.IsMouseOverGui() && Input.mouseScrollDelta.y != 0)
            Zoom(Input.mouseScrollDelta.y > 0 ? 1 : -1);
    }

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