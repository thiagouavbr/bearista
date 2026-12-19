using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Lightweight on-screen virtual joystick for mobile touch movement.
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform handle;
    [SerializeField] private float handleRange = 1f;

    public Vector2 Direction { get; private set; }

    private void Start()
    {
        if (background == null)
        {
            background = GetComponent<RectTransform>();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (background == null || handle == null)
        {
            return;
        }

        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background, eventData.position, eventData.pressEventCamera, out localPoint))
        {
            Vector2 radius = background.sizeDelta * 0.5f;
            Vector2 normalized = new Vector2(
                radius.x > 0f ? localPoint.x / radius.x : 0f,
                radius.y > 0f ? localPoint.y / radius.y : 0f
            );

            Direction = normalized.magnitude > 1f ? normalized.normalized : normalized;
            handle.anchoredPosition = Direction * radius * handleRange;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Direction = Vector2.zero;
        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }
    }
}
