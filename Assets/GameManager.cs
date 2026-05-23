using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class GameManager : MonoBehaviour {
    [Header("图片组件")]
    public RawImage leftImage;
    public RawImage rightImage;

    [Header("UI 组件")]
    public TMP_Text timerText;
    public GameObject gameOverPanel;
    public GameObject gameWinPanel;

    [Header("游戏参数")]
    public float timeLimit = 60f;
    public int totalDifferences = 5;
    public float toleranceRadius = 60f;

    // 差异点数据（共用）
    private Vector2[] diffPoints;
    private bool[] leftFound;
    private bool[] rightFound;

    private float currentTime;
    private int foundCount;
    private bool isGameActive;

#if UNITY_EDITOR
    private List<Vector2> recordedPoints = new List<Vector2>();
    private bool isRecording = false;
#endif

    void Awake() {
        LoadDifferencePoints();
    }

    void Start() {
        currentTime = timeLimit;
        foundCount = 0;
        isGameActive = true;
        UpdateTimerUI();

        if (gameOverPanel) gameOverPanel.SetActive(false);
        if (gameWinPanel) gameWinPanel.SetActive(false);

        if (diffPoints != null) {
            leftFound = new bool[diffPoints.Length];
            rightFound = new bool[diffPoints.Length];
        }
    }

    void Update() {
        if (isGameActive) {
            currentTime -= Time.deltaTime;
            UpdateTimerUI();
            if (currentTime <= 0f) {
                currentTime = 0f;
                GameLose();
            }
        }

        if (isGameActive && Input.GetMouseButtonDown(0)) {
            HandleClick();
        }

#if UNITY_EDITOR
        // 录制功能：R 开始/停止，S 手动保存
        if (Input.GetKeyDown(KeyCode.R)) {
            isRecording = !isRecording;
            Debug.Log(isRecording ? "开始录制差异点（点击左侧图片）" : "停止录制");
            if (!isRecording && recordedPoints.Count > 0 && recordedPoints.Count == totalDifferences) {
                SaveRecordedPoints();
            }
        }

        if (Input.GetKeyDown(KeyCode.S) && recordedPoints.Count == totalDifferences) {
            SaveRecordedPoints();
        }

        if (isRecording && Input.GetMouseButtonDown(0)) {
            if (GetPixelCoord(leftImage, out Vector2 pixel)) {
                recordedPoints.Add(pixel);
                Debug.Log($"已记录差异点 {recordedPoints.Count}: {pixel}");
            }
        }
#endif
    }

    private void HandleClick() {
        // 尝试获取左侧图片点击的像素坐标
        if (GetPixelCoord(leftImage, out Vector2 leftPixel)) {
            CheckHit(leftPixel, leftFound, "Left");
        }
        // 尝试获取右侧图片点击的像素坐标
        else if (GetPixelCoord(rightImage, out Vector2 rightPixel)) {
            CheckHit(rightPixel, rightFound, "Right");
        }
    }

    // 获取点击在 RawImage 上对应的纹理像素坐标（基于原始纹理尺寸）
    private bool GetPixelCoord(RawImage img, out Vector2 pixel) {
        pixel = Vector2.zero;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            img.rectTransform,
            Input.mousePosition,
            null,
            out Vector2 localPoint
        );
        Rect rect = img.rectTransform.rect;
        if (!rect.Contains(localPoint)) return false;

        // 计算 UV：将局部坐标映射到 [0,1]
        float u = (localPoint.x - rect.xMin) / rect.width;
        float v = (localPoint.y - rect.yMin) / rect.height;

        // 转为纹理像素坐标（纹理坐标系原点在左上角，但 v 不需要翻转，因为 rect.yMin 是顶部）
        int texW = img.texture.width;
        int texH = img.texture.height;
        int px = Mathf.FloorToInt(u * texW);
        int py = Mathf.FloorToInt(v * texH);
        px = Mathf.Clamp(px, 0, texW - 1);
        py = Mathf.Clamp(py, 0, texH - 1);
        pixel = new Vector2(px, py);
        return true;
    }
    private void LoadDifferencePoints() {
        TextAsset jsonAsset = Resources.Load<TextAsset>("AllPoints");
        if (jsonAsset == null) {
            Debug.LogError("未找到 Resources/AllPoints.json，请使用录制功能生成。");
            return;
        }
        PointsData data = JsonUtility.FromJson<PointsData>(jsonAsset.text);
        if (data != null && data.points != null && data.points.Length == totalDifferences) {
            diffPoints = data.points;
            Debug.Log($"加载差异点成功，共 {diffPoints.Length} 个。");
        } else {
            Debug.LogError("AllPoints.json 格式错误或点数不匹配。");
        }
    }
    [Header("红圈标记")]
    public GameObject redCirclePrefab;   // 红圈预制体（从 Resources 加载或拖拽）
    public Transform leftImageParent;    // 左侧图片所在的父物体（通常是存放 RawImage 的同一层级，用于实例化红圈）
    public Transform rightImageParent;   // 右侧图片的父物体

    // 存储红圈实例，以便重置时清除
    private List<GameObject> activeRedCircles = new List<GameObject>();

    // 修改 CheckHit 方法，在命中时调用 ShowRedCircle
    private void CheckHit(Vector2 clickPixel, bool[] foundArray, string side) {
        if (diffPoints == null || foundArray == null) return;
        for (int i = 0; i < diffPoints.Length; i++) {
            if (foundArray[i]) continue;
            if (Vector2.Distance(clickPixel, diffPoints[i]) <= toleranceRadius) {
                foundArray[i] = true;
                foundCount++;
                Debug.Log($"[{side}] 命中差异点 {i + 1}，已找到 {foundCount}/{totalDifferences}");

                // 显示红圈
                ShowRedCircle(side, diffPoints[i]);

                if (foundCount >= totalDifferences)
                    GameWin();
                break;
            }
        }
    }

    // 在对应图片上显示红圈
    private void ShowRedCircle(string side, Vector2 pixelCoord) {
        // 选择目标 RawImage 和父物体
        RawImage targetImage = (side == "Left") ? leftImage : rightImage;
        Transform parent = (side == "Left") ? leftImageParent : rightImageParent;
        if (redCirclePrefab == null || parent == null) {
            Debug.LogError("红圈预制体或父物体未设置");
            return;
        }

        // 将像素坐标转换为 UI 局部坐标（相对于 targetImage 的 RectTransform）
        Vector2 localPoint = PixelToLocalPoint(pixelCoord, targetImage);

        // 实例化红圈，设置父物体为指定 parent（通常是 Canvas 下的层级，与图片平级）
        GameObject circle = Instantiate(redCirclePrefab, parent);
        RectTransform circleRect = circle.GetComponent<RectTransform>();
        circleRect.anchoredPosition = localPoint;

        // 可选：设置红圈缩放（如果需要自动适配图片缩放）
        // 由于 parent 的缩放因子可能与图片不同，需要校正。简化起见，假设父物体缩放为 1，且图片本身无额外缩放。

        activeRedCircles.Add(circle);
    }

    // 将像素坐标转换为 targetImage 的局部坐标（anchoredPosition）
    private Vector2 PixelToLocalPoint(Vector2 pixelCoord, RawImage img) {
        int texW = img.texture.width;
        int texH = img.texture.height;
        float u = pixelCoord.x / texW;
        float v = pixelCoord.y / texH;

        Rect rect = img.rectTransform.rect;
        float localX = rect.xMin + u * rect.width;
        float localY = rect.yMin + v * rect.height;
        return new Vector2(localX, localY);
    }

    private void UpdateTimerUI() {
        if (timerText != null)
            timerText.text = Mathf.CeilToInt(currentTime).ToString();
    }

    private void GameWin() {
        isGameActive = false;
        Debug.Log("胜利！");
        if (gameWinPanel) gameWinPanel.SetActive(true);
    }

    private void GameLose() {
        isGameActive = false;
        Debug.Log("失败！");
        if (gameOverPanel) gameOverPanel.SetActive(true);
    }

    public void ResetGame() {
        // 清除红圈实例
        foreach (GameObject circle in activeRedCircles) {
            if (circle != null) Destroy(circle);
        }
        activeRedCircles.Clear();

        // 原有重置逻辑...
        if (diffPoints != null) {
            leftFound = new bool[diffPoints.Length];
            rightFound = new bool[diffPoints.Length];
        }
        foundCount = 0;
        currentTime = timeLimit;
        isGameActive = true;
        UpdateTimerUI();
        if (gameOverPanel) gameOverPanel.SetActive(false);
        if (gameWinPanel) gameWinPanel.SetActive(false);
    }

#if UNITY_EDITOR
    private void SaveRecordedPoints() {
        if (recordedPoints.Count != totalDifferences) {
            Debug.LogWarning($"录制点数 {recordedPoints.Count} != 需要的 {totalDifferences}，不保存。");
            return;
        }

        PointsData data = new PointsData { points = recordedPoints.ToArray() };
        string json = JsonUtility.ToJson(data, true);
        string dirPath = Application.dataPath + "/Resources";
        if (!Directory.Exists(dirPath)) Directory.CreateDirectory(dirPath);
        string filePath = dirPath + "/AllPoints.json";
        File.WriteAllText(filePath, json);
        AssetDatabase.Refresh();
        Debug.Log($"已保存差异点到 {filePath}");
        Debug.Log($"坐标列表: {string.Join(", ", recordedPoints)}");
        recordedPoints.Clear();
    }
#endif

    [System.Serializable]
    public class PointsData {
        public Vector2[] points;
    }
}