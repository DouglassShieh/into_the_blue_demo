using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class PoolMovement : MonoBehaviour
{
    [Header("环境限制")]
    public float surfaceY = 30f;    // 水面高度
    public float bottomY = 0f;      // 池底高度

    [Header("游动参数")]
    public float swimForce = 30f;       // 正常游动推力
    public float maxSpeed = 8f;         // 最大速度
    public float dragMoving = 1f;       // 游动时的阻力
    public float dragStopping = 2.5f;   // 松手后的阻力(惯性滑行)
    public float dragBraking = 5f;      // 急停/反向时的阻力

    [Header("垂直参数")]
    public float verticalSpeed = 5f;    // Shift/Ctrl 的速度
    public float sinkSpeed = 2f;        // C 键下沉速度

    [Header("冲刺与体力")]
    public float dashMultiplier = 2f;   // 冲刺速度倍率
    public float dashCost = 25f;        // 每次冲刺消耗体力
    public float maxStamina = 100f;     // 总体力
    public float staminaRegen = 15f;    // 体力恢复速度
    public Slider staminaSlider;        // UI 引用

    // 内部状态
    private Rigidbody rb;
    private float currentStamina;
    private float dashEndTime = 0f;     // 冲刺结束的时间点
    private bool isSinking = false;     // 是否处于C键下沉状态

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false; // 关掉重力，完全由我们控制
        rb.constraints = RigidbodyConstraints.FreezeRotation; // 锁旋转
        
        currentStamina = maxStamina;
        
        // 初始位置设在水面下一点点，防止卡住
        transform.position = new Vector3(0, surfaceY - 1f, 0);
    }

    void Update()
    {
        HandleInput();
        UpdateStamina();
    }

    void FixedUpdate()
    {
        ApplyMovement();
        ApplyVertical();
        ClampPosition(); // 强制限制在池子里
    }

    void HandleInput()
    {
        // --- 冲刺逻辑 (叠加时长) ---
        if (Input.GetKeyDown(KeyCode.Space) && currentStamina >= dashCost)
        {
            currentStamina -= dashCost;
            
            // 如果当前已经在冲刺，就在“当前结束时间”上加 0.5秒
            // 如果没在冲刺，就在“现在”基础上加 0.5秒
            float baseTime = Mathf.Max(Time.time, dashEndTime);
            dashEndTime = baseTime + 0.5f;
        }

        // --- C键 下沉开关 ---
        if (Input.GetKeyDown(KeyCode.C))
        {
            isSinking = !isSinking; // 切换开关
        }
        // 如果按了上浮下潜，打断自动下沉
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl))
        {
            isSinking = false;
        }
    }

    void UpdateStamina()
    {
        // 如果不在冲刺状态，且体力不满，则恢复
        if (Time.time > dashEndTime && currentStamina < maxStamina)
        {
            currentStamina += staminaRegen * Time.deltaTime;
        }
        
        // 更新 UI
        if (staminaSlider != null)
        {
            staminaSlider.value = currentStamina / maxStamina;
        }
    }

    void ApplyMovement()
    {
        float h = Input.GetAxisRaw("Horizontal"); // A/D
        float v = Input.GetAxisRaw("Vertical");   // W/S

        // 计算目标方向 (永远相对于摄像机的水平面)
        Vector3 camFwd = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;
        camFwd.y = 0; camRight.y = 0;
        Vector3 targetDir = (camFwd.normalized * v + camRight.normalized * h).normalized;

        bool isDashing = Time.time < dashEndTime;
        float currentMaxSpeed = isDashing ? maxSpeed * dashMultiplier : maxSpeed;
        float currentForce = isDashing ? swimForce * dashMultiplier : swimForce;

        if (targetDir.magnitude > 0.1f)
        {
            // --- 游动中 ---
            // 判断是否在急停 (当前速度方向 和 输入方向 相反)
            float dot = Vector3.Dot(rb.linearVelocity.normalized, targetDir);
            if (dot < -0.5f)
                rb.linearDamping = dragBraking; // 反向急停
            else
                rb.linearDamping = dragMoving;  // 正常游动

            rb.AddForce(targetDir * currentForce, ForceMode.Acceleration);
        }
        else
        {
            // --- 松手滑行 ---
            rb.linearDamping = dragStopping;
        }

        // 速度限制 (水平方向)
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (flatVel.magnitude > currentMaxSpeed)
        {
            flatVel = flatVel.normalized * currentMaxSpeed;
            rb.linearVelocity = new Vector3(flatVel.x, rb.linearVelocity.y, flatVel.z);
        }
    }

    void ApplyVertical()
    {
        float targetYVel = 0f;
        bool hasInput = false;

        if (Input.GetKey(KeyCode.LeftShift)) // 上升
        {
            targetYVel = verticalSpeed;
            hasInput = true;
        }
        else if (Input.GetKey(KeyCode.LeftControl)) // 下降
        {
            targetYVel = -verticalSpeed;
            hasInput = true;
        }
        else if (isSinking) // C键 自动沉底
        {
            targetYVel = -sinkSpeed;
            hasInput = true;
        }

        // 垂直物理应用
        Vector3 vel = rb.linearVelocity;
        if (hasInput)
        {
            // 有输入时，平滑过渡到目标垂直速度
            vel.y = Mathf.Lerp(vel.y, targetYVel, Time.fixedDeltaTime * 5f);
        }
        else
        {
            // 没输入时 (深度锁定)，快速把垂直速度归零
            vel.y = Mathf.Lerp(vel.y, 0, Time.fixedDeltaTime * 2f);
        }
        rb.linearVelocity = vel;
    }

    void ClampPosition()
    {
        // 强制把位置锁在 0 到 30 之间
        Vector3 pos = transform.position;
        if (pos.y > surfaceY) 
        { 
            pos.y = surfaceY; 
            if(rb.linearVelocity.y > 0) rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        }
        if (pos.y < bottomY) 
        { 
            pos.y = bottomY;
            if(rb.linearVelocity.y < 0) rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        }
        transform.position = pos;
    }
}