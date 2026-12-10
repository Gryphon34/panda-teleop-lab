using Study.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

public class GoalKeyboard : MonoBehaviour
{
    public Gripper gripper;
    public Transform goalTransform;
    public float speed = 0.1f;

    private void Update()
    {
        float x = SimpleInput.GetAxisHorizontalRaw();
        float z = SimpleInput.GetAxisVerticalRaw();

        float y = 0f;
        if (SimpleInput.GetKey(Key.E)) y += 1f;
        if (SimpleInput.GetKey(Key.Q)) y -= 1f;

        Vector3 dir = new Vector3(x, y, z);

        goalTransform.position += speed * dir * Time.deltaTime;

        gripper.Grip(SimpleInput.GetKey(Key.Space));
    }
}