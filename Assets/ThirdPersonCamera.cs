using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("目标")]
    public Transform player;        // 玩家物体
    public Transform aimTarget;     // (可选) 玩家身上一个专门用来盯着的点，比如脖子

    [Header("视角参数")]
    public float sensitivity = 2f;
    public Vector3 normalOffset = new Vector3(0.8f, 0.5f, -2.5f); // PUBG 风格：右侧、高一点、后退
    public Vector3 aimOffset = new Vector3(0.4f, 0.4f, -1.5f);    // 瞄准时：更贴近
    public float smoothSpeed = 10f; // 相机移动平滑度

    [Header("角度限制")]
    public float minPitch = -60f; // 抬头限制
    public float maxPitch = 60f;  // 低头限制

    // 内部变量
    private float yaw;
    private float pitch;
    private bool isFreeLook = false; // Alt 键状态

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        // 初始化角度
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
    }

    void LateUpdate()
    {
        if (!player) return;

        // 1. 输入处理
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        // Alt 键自由观察
        isFreeLook = Input.GetKey(KeyCode.LeftAlt);

        // 2. 计算旋转
        yaw += mouseX;
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        // 3. 决定当前的偏移量 (是否在瞄准?)
        bool isAiming = Input.GetMouseButton(1);
        Vector3 currentOffsetTarget = isAiming ? aimOffset : normalOffset;
        
        // 4. 计算旋转后的相机位置
        Quaternion camRotation = Quaternion.Euler(pitch, yaw, 0);
        
        // 核心：将偏移量应用到旋转后的方向上
        Vector3 finalPos = player.position + camRotation * currentOffsetTarget;

        // 5. 应用位置和旋转
        // 使用 Lerp 让相机移动稍微有一点点延迟感，更自然
        transform.position = Vector3.Lerp(transform.position, finalPos, Time.deltaTime * smoothSpeed);
        transform.rotation = camRotation;

        // 6. 处理玩家身体旋转
        // 如果不是自由观察模式，身体应该始终跟着相机的水平方向转
        if (!isFreeLook)
        {
            // 只取相机的 Y 轴旋转给玩家
            Quaternion playerRotation = Quaternion.Euler(0, yaw, 0);
            player.rotation = Quaternion.Slerp(player.rotation, playerRotation, Time.deltaTime * 15f);
        }
    }
}