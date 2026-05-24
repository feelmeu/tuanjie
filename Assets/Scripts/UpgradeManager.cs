// 引入Unity引擎命名空间和UI相关命名空间
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// 升级管理器单例类，负责显示升级面板、处理技能选择和学习/升级逻辑
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    // 静态单例实例属性
    public static UpgradeManager Instance { get; private set; }

    // ==================== UI 引用 ====================
    [Header("UI References")]
    [SerializeField] Canvas upgradeCanvas;           // 升级面板所在的 Canvas
    [SerializeField] GameObject upgradePanel;        // 升级选项面板
    [SerializeField] Button[] skillButtons;           // 技能选择按钮数组（固定3个）

    // ==================== 技能数据 ====================
    [Header("Skill Data")]
    [SerializeField] SkillData[] allPossibleSkills;  // 所有可用的技能数据

    // ==================== 运行时数据 ====================
    // 当前生成的随机技能选项（固定3个）
    private SkillData[] currentChoices = new SkillData[3];

    /// <summary>
    /// Awake 在游戏启动时调用，初始化单例
    /// </summary>
    void Awake()
    {
        // 单例检查，防止重复创建
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 初始时隐藏升级面板
        if (upgradeCanvas != null)
            upgradeCanvas.gameObject.SetActive(false);
    }

    /// <summary>
    /// 显示升级面板：暂停游戏并生成随机技能选项
    /// 由 PlayerController 的 GainExperience 在升级时调用
    /// </summary>
    public void ShowUpgradePanel()
    {
        // 显示升级面板 Canvas
        if (upgradeCanvas != null)
            upgradeCanvas.gameObject.SetActive(true);
        // 暂停游戏时间（所有基于 Time.deltaTime 的移动和动画停止）
        Time.timeScale = 0f;

        // 生成3个随机技能选项
        GenerateRandomSkills();

        // 获取玩家控制器引用
        PlayerController player = FindObjectOfType<PlayerController>();

        // 遍历每个技能按钮进行配置
        for (int i = 0; i < skillButtons.Length; i++)
        {
            int index = i; // 闭包捕获需要的局部变量
            // 移除按钮之前的所有监听器（防止重复绑定）
            skillButtons[i].onClick.RemoveAllListeners();
            // 添加新的点击监听器
            skillButtons[i].onClick.AddListener(() => OnSkillSelected(index));

            // 如果当前选项为空，跳过按钮配置
            if (currentChoices[i] == null)
                continue;

            // 获取当前按钮对应的技能数据
            SkillData skillData = currentChoices[i];
            // 查找玩家是否已拥有同元素类型的技能
            Skill existingSkill = FindExistingSkill(player, skillData.element);
            string mainText;      // 按钮主文本（如"升级 火球 Lv.3"）
            string description;   // 按钮描述文本（如"伤害+20%"）

            // 如果玩家已拥有该元素类型的技能，显示升级选项
            if (existingSkill != null)
            {
                // 当前升级步骤索引（已有等级对应下一步要升的级）
                int stepIndex = existingSkill.UpgradeLevel;
                // 显示等级 = 已有等级 + 1（因为从0开始计数）
                int displayLevel = stepIndex + 2;
                // 获取升级步骤的描述文本
                if (skillData.upgradeSteps != null && stepIndex < skillData.upgradeSteps.Length)
                {
                    description = skillData.upgradeSteps[stepIndex].description;
                }
                else
                {
                    description = "已达最大等级";
                }
                mainText = "升级 " + skillData.skillName + " Lv." + displayLevel;
            }
            // 如果玩家没有该技能，显示学习选项
            else
            {
                // 获取第一个升级步骤的描述作为新技能描述
                if (skillData.upgradeSteps != null && skillData.upgradeSteps.Length > 0)
                {
                    description = skillData.upgradeSteps[0].description;
                }
                else
                {
                    description = "获得新技能";
                }
                mainText = "学习 " + skillData.skillName;
            }

            // 获取按钮子对象中的 TMP_Text 组件
            TMP_Text[] textComponents = skillButtons[i].GetComponentsInChildren<TMP_Text>();
            // 根据文本组件数量设置文本（兼容不同的按钮布局）
            if (textComponents.Length >= 2)
            {
                textComponents[0].text = mainText;       // 主文本
                textComponents[1].text = description;    // 描述文本
            }
            else if (textComponents.Length == 1)
            {
                // 如果只有一个文本组件，合并显示
                textComponents[0].text = mainText + "\n" + description;
            }
        }
    }

    /// <summary>
    /// 查找玩家已拥有的指定元素类型的技能
    /// </summary>
    /// <param name="player">玩家控制器</param>
    /// <param name="element">要查找的元素类型</param>
    /// <returns>找到的技能组件，如果未找到返回 null</returns>
    Skill FindExistingSkill(PlayerController player, ElementType element)
    {
        // 安全检查
        if (player == null)
            return null;

        // 获取玩家身上的所有技能组件
        Skill[] existingSkills = player.GetComponents<Skill>();
        foreach (Skill skill in existingSkills)
        {
            // 跳过空引用
            if (skill != null && skill.skillData != null && skill.skillData.element == element)
            {
                return skill; // 找到匹配元素类型的技能
            }
        }
        return null; // 未找到
    }

    /// <summary>
    /// 隐藏升级面板，恢复游戏时间
    /// </summary>
    public void HideUpgradePanel()
    {
        // 隐藏升级面板
        if (upgradeCanvas != null)
            upgradeCanvas.gameObject.SetActive(false);

        // 检查是否还有待处理的升级（连续升级情况）
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            // 完成当前这次升级选择
            player.CompleteUpgrade();
            // 还有升级次数，再次弹出面板
            if (player.HasPendingUpgrade)
            {
                ShowUpgradePanel();
                return;
            }
        }

        // 没有待处理升级，正常恢复游戏
        Time.timeScale = 1f;
    }

    /// <summary>
    /// 生成3个随机不重复的技能选项
    /// </summary>
    void GenerateRandomSkills()
    {
        // 安全检查：确保技能数据数组有效
        if (allPossibleSkills == null || allPossibleSkills.Length == 0)
            return;

        // 将所有技能数据复制到列表中（便于随机移除）
        List<SkillData> available = new List<SkillData>(allPossibleSkills);
        // 实际可选数量（最多3个或可用技能数量）
        int count = Mathf.Min(3, available.Count);

        // 生成3个随机选项
        for (int i = 0; i < 3; i++)
        {
            if (available.Count > 0)
            {
                // 生成随机索引
                int randomIndex = Random.Range(0, available.Count);
                // 选中该技能
                currentChoices[i] = available[randomIndex];
                // 从可用列表中移除（防止重复选择）
                available.RemoveAt(randomIndex);
            }
            else
            {
                // 可用技能不足3个，剩余置空
                currentChoices[i] = null;
            }
        }
    }

    /// <summary>
    /// 技能按钮点击事件处理
    /// </summary>
    /// <param name="index">点击的按钮索引（0-2）</param>
    void OnSkillSelected(int index)
    {
        Debug.Log($"OnSkillSelected called with index {index}, skill={currentChoices[index]?.skillName}");

        // 安全检查：确保索引和技能数据有效
        if (index < 0 || index >= currentChoices.Length || currentChoices[index] == null)
        {
            HideUpgradePanel();
            return;
        }

        // 获取玩家控制器
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null)
        {
            HideUpgradePanel();
            return;
        }

        // 获取自动攻击组件
        AutoAttack autoAttack = player.GetComponent<AutoAttack>();
        if (autoAttack == null)
        {
            HideUpgradePanel();
            return;
        }

        // 获取选中的技能数据
        SkillData selectedData = currentChoices[index];
        // 查找玩家是否已拥有同元素类型的技能
        Skill existingSkill = FindExistingSkill(player, selectedData.element);

        // 如果已有该技能，执行升级
        if (existingSkill != null)
        {
            existingSkill.Upgrade();
        }
        // 如果没有该技能，添加新技能组件
        else
        {
            switch (selectedData.element)
            {
                case ElementType.Fire:
                    // 添加火球技能组件并初始化
                    FireballSkill fire = player.gameObject.AddComponent<FireballSkill>();
                    fire.Initialize(selectedData);
                    break;
                case ElementType.Ice:
                    // 添加冰锥技能组件并初始化
                    IceBoltSkill ice = player.gameObject.AddComponent<IceBoltSkill>();
                    ice.Initialize(selectedData);
                    break;
                case ElementType.Lightning:
                    // 添加闪电技能组件并初始化
                    LightningBoltSkill lightning = player.gameObject.AddComponent<LightningBoltSkill>();
                    lightning.Initialize(selectedData);
                    break;
            }
        }

        // 隐藏升级面板，恢复游戏
        HideUpgradePanel();
    }
}
