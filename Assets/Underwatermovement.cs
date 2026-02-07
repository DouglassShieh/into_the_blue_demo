using UnityEngine;

public class Underwatermovement : MonoBehaviour
{
    // --- 参数设置 ---
    [Header("Movement Settings")]
    [SerializeField] private float burstForce = 20f;
    [SerializeField] private float sustainForce = 5f;
    [SerializeField] private float strafeForce = 5f;
    [SerializeField] private float normalDrag = 2f;
    [SerializeField] private float brakeDrag = 8f;
    [SerializeField] private float dropDrag = 0.5f;

    // --- 内部变量 ---
    private Rigidbody rb;
    private float lastKickTime = -10f;
    
    // 指令缓存
    private Vector3 moveDir;
    private bool isKickTriggered;
    private bool isHoldingCrawl;
    private bool isBraking;
    private bool isDropping;
    private float buoyancyTrim;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.linearDamping = normalDrag;
    }

    void Update()
    {
        // 1. 采集输入
        isKickTriggered = Input.GetKeyDown(KeyCode.Space);
        isHoldingCrawl = Input.GetKey(KeyCode.W);
        isBraking = Input.GetKey(KeyCode.S);
        isDropping = Input.GetKey(KeyCode.C);

        // 计算移动方向
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 camFwd = transform.forward; 
        Vector3 camRight = transform.right;
        camFwd.y = 0; 
        camRight.y = 0;
        moveDir = (camFwd.normalized * v + camRight.normalized * h).normalized;

        // 浮力输入
        buoyancyTrim = 0f;
        if (Input.GetKey(KeyCode.LeftShift)) buoyancyTrim = 1f;
        if (Input.GetKey(KeyCode.LeftControl)) buoyancyTrim = -1f;
    }

    void FixedUpdate()
    {
        // 2. 物理执行
        
        // 蹬腿 (Space)
        if (isKickTriggered && Time.time >= lastKickTime + 0.4f)
        {
            rb.AddForce(transform.forward * burstForce, ForceMode.Impulse);
            lastKickTime = Time.time;
        }

        // 慢游 (W)
        if (isHoldingCrawl && !isKickTriggered)
        {
             rb.AddForce(transform.forward * sustainForce, ForceMode.Acceleration);
        }

        // 平移 (A/D)
        Vector3 sideMove = transform.right * Input.GetAxisRaw("Horizontal");
        if (sideMove.magnitude > 0.1f)
        {
            rb.AddForce(sideMove * strafeForce, ForceMode.Acceleration);
        }

        // 阻力与状态管理
        if (isDropping)
        {
            rb.linearDamping = dropDrag;
            rb.AddForce(Vector3.down * 15f, ForceMode.Acceleration);
        }
        else if (isBraking)
        {
            rb.linearDamping = brakeDrag;
        }
        else
        {
            rb.linearDamping = normalDrag;
            
            // 默认悬停 + 玩家浮力调整
            float hover = Mathf.Sin(Time.time * 2f) * 1f;
            rb.AddForce(Vector3.up * (buoyancyTrim * 10f + hover), ForceMode.Acceleration);
        }
    }
}