using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Stats")]
    public float maxHealth = 100f;
    public float currentHealth;
    public Slider healthSlider; // UI
    public Slider staminaSlider; // UI
    public Image bloodOverlay; // 受伤红屏（可选）

    [Header("Movement")]
    public float swimSpeed = 15f;
    public float maxSpeed = 8f;
    public float verticalSpeed = 8f;
    public float sinkSpeed = 3f;
    
    [Header("Dash")]
    public float dashCost = 30f;
    public float staminaRegen = 15f;
    private float currentStamina = 100f;
    private float dashEndTime = 0f;
    private bool isSinking = false;

    [Header("Buffs")]
    public bool isInvincible = false;
    public float speedBoostMultiplier = 1f;

    [Header("Audio")]
    public AudioSource playerAudio;
    public AudioClip sfxDash;
    public AudioClip sfxHurt;
    public AudioClip sfxHeal;

    private Rigidbody rb;
    private Transform cameraTransform;
    
    // Alt 自由视角控制
    private float bodyRotationY; // 身体应该朝向的角度
    private float camRotationX;  // 相机俯仰角
    private float camFreeLookX;  // 自由视角时的额外水平偏移
    private float camFreeLookY;  // 自由视角时的额外垂直偏移

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 1.5f; 
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        currentHealth = maxHealth;
        cameraTransform = Camera.main.transform;
        
        // 初始化角度
        bodyRotationY = transform.eulerAngles.y;
        
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (Time.timeScale == 0) return;

        HandleInput();
        HandleCamera();
        UpdateUI();
    }

    void FixedUpdate()
    {
        Move();
    }

    void HandleInput()
    {
        // 冲刺
        if (Input.GetKeyDown(KeyCode.Space) && currentStamina >= dashCost)
        {
            currentStamina -= dashCost;
            playerAudio.PlayOneShot(sfxDash);
            
            if (Time.time < dashEndTime) dashEndTime += 0.5f;
            else dashEndTime = Time.time + 0.5f;
        }

        // 下沉开关
        if (Input.GetKeyDown(KeyCode.C)) isSinking = !isSinking;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl)) isSinking = false;
    }

    void HandleCamera()
    {
        float mouseX = Input.GetAxis("Mouse X") * 2f;
        float mouseY = Input.GetAxis("Mouse Y") * 2f;

        if (Input.GetKey(KeyCode.LeftAlt))
        {
            // --- 自由视角模式 ---
            // 身体不转，只转相机偏移量
            camFreeLookX += mouseX;
            camFreeLookY -= mouseY;
            camFreeLookY = Mathf.Clamp(camFreeLookY, -60f, 60f);
        }
        else
        {
            // --- 正常模式 ---
            // 鼠标左右控制身体旋转
            bodyRotationY += mouseX;
            
            // 鼠标上下控制相机俯仰
            camRotationX -= mouseY;
            camRotationX = Mathf.Clamp(camRotationX, -85f, 85f);

            // 如果刚松开Alt，让自由视角的偏移量插值回0 (平滑归位)
            camFreeLookX = Mathf.Lerp(camFreeLookX, 0, Time.deltaTime * 10f);
            camFreeLookY = Mathf.Lerp(camFreeLookY, 0, Time.deltaTime * 10f);
        }

        // 应用旋转
        // 1. 身体只在Y轴转
        rb.MoveRotation(Quaternion.Euler(0, bodyRotationY, 0));

        // 2. 相机应用：身体角度 + 俯仰角 + 自由视角偏移
        // 注意：这里我们直接设置相机的 LocalRotation 是不行的，因为相机是子物体
        // 我们需要设置相机的旋转相对于世界，或者 simpler:
        // 让相机跟随一个"Head"节点，或者直接算 Quaternion
        
        Quaternion bodyRot = Quaternion.Euler(0, bodyRotationY, 0);
        Quaternion lookRot = Quaternion.Euler(camRotationX + camFreeLookY, camFreeLookX, 0);
        
        // 正确的相机旋转 = 身体水平转 * (相机垂直转 + 自由视角)
        // 但为了简单，我们让相机保持 LocalRotation
        cameraTransform.localRotation = Quaternion.Euler(camRotationX + camFreeLookY, camFreeLookX, 0);
    }

    void Move()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // 移动方向始终基于"身体"的前方，而不是相机的方向 (除了Alt模式下，身体也是对着相机的)
        // 正常模式下，Camera forward 和 Body forward 基本一致（除了俯仰角）
        Vector3 moveDir = (transform.forward * v + transform.right * h).normalized;

        bool isDashing = Time.time < dashEndTime;
        float currentForce = (isDashing ? swimSpeed * 2.5f : swimSpeed) * speedBoostMultiplier;

        // 水平移动
        if (moveDir.magnitude > 0.1f)
        {
            rb.AddForce(moveDir * currentForce, ForceMode.Acceleration);
        }

        // 垂直移动
        float targetYVel = 0;
        bool verticalInput = false;

        if (Input.GetKey(KeyCode.LeftShift)) { targetYVel = verticalSpeed; verticalInput = true; }
        else if (Input.GetKey(KeyCode.LeftControl)) { targetYVel = -verticalSpeed; verticalInput = true; }
        else if (isSinking) { targetYVel = -sinkSpeed; verticalInput = true; }

        Vector3 vel = rb.linearVelocity;
        if (verticalInput)
        {
            // 平滑改变Y轴速度
            vel.y = Mathf.Lerp(vel.y, targetYVel, Time.fixedDeltaTime * 5f);
        }
        else
        {
            // 深度锁定：强力阻尼
            vel.y = Mathf.Lerp(vel.y, 0, Time.fixedDeltaTime * 3f);
        }

        // 限制最大速度
        float limit = isDashing ? maxSpeed * 2f : maxSpeed;
        Vector3 flatVel = new Vector3(vel.x, 0, vel.z);
        if (flatVel.magnitude > limit)
        {
            flatVel = flatVel.normalized * limit;
            vel.x = flatVel.x;
            vel.z = flatVel.z;
        }

        rb.linearVelocity = vel;

        // 强制位置限制 (0 - 30)
        float clampedY = Mathf.Clamp(transform.position.y, 0.5f, 29.5f);
        if (transform.position.y != clampedY)
        {
            transform.position = new Vector3(transform.position.x, clampedY, transform.position.z);
            Vector3 vReset = rb.linearVelocity;
            vReset.y = 0;
            rb.linearVelocity = vReset;
        }
    }

    public void TakeDamage(float amount)
    {
        if (isInvincible) return;

        currentHealth -= amount;
        if(playerAudio) playerAudio.PlayOneShot(sfxHurt);
        
        if (currentHealth <= 0)
        {
            // 简单的死亡逻辑：重载场景
            GameManager.Instance.StartGame(); 
        }
    }

    public void Heal(float amount)
    {
        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;
        if(playerAudio) playerAudio.PlayOneShot(sfxHeal);
    }

    void UpdateUI()
    {
        // 体力恢复
        if (Time.time > dashEndTime && currentStamina < 100f)
            currentStamina += staminaRegen * Time.deltaTime;

        if (healthSlider) healthSlider.value = currentHealth / maxHealth;
        if (staminaSlider) staminaSlider.value = currentStamina / 100f;
    }
}