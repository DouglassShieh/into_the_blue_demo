using UnityEngine;
using UnityEngine.UI; // 引用UI命名空间

public class FishAI : MonoBehaviour
{
    public enum FishType { Small, Shark }
    public FishType type;

    [Header("Stats")]
    public float maxHealth = 50f;
    private float currentHealth;
    public float moveSpeed = 5f;
    public int scoreValue = 30;

    [Header("Health UI")]
    public Slider healthSlider; // 血条引用

    [Header("Shark Specific")]
    public float biteDamageMin = 16f;
    public float biteDamageMax = 30f;
    public float attackRange = 2f;
    public float biteCD = 3f;
    private float nextBiteTime = 0f;

    [Header("State")]
    private Transform player;
    private bool isFleeing = false;
    private bool isAngry = false;
    private Vector3 wanderDir;
    private float changeDirTimer = 0f;

    void Start()
    {
        // 初始化数值
        if (type == FishType.Shark) 
        {
            maxHealth = 100f; 
            moveSpeed = 6f; 
            scoreValue = 100;
        }
        currentHealth = maxHealth;
        
        // 初始化血条
        if (healthSlider != null) healthSlider.value = 1f;

        // 寻找玩家
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        
        RandomizeDir();
    }

    void Update()
    {
        if(!player) return;

        float dist = Vector3.Distance(transform.position, player.position);

        // --- 行为逻辑 ---
        if (type == FishType.Small)
        {
            if (isFleeing) FleeBehavior();
            else WanderBehavior();
        }
        else // Shark
        {
            if (isAngry) ChaseBehavior(dist);
            else WanderBehavior();
        }

        // --- 游动 ---
        transform.Translate(Vector3.forward * moveSpeed * Time.deltaTime);

        // --- 边界检查 (防撞墙) ---
        if (transform.position.y > 28 || transform.position.y < 2 || 
            Mathf.Abs(transform.position.x) > 23 || Mathf.Abs(transform.position.z) > 23)
        {
            Vector3 center = new Vector3(0, 15, 0);
            wanderDir = (center - transform.position).normalized;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wanderDir), Time.deltaTime * 2f);
        }
    }

    // 受伤逻辑
    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        
        // 更新血条
        if (healthSlider != null) 
        {
            healthSlider.value = currentHealth / maxHealth;
        }

        // 状态改变
        if (type == FishType.Small)
        {
            isFleeing = true;
            moveSpeed = 12f; // 快逃
            CancelInvoke("StopFleeing");
            Invoke("StopFleeing", 3f);
        }
        else
        {
            isAngry = true; // 激怒鲨鱼
        }

        Debug.Log(name + " 剩余血量: " + currentHealth);

        // --- 死亡逻辑 ---
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        // 加分
        if (GameManager.Instance != null) 
        {
            GameManager.Instance.AddScore(scoreValue);
        }
        
        // 销毁物体 (鱼消失)
        Destroy(gameObject);
    }

    // --- 辅助行为函数 ---
    void WanderBehavior()
    {
        if (Time.time > changeDirTimer) RandomizeDir();
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wanderDir), Time.deltaTime * 1f);
    }

    void FleeBehavior()
    {
        Vector3 dir = (transform.position - player.position).normalized;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
    }

    void ChaseBehavior(float dist)
    {
        Vector3 dir = (player.position - transform.position).normalized;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);

        if (dist < attackRange && Time.time > nextBiteTime)
        {
            nextBiteTime = Time.time + biteCD;
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc)
            {
                float dmg = Random.Range(biteDamageMin, biteDamageMax);
                pc.TakeDamage(dmg);
                // 播放音效 (如果有)
                AudioSource audio = GetComponent<AudioSource>();
                if (audio) audio.Play();
            }
        }
    }

    void StopFleeing()
    {
        isFleeing = false;
        moveSpeed = 5f;
    }

    void RandomizeDir()
    {
        changeDirTimer = Time.time + Random.Range(3f, 6f);
        wanderDir = Random.onUnitSphere;
        wanderDir.y *= 0.5f; 
    }
}