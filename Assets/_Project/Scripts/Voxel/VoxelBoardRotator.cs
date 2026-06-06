using UnityEngine;

public class VoxelBoardRotator : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float rotationSpeed = 0.25f;
    [SerializeField] private float dragThreshold = 8f;
    [SerializeField] private float scrollZoomSpeed = 2.5f;
    [SerializeField] private float minOrthographicSize = 2f;
    [SerializeField] private float maxOrthographicSize = 12f;
    [SerializeField] private float minPerspectiveDistance = 2.5f;
    [SerializeField] private float maxPerspectiveDistance = 15f;
    [SerializeField] private bool invertHorizontal = true;
    [SerializeField] private bool invertVertical;
    [SerializeField] private bool requirePointerOverTarget;
    [SerializeField] private LayerMask pointerRaycastMask = ~0;

    private Vector2 pointerDownPosition;
    private Vector2 previousPointerPosition;
    private bool isPointerDown;
    private bool isDragging;
    private bool canRotateThisDrag;

    public bool IsDragging => isDragging;

    private void Update()
    {
        HandleScrollZoom();

        if (Input.GetMouseButtonDown(0))
        {
            BeginPointer(Input.mousePosition);
        }

        if (isPointerDown && Input.GetMouseButton(0))
        {
            MovePointer(Input.mousePosition);
        }

        if (Input.GetMouseButtonUp(0))
        {
            EndPointer(Input.mousePosition);
        }
    }

    private void BeginPointer(Vector2 screenPosition)
    {
        isPointerDown = true;
        isDragging = false;
        canRotateThisDrag = !requirePointerOverTarget || IsPointerOverTarget(screenPosition);
        pointerDownPosition = screenPosition;
        previousPointerPosition = screenPosition;
    }

    private void MovePointer(Vector2 screenPosition)
    {
        Vector2 totalDelta = screenPosition - pointerDownPosition;
        if (!isDragging && totalDelta.magnitude >= dragThreshold)
        {
            isDragging = true;
        }

        if (isDragging && canRotateThisDrag)
        {
            Vector2 frameDelta = screenPosition - previousPointerPosition;
            Rotate(frameDelta);
        }

        previousPointerPosition = screenPosition;
    }

    private void EndPointer(Vector2 screenPosition)
    {
        bool shouldHandleClick = isPointerDown && !isDragging;

        isPointerDown = false;
        isDragging = false;
        canRotateThisDrag = false;

        if (shouldHandleClick)
        {
            TryClickArrow(screenPosition);
        }
    }

    private void Rotate(Vector2 pointerDelta)
    {
        Camera activeCamera = targetCamera != null ? targetCamera : Camera.main;
        Vector3 verticalAxis = activeCamera != null ? activeCamera.transform.right : Vector3.right;

        float horizontalSign = invertHorizontal ? -1f : 1f;
        float verticalSign = invertVertical ? -1f : 1f;

        transform.Rotate(Vector3.up, pointerDelta.x * rotationSpeed * horizontalSign, Space.World);
        transform.Rotate(verticalAxis, pointerDelta.y * rotationSpeed * verticalSign, Space.World);
    }

    private bool IsPointerOverTarget(Vector2 screenPosition)
    {
        Camera activeCamera = targetCamera != null ? targetCamera : Camera.main;
        if (activeCamera == null)
        {
            return true;
        }

        Ray ray = activeCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, float.MaxValue, pointerRaycastMask))
        {
            return false;
        }

        return hit.transform == transform || hit.transform.IsChildOf(transform);
    }

    private void TryClickArrow(Vector2 screenPosition)
    {
        Camera activeCamera = targetCamera != null ? targetCamera : Camera.main;
        if (activeCamera == null)
        {
            return;
        }

        Ray ray = activeCamera.ScreenPointToRay(screenPosition);
        VoxelArrowMovement.TryStartClosestArrowFromRay(ray);
    }

    private void HandleScrollZoom()
    {
        float scrollDelta = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scrollDelta) <= Mathf.Epsilon)
        {
            return;
        }

        Camera activeCamera = targetCamera != null ? targetCamera : Camera.main;
        if (activeCamera == null)
        {
            return;
        }

        if (activeCamera.orthographic)
        {
            float nextSize = activeCamera.orthographicSize - scrollDelta * scrollZoomSpeed;
            activeCamera.orthographicSize = Mathf.Clamp(nextSize, minOrthographicSize, maxOrthographicSize);
            return;
        }

        Vector3 localPosition = activeCamera.transform.localPosition;
        float currentDistance = localPosition.z;
        float direction = currentDistance >= 0f ? 1f : -1f;
        float absDistance = Mathf.Abs(currentDistance);
        float nextDistance = Mathf.Clamp(absDistance - scrollDelta * scrollZoomSpeed, minPerspectiveDistance, maxPerspectiveDistance);
        localPosition.z = nextDistance * direction;
        activeCamera.transform.localPosition = localPosition;
    }
}
