using UnityEngine;
using UnityEngine.EventSystems;

public class JetHorizontalMover : MonoBehaviour
{
    [Header("UI Player")]
    [SerializeField] private RectTransform playerRect;

    [Header("Control Area")]
    [SerializeField] private RectTransform controlArea;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float horizontalPadding = 50f;

    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    private RectTransform canvasRect;

    private bool isDragging = false;

    private float minX;
    private float maxX;

    private float lastPointerX;
    private int activeFingerId = -1;
    private void Start()
    {
        if (playerRect == null)
            playerRect = GetComponent<RectTransform>();

        canvasRect = GetComponentInParent<Canvas>().GetComponent<RectTransform>();

        if (targetCamera == null)
            targetCamera = Camera.main;

        CalculateBounds();
    }

    private void Update()
    {
        HandlePCKeyboard();
        HandleMouse();
        HandleTouch();
    }

    // ---------------- KEYBOARD ----------------
    private void HandlePCKeyboard()
    {
        float input = Input.GetAxis("Horizontal");

        if (Mathf.Abs(input) > 0.01f)
        {
            Vector2 pos = playerRect.anchoredPosition;
            pos.x += input * moveSpeed * 500f * Time.deltaTime;
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            playerRect.anchoredPosition = pos;
        }
    }

    // ---------------- MOUSE ----------------
    private void HandleMouse()
    {
        // 🚫 Ignore UI clicks (VERY IMPORTANT)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (Input.GetMouseButtonDown(0))
        {
            if (!IsInsideControlArea(Input.mousePosition))
                return;

            isDragging = true;
            lastPointerX = Input.mousePosition.x;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            float currentX = Input.mousePosition.x;
            float deltaX = currentX - lastPointerX;

            MovePlayer(deltaX);

            lastPointerX = currentX;
        }
    }
    // ---------------- TOUCH ----------------
    private void HandleTouch()
    {
        if (Input.touchCount == 0)
        {
            isDragging = false;
            activeFingerId = -1;
            return;
        }

        foreach (Touch touch in Input.touches)
        {
            // Ignore UI touches (like shoot button)
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                continue;

            // Start drag
            if (touch.phase == TouchPhase.Began)
            {
                if (!IsInsideControlArea(touch.position))
                    continue;

                isDragging = true;
                activeFingerId = touch.fingerId;
                lastPointerX = touch.position.x;
            }

            // Only follow SAME finger
            if (isDragging && touch.fingerId == activeFingerId)
            {
                if (touch.phase == TouchPhase.Moved)
                {
                    float currentX = touch.position.x;
                    float deltaX = currentX - lastPointerX;

                    MovePlayer(deltaX);

                    lastPointerX = currentX;
                }

                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    isDragging = false;
                    activeFingerId = -1;
                }
            }
        }
    }

    // ---------------- MOVE PLAYER ----------------
    private void MovePlayer(float deltaX)
    {
        Vector2 pos = playerRect.anchoredPosition;

        pos.x += deltaX * moveSpeed * Time.deltaTime;

        pos.x = Mathf.Clamp(pos.x, minX, maxX);

        playerRect.anchoredPosition = pos;
    }

    // ---------------- CONTROL AREA CHECK ----------------
    private bool IsInsideControlArea(Vector2 screenPos)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            controlArea,
            screenPos,
            targetCamera
        );
    }

    // ---------------- BOUNDS ----------------
    private void CalculateBounds()
    {
        float width = canvasRect.rect.width;

        minX = -width / 2 + horizontalPadding;
        maxX = width / 2 - horizontalPadding;
    }
}