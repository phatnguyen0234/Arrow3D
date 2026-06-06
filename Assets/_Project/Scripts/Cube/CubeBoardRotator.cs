using UnityEngine;

public class CubeBoardRotator : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 0.25f;
    [SerializeField] private float dragThreshold = 8f;

    private Vector2 mouseDownPosition;
    private Vector2 previousMousePosition;
    private bool isPointerDown;
    private bool isDragging;

    public bool IsDragging => isDragging;

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            isPointerDown = true;
            isDragging = false;
            mouseDownPosition = Input.mousePosition;
            previousMousePosition = mouseDownPosition;
        }

        if (isPointerDown && Input.GetMouseButton(0))
        {
            Vector2 currentMousePosition = Input.mousePosition;
            Vector2 totalDelta = currentMousePosition - mouseDownPosition;

            if (!isDragging && totalDelta.magnitude >= dragThreshold)
            {
                isDragging = true;
            }

            if (isDragging)
            {
                Vector2 frameDelta = currentMousePosition - previousMousePosition;
                Rotate(frameDelta);
            }

            previousMousePosition = currentMousePosition;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isPointerDown = false;
            isDragging = false;
        }
    }

    private void Rotate(Vector2 mouseDelta)
    {
        transform.Rotate(Vector3.up, mouseDelta.x * rotationSpeed, Space.World);
        transform.Rotate(Vector3.right, -mouseDelta.y * rotationSpeed, Space.World);
    }
}
