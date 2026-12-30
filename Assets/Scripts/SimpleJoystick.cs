using UnityEngine;
using UnityEngine.EventSystems;

namespace DuoProject
{
    /// <summary>
    /// Basic mobile joystick (PUBG/FreeFire style).
    /// Attach to joystick root/background UI object.
    /// </summary>
    public sealed class SimpleJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 1f;
        [SerializeField] private bool floating = false;

        public Vector2 Direction { get; private set; }
        public float Horizontal => Direction.x;
        public float Vertical => Direction.y;

        private Canvas _canvas;
        private Camera _uiCamera;
        private Vector2 _startPos;

        private void Awake()
        {
            if (background == null) background = transform as RectTransform;
            _canvas = GetComponentInParent<Canvas>();
            _uiCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (background != null) _startPos = background.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (background == null) return;

            if (floating)
            {
                RectTransform parent = background.parent as RectTransform;
                if (parent != null &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, _uiCamera, out Vector2 p))
                {
                    background.anchoredPosition = p;
                }
            }

            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null || handle == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, _uiCamera, out Vector2 local))
                return;

            Vector2 radius = background.sizeDelta * 0.5f;
            if (radius.x <= 0.001f || radius.y <= 0.001f)
            {
                Direction = Vector2.zero;
                handle.anchoredPosition = Vector2.zero;
                return;
            }

            Vector2 normalized = new Vector2(local.x / radius.x, local.y / radius.y);
            Direction = Vector2.ClampMagnitude(normalized, 1f);

            handle.anchoredPosition = new Vector2(
                Direction.x * radius.x * handleRange,
                Direction.y * radius.y * handleRange
            );
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Direction = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (floating && background != null) background.anchoredPosition = _startPos;
        }
    }
}

