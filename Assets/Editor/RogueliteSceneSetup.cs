#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RogueliteSceneSetup
{
    [MenuItem("Tools/Roguelite/Setup Sample Scene")]
    public static void SetupScene()
    {
        EnsureTag("Player");
        EnsureTag("Enemy");
        EnsureTag("Boundary");

        Material redMat = GetOrCreateMaterial("Assets/Materials/EnemyRed.mat", Color.red);
        Material orangeMat = GetOrCreateMaterial("Assets/Materials/FireballOrange.mat", new Color(1f, 0.45f, 0.05f));

        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
        }

        ground.transform.localScale = new Vector3(3f, 1f, 3f);
        ground.tag = "Boundary";

        Object.DestroyImmediate(ground.GetComponent<MeshCollider>());
        BoxCollider groundCol = ground.GetComponent<BoxCollider>();
        if (groundCol == null)
            groundCol = ground.AddComponent<BoxCollider>();
        groundCol.size = new Vector3(10f, 2f, 10f);
        groundCol.center = Vector3.zero;
        groundCol.isTrigger = false;

        GameObject poolRoot = GameObject.Find("PoolManager") ?? new GameObject("PoolManager");
        PoolManager poolManager = poolRoot.GetComponent<PoolManager>();
        if (poolManager == null)
            poolManager = poolRoot.AddComponent<PoolManager>();

        Projectile projectilePrefab = SetupProjectilePrefab(poolRoot.transform, orangeMat);
        Enemy enemyPrefab = SetupEnemyPrefab(poolRoot.transform, redMat);

        SerializedObject poolSo = new SerializedObject(poolManager);
        poolSo.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
        poolSo.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
        poolSo.FindProperty("projectilePoolSize").intValue = 15;
        poolSo.FindProperty("enemyPoolSize").intValue = 20;
        poolSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 1f, 0f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.5f;
            cc.center = Vector3.zero;
            player.AddComponent<PlayerController>();
            player.AddComponent<AutoAttack>();
        }

        player.tag = "Player";

        GameObject spawner = GameObject.Find("EnemySpawner") ?? new GameObject("EnemySpawner");
        if (spawner.GetComponent<EnemySpawner>() == null)
            spawner.AddComponent<EnemySpawner>();

        GameObject camObj = GameObject.Find("Main Camera");
        if (camObj != null)
        {
            Camera cam = camObj.GetComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 60f;
            camObj.transform.position = new Vector3(0f, 12f, -6f);

            CameraFollow follow = camObj.GetComponent<CameraFollow>();
            if (follow == null)
                follow = camObj.AddComponent<CameraFollow>();

            SerializedObject camSo = new SerializedObject(follow);
            camSo.FindProperty("target").objectReferenceValue = player.transform;
            camSo.FindProperty("offset").vector3Value = new Vector3(0f, 12f, -6f);
            camSo.FindProperty("eulerAngles").vector3Value = new Vector3(60f, 0f, 0f);
            camSo.FindProperty("smoothSpeed").floatValue = 8f;
            camSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Roguelite MVP scene setup complete.");
    }

    static void EnsureTag(string tag)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                return;
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }

    static Material GetOrCreateMaterial(string path, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
        }

        return mat;
    }

    static Projectile SetupProjectilePrefab(Transform parent, Material mat)
    {
        Transform existing = parent.Find("ProjectilePrefab");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ProjectilePrefab";
        go.transform.SetParent(parent);
        go.transform.localScale = Vector3.one * 0.6f;
        go.SetActive(false);

        Object.DestroyImmediate(go.GetComponent<MeshCollider>());
        SphereCollider col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.AddComponent<Projectile>();
    }

    static Enemy SetupEnemyPrefab(Transform parent, Material mat)
    {
        Transform existing = parent.Find("EnemyPrefab");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "EnemyPrefab";
        go.transform.SetParent(parent);
        go.transform.localScale = Vector3.one;
        go.SetActive(false);
        go.tag = "Enemy";

        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.AddComponent<Enemy>();
    }
}
#endif
