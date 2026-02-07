using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro; // 如果用TextMeshPro，这里用标准Text简化

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Game Settings")]
    public int targetSmallFish = 12;
    public int targetSharks = 3;
    public GameObject smallFishPrefab;
    public GameObject sharkPrefab;
    public Transform spawnContainer; // 池子范围

    [Header("UI")]
    public Text scoreText;
    public GameObject pauseMenuUI;
    public Slider volumeSlider;
    public GameObject crosshair;
    
    [Header("Audio")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    public AudioClip bgmMenu;
    public AudioClip bgmGame;
    public AudioClip sfxScore;
    public AudioClip sfxClick;

    private int score = 0;
    private bool isPaused = false;
    private List<GameObject> activeFish = new List<GameObject>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        
        // 保持跨场景存在
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // 如果在主菜单场景
        if (SceneManager.GetActiveScene().buildIndex == 0)
        {
            PlayMusic(bgmMenu);
        }
    }

    // 开始游戏逻辑
    public void StartGame()
    {
        PlaySfx(sfxClick);
        SceneManager.LoadScene(1); // 假设游戏场景是 index 1
        PlayMusic(bgmGame);
        Time.timeScale = 1;
        // 只有在游戏场景才生成鱼，这里延迟调用
        Invoke("SpawnInitialFish", 0.5f);
    }

    void SpawnInitialFish()
    {
        // 清理旧的
        activeFish.Clear();
        // 查找场景里的UI引用（因为场景切换了）
        // 注意：实际项目中建议用事件委托，这里为了简单直接找
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if(canvas)
        {
            scoreText = canvas.transform.Find("HUD/ScorePanel/ScoreText").GetComponent<Text>();
            pauseMenuUI = canvas.transform.Find("PauseMenu").gameObject;
            pauseMenuUI.SetActive(false);
        }
    }

// 1. 在类的一开始增加一个计时器变量
    private float spawnTimer = 0f; 

    void Update()
    {
        // 2. 累加时间
        spawnTimer += Time.deltaTime;

        // 3. 只有当时间超过 1 秒时，才检查鱼群
        if (spawnTimer > 1.0f) 
        {
            MaintainFishPopulation(); // 执行生成逻辑
            spawnTimer = 0f;          // 重置计时器
        }

        // 暂停菜单的逻辑保持不变
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    public void AddScore(int amount)
    {
        score += amount;
        PlaySfx(sfxScore);
        if(scoreText) scoreText.text = "Score: " + score;
    }

    public void PlaySfx(AudioClip clip)
    {
        if(clip) sfxSource.PlayOneShot(clip);
    }

    public void PlayMusic(AudioClip clip)
    {
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void SetVolume(float vol)
    {
        AudioListener.volume = vol;
    }

    public void QuitGame()
    {
        PlaySfx(sfxClick);
        Application.Quit();
    }

    public void BackToMenu()
    {
        PlaySfx(sfxClick);
        Time.timeScale = 1;
        SceneManager.LoadScene(0);
        PlayMusic(bgmMenu);
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        if(pauseMenuUI) pauseMenuUI.SetActive(isPaused);
        
        if (isPaused)
        {
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    // 简单的鱼群刷新逻辑
    // 用这个方法替换原来的 MaintainFishPopulation
    void MaintainFishPopulation()
    {
        // 1. 清理掉已经死掉(空)的鱼
        activeFish.RemoveAll(item => item == null);

        int currentSmall = 0;
        int currentShark = 0;

        // 2. 更加智能的统计方法
        foreach (var fishObj in activeFish)
        {
            // 获取鱼身上的 AI 脚本
            FishAI ai = fishObj.GetComponent<FishAI>();
            if (ai != null)
            {
                // 根据你在 Inspector 里选的 Type 来统计，绝对不会错
                if (ai.type == FishAI.FishType.Shark) 
                {
                    currentShark++;
                }
                else 
                {
                    currentSmall++;
                }
            }
        }

        // 3. 只有数量不够时才生成 (且增加总数限制防止卡死)
        // 假设我们不想总数超过 30 条
        if (activeFish.Count < 30)
        {
            if (currentShark < targetSharks) 
            {
                SpawnFish(sharkPrefab);
            }
            else if (currentSmall < targetSmallFish) // 用 else if 每次只生一种，防止瞬间卡顿
            {
                SpawnFish(smallFishPrefab);
            }
        }
    }

    void SpawnFish(GameObject prefab)
    {
        Vector3 pos = new Vector3(Random.Range(-20f, 20f), Random.Range(5f, 25f), Random.Range(-20f, 20f));
        GameObject fish = Instantiate(prefab, pos, Quaternion.identity);
        
        fish.name = prefab.name; // 这一步是为了区分是鲨鱼还是小鱼

        // ▼▼▼ 关键是这一句！如果没有这句，系统永远觉得鱼是0条，就会一直生 ▼▼▼
        activeFish.Add(fish); 
    }
}