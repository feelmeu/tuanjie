// 引入Unity引擎命名空间
using UnityEngine;
// 引入TextMeshPro命名空间
using TMPro;
// 引入UI命名空间
using UnityEngine.UI;

/// <summary>
/// HUD控制器类，负责更新游戏HUD界面（经验条、等级、生命值）
/// </summary>
public class HUDController : MonoBehaviour
{
    // 单例实例
    public static HUDController Instance { get; private set; }

    [Header("Experience Bar")]
    // 经验条填充图组件
    [SerializeField] Image experienceBarFill;
    // 经验数值文本组件
    [SerializeField] TextMeshProUGUI experienceText;
    // 等级文本组件
    [SerializeField] TextMeshProUGUI levelText;

    [Header("Health")]
    // 生命值文本组件
    [SerializeField] TextMeshProUGUI healthText;

    /// <summary>
    /// 初始化方法：设置单例
    /// </summary>
    void Awake()
    {
        // 单例模式：如果已有实例存在，销毁当前对象
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// 每帧更新：更新HUD显示
    /// </summary>
    void Update()
    {
        // 查找玩家控制器实例
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null)
            return;

        // 更新经验条填充比例
        if (experienceBarFill != null)
        {
            float fillAmount = (float)player.CurrentExperience / player.MaxExperience;
            experienceBarFill.fillAmount = fillAmount;
        }

        // 更新经验数值文本
        if (experienceText != null)
        {
            experienceText.text = player.CurrentExperience + " / " + player.MaxExperience;
        }

        // 更新等级文本
        if (levelText != null)
        {
            levelText.text = "Lv." + player.PlayerLevel;
        }

        // 更新生命值文本
        if (healthText != null)
        {
            healthText.text = "HP: " + player.CurrentHealth + "/" + player.MaxHealth;
        }
    }
}