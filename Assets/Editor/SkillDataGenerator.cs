
using UnityEngine;
using UnityEditor;
using System.IO;

public static class SkillDataGenerator
{
    [MenuItem("Tools/Generate Fireball Skill Data")]
    public static void GenerateFireballData()
    {
        string folderPath = "Assets/Scripts/Skills";
        string assetPath = Path.Combine(folderPath, "FireballData.asset");

        string fullFolderPath = Path.Combine(Application.dataPath, "Scripts/Skills");
        if (!Directory.Exists(fullFolderPath))
        {
            Directory.CreateDirectory(fullFolderPath);
            AssetDatabase.Refresh();
        }

        var skillData = ScriptableObject.CreateInstance<SkillData>();
        skillData.skillName = "Fireball";
        skillData.element = ElementType.Fire;
        skillData.cooldown = 0.8f;
        skillData.damage = 1;
        skillData.projectileSpeed = 8f;
        skillData.lifetime = 10f;
        skillData.projectileColor = new Color(1f, 0.5f, 0f, 1f);
        skillData.projectilePrefab = null;
        skillData.slowAmount = 0f;
        skillData.slowDuration = 0f;
        skillData.chainCount = 0;

        AssetDatabase.CreateAsset(skillData, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Created FireballData.asset at {assetPath}");
    }
}
