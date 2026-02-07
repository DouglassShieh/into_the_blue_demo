using UnityEngine;
using System.Collections;

public class PickupItem : MonoBehaviour
{
    public enum ItemType { Speed, Ammo, Health, Invincible, Points }
    public ItemType type;
    
    void Update()
    {
        transform.Rotate(Vector3.up * 50 * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("捡到道具: " + type);

            // 获取玩家控制器 (只获取存在的脚本)
            PlayerController pc = other.GetComponent<PlayerController>();
            
            // 注意：因为你删了 PlayerGun，所以这里不再获取它
            
            switch (type)
            {
                case ItemType.Speed:
                    if(pc) pc.StartCoroutine(ApplySpeedBoost(pc));
                    break;
                case ItemType.Ammo:
                    // 暂时不做任何事，因为没有枪了
                    Debug.Log("吃到弹药包 (但当前模式不需要子弹)");
                    break;
                case ItemType.Health:
                    if(pc) pc.Heal(25);
                    break;
                case ItemType.Invincible:
                    if(pc) pc.StartCoroutine(ApplyInvincible(pc));
                    break;
                case ItemType.Points:
                    // 只要 GameManager 还在，加分就可以用
                    if(GameManager.Instance) GameManager.Instance.AddScore(100);
                    break;
            }
            
            // 播放音效并销毁
            if(GameManager.Instance && GameManager.Instance.sfxScore) 
                GameManager.Instance.PlaySfx(GameManager.Instance.sfxScore);
            
            Destroy(gameObject);
        }
    }

    IEnumerator ApplySpeedBoost(PlayerController pc)
    {
        pc.speedBoostMultiplier = 2f;
        yield return new WaitForSeconds(15f);
        pc.speedBoostMultiplier = 1f;
    }

    IEnumerator ApplyInvincible(PlayerController pc)
    {
        pc.isInvincible = true;
        yield return new WaitForSeconds(15f);
        pc.isInvincible = false;
    }
}