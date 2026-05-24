
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] Canvas upgradeCanvas;
    [SerializeField] GameObject upgradePanel;
    [SerializeField] Button[] skillButtons;

    [Header("Skill Data")]
    [SerializeField] SkillData[] allPossibleSkills;

    private SkillData[] currentChoices = new SkillData[3];

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (upgradeCanvas != null)
            upgradeCanvas.gameObject.SetActive(false);
    }

    public void ShowUpgradePanel()
    {
        if (upgradeCanvas != null)
            upgradeCanvas.gameObject.SetActive(true);
        Time.timeScale = 0f;

        GenerateRandomSkills();

        PlayerController player = FindObjectOfType<PlayerController>();

        for (int i = 0; i < skillButtons.Length; i++)
        {
            int index = i;
            skillButtons[i].onClick.RemoveAllListeners();
            skillButtons[i].onClick.AddListener(() => OnSkillSelected(index));

            if (currentChoices[i] == null)
                continue;

            SkillData skillData = currentChoices[i];
            Skill existingSkill = FindExistingSkill(player, skillData.element);
            string mainText;
            string description;

            if (existingSkill != null)
            {
                int stepIndex = existingSkill.UpgradeLevel;
                int displayLevel = stepIndex + 2;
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
            else
            {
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

            TMP_Text[] textComponents = skillButtons[i].GetComponentsInChildren<TMP_Text>();
            if (textComponents.Length >= 2)
            {
                textComponents[0].text = mainText;
                textComponents[1].text = description;
            }
            else if (textComponents.Length == 1)
            {
                textComponents[0].text = mainText + "\n" + description;
            }
        }
    }

    Skill FindExistingSkill(PlayerController player, ElementType element)
    {
        if (player == null)
            return null;

        Skill[] existingSkills = player.GetComponents<Skill>();
        foreach (Skill skill in existingSkills)
        {
            if (skill != null && skill.skillData != null && skill.skillData.element == element)
            {
                return skill;
            }
        }
        return null;
    }

    public void HideUpgradePanel()
    {
        if (upgradeCanvas != null)
            upgradeCanvas.gameObject.SetActive(false);
        Time.timeScale = 1f;
    }

    void GenerateRandomSkills()
    {

        if (allPossibleSkills == null || allPossibleSkills.Length == 0)
            return;

        List<SkillData> available = new List<SkillData>(allPossibleSkills);
        int count = Mathf.Min(3, available.Count);

        for (int i = 0; i < 3; i++)
        {
            if (available.Count > 0)
            {
                int randomIndex = Random.Range(0, available.Count);
                currentChoices[i] = available[randomIndex];
                available.RemoveAt(randomIndex);
            }
            else
            {
                currentChoices[i] = null;
            }
        }
    }

    void OnSkillSelected(int index)
    {
        Debug.Log($"OnSkillSelected called with index {index}, skill={currentChoices[index]?.skillName}");
        if (index < 0 || index >= currentChoices.Length || currentChoices[index] == null)
        {
            HideUpgradePanel();
            return;
        }

        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null)
        {
            HideUpgradePanel();
            return;
        }

        AutoAttack autoAttack = player.GetComponent<AutoAttack>();
        if (autoAttack == null)
        {
            HideUpgradePanel();
            return;
        }

        SkillData selectedData = currentChoices[index];
        Skill existingSkill = FindExistingSkill(player, selectedData.element);

        if (existingSkill != null)
        {
            existingSkill.Upgrade();
        }
        else
        {
            switch (selectedData.element)
            {
                case ElementType.Fire:
                    FireballSkill fire = player.gameObject.AddComponent<FireballSkill>();
                    fire.Initialize(selectedData);            
                    break;
                case ElementType.Ice:
                    IceBoltSkill ice = player.gameObject.AddComponent<IceBoltSkill>();
                    ice.Initialize(selectedData);
                    break;
                case ElementType.Lightning:
                    LightningBoltSkill lightning = player.gameObject.AddComponent<LightningBoltSkill>();
                    lightning.Initialize(selectedData);
                    break;
            }
        }

        HideUpgradePanel();
    }
}
