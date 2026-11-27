using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Button juice: grows a little when the mouse hovers over it and squishes when pressed.
// Uses unscaled time so it also works on the Pause screen (timeScale = 0).
[RequireComponent(typeof(Button))]
public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.07f;
    [SerializeField] private float pressScale = 0.92f;
    [SerializeField] private float speed = 14f;

    private Button button;
    private Vector3 baseScale;
    private bool hovered;
    private bool pressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
    }

    // A screen that was hidden mid-hover comes back at normal size.
    private void OnDisable()
    {
        hovered = pressed = false;
        transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;

    // Ease towards the target size every frame.
    private void Update()
    {
        float target = !button.interactable ? 1f : pressed ? pressScale : hovered ? hoverScale : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target, speed * Time.unscaledDeltaTime);
    }
}
