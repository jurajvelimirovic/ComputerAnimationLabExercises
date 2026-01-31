using UnityEngine;
using UnityEngine.InputSystem;

public class RenderDisplayTransform : MonoBehaviour
{
    public GameObject Render;

    InputAction lookAction;
    InputAction clickAction;

    void Start()
    {
        lookAction = InputSystem.actions.FindAction("Look");
        clickAction = InputSystem.actions.FindAction("Click");
    }

    // Update is called once per frame
    void Update()
    {
        bool isClicking = clickAction.IsPressed();
        Vector2 lookDelta = new Vector2(lookAction.ReadValue<Vector2>().x, 0);
        if (isClicking)
        {
            float rotationSpeed = 0.2f;
            Render.transform.Rotate(Vector3.up, -lookDelta.x * rotationSpeed, Space.World);
            Render.transform.Rotate(Vector3.right, lookDelta.y * rotationSpeed, Space.World);
        }
    }
}
