using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Arrow keys / WASD or right mouse drag to move, mouse wheel to zoom.</summary>
public class CameraControl : MonoBehaviour
{
    [SerializeField] float moveSpeed = 0.8f;
    [SerializeField] float zoomStep = 0.15f;
    [SerializeField] float minHeight = 50f;

    [Header("Part of the map the camera may look at")]
    [SerializeField] Vector2 mapMin = new Vector2(-80f, -90f);
    [SerializeField] Vector2 mapMax = new Vector2(300f, 150f);

    float maxHeight;
    Vector3 lastMouse;

    void Start()
    {
        maxHeight = transform.position.y;
    }

    void Update()
    {
        float height = transform.position.y;
        Vector3 focus = transform.position + transform.forward * (height / -transform.forward.y);
        Vector3 startFocus = focus;
        float startHeight = height;

        if (!IsTyping())
        {
            Vector3 keys = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            focus += keys * (height * moveSpeed * Time.unscaledDeltaTime);
        }

        if (Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1))
        {
            Vector3 drag = Input.mousePosition - lastMouse;
            focus -= new Vector3(drag.x, 0f, drag.y) * (height / Screen.height);
        }
        lastMouse = Input.mousePosition;

        height = Mathf.Clamp(height * (1f - Input.mouseScrollDelta.y * zoomStep), minHeight, maxHeight);

        if (focus == startFocus && height == startHeight) return;

        focus.x = Mathf.Clamp(focus.x, mapMin.x, mapMax.x);
        focus.z = Mathf.Clamp(focus.z, mapMin.y, mapMax.y);
        transform.position = focus - transform.forward * (height / -transform.forward.y);
    }

    bool IsTyping()
    {
        if (EventSystem.current == null) return false;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
    }
}
