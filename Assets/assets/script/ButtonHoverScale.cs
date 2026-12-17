using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float hoverScale = 1.06f;
    public float speed = 8f;

    private Vector3 baseScale;
    private bool hovered;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnDisable()
    {
        hovered = false;
        if (baseScale != Vector3.zero)
        {
            transform.localScale = baseScale;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    private void Update()
    {
        if (baseScale == Vector3.zero)
        {
            baseScale = transform.localScale;
        }

        float target = hovered ? hoverScale : 1f;
        float current = baseScale.x != 0f ? transform.localScale.x / baseScale.x : 1f;
        float next = Mathf.MoveTowards(current, target, speed * Time.unscaledDeltaTime);
        transform.localScale = baseScale * next;
    }
}
