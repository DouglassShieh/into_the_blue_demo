using UnityEngine;

public class SimplecameraLook : MonoBehaviour
{
    public float sensitivity = 2f;
    public Transform playerBody;

    private float rotationX = 0f;
    private float rotationY = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Vector3 angles = transform.localEulerAngles;
        rotationX = angles.x;
        rotationY = angles.y;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, -85f, 85f);
        rotationY += mouseX;

        transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0f);

        if (playerBody != null && !Input.GetKey(KeyCode.LeftAlt))
        {
            // 身体跟随镜头水平旋转
            playerBody.Rotate(Vector3.up * mouseX);
            rotationY = 0; 
            transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
        }
        else
        {
            // 自由观察模式 (Owl Neck)
            transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0);
        }
    }
}