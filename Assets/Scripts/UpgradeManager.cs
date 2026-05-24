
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

        for (int i = 0; i < skillButtons.Length; i++)
        {
            int index = i;
            skillButtons[i].onClick.RemoveAllListeners();
            skillButtons[i].onClick.AddListener(() => OnSkillSelected(index));

            TMP_Text buttonText = skillButtons[i].GetComponentInChildren<TMP_Text>();
            if (buttonText != null && currentChoices[i] != null)
            {
                buttonText.text = currentChoices[i].skillName;
            }
        }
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

        switch (selectedData.element)
        {
            case ElementType.Fire:
                FireballSkill fire = player.gameObject.AddComponent<FireballSkill>();
                fire.Initialize(selectedData);
                autoAttack.activeSkills.Add(fire);
                break;
            case ElementType.Ice:
                IceBoltSkill ice = player.gameObject.AddComponent<IceBoltSkill>();
                ice.Initialize(selectedData);
                autoAttack.activeSkills.Add(ice);
                break;
            case ElementType.Lightning:
                LightningBoltSkill lightning = player.gameObject.AddComponent<LightningBoltSkill>();
                lightning.Initialize(selectedData);
                autoAttack.activeSkills.Add(lightning);
                break;
        }

        HideUpgradePanel();
    }
}
