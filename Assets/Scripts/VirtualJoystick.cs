using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour
{
    // 静态单例实例属性，允许外部访问但只能在类内部或通过 Awake 设置
    public static VirtualJoystick Instance { get; private set; }

    // 序列化字段：在 Inspector 面板中显示和编辑
    [Header("References")]
    [SerializeField] private GameObject joystickPrefab;   // 摇杆预制体引用
    [SerializeField] private Canvas parentCanvas;          // 父级 Canvas 引用

    [Header("Settings")]
    [SerializeField] private float maxRadius = 100f;       // 摇杆最大拖拽半径

    // 运行时创建的摇杆对象及其组件引用
    private GameObject currentJoystick;                    // 当前激活的摇杆游戏对象
    private RectTransform backgroundRect;                  // 摇杆背景的 RectTransform 组件
    private RectTransform handleRect;                      // 摇杆手柄的 RectTransform 组件
    private Vector2 startTouchPosition;                    // 触摸起始位置（屏幕坐标）
    private Vector2 inputDirection;                        // 归一化后的输入方向向量
    private float effectiveMaxRadius;                      // 根据 Canvas 缩放因子计算后的实际最大半径

    // 公共属性：供其他脚本读取当前输入方向
    public Vector2 InputDirection => inputDirection;

    // Awake 在游戏启动时调用，用于单例初始化
    void Awake()
    {
        // 检查是否已存在实例，若存在且不是当前对象，则销毁当前对象（防止重复创建单例）
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        // 将当前对象设置为单例实例
        Instance = this;
    }

    // Update 每帧调用，处理编辑器输入和移动设备触摸输入
    void Update()
    {
        // 在 Unity 编辑器或独立运行时，使用鼠标模拟触摸输入
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleEditorInput();
#endif

        // 检查是否有触摸输入
        if (Input.touchCount > 0)
        {
            // 获取第一个触摸点
            Touch touch = Input.GetTouch(0);

            // 根据触摸阶段分别处理
            switch (touch.phase)
            {
                case TouchPhase.Began:                       // 触摸开始
                    OnTouchBegan(touch);
                    break;
                case TouchPhase.Moved:                      // 触摸移动
                case TouchPhase.Stationary:                 // 触摸保持不动
                    OnTouchMoved(touch);
                    break;
                case TouchPhase.Ended:                       // 触摸结束
                case TouchPhase.Canceled:                   // 触摸被取消
                    OnTouchEnded(touch);
                    break;
            }
        }
    }

    // 处理触摸开始事件
    void OnTouchBegan(Touch touch)
    {
        // 检查触摸点是否在 UI 元素上，如果是则忽略（防止与 UI 冲突）
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
            return;

        // 在触摸位置创建摇杆
        CreateJoystick(touch.position);
    }

    // 处理触摸移动事件
    void OnTouchMoved(Touch touch)
    {
        // 更新摇杆手柄位置
        UpdateJoystick(touch.position);
    }

    // 处理触摸结束事件
    void OnTouchEnded(Touch touch)
    {
        // 销毁摇杆
        DestroyJoystick();
    }

    // 在指定屏幕位置创建虚拟摇杆
    public void CreateJoystick(Vector2 screenPosition)
    {
        // 如果已存在摇杆，先销毁（防止重复创建）
        if (currentJoystick != null)
            DestroyJoystick();

        // 检查预制体和 Canvas 引用是否有效
        if (joystickPrefab == null || parentCanvas == null)
            return;

        // 实例化摇杆预制体并设置为 Canvas 的子对象
        currentJoystick = Instantiate(joystickPrefab, parentCanvas.transform);
        // 获取摇杆背景的 RectTransform 组件
        backgroundRect = currentJoystick.GetComponent<RectTransform>();

        // 安全检查：确保背景存在且有子对象（手柄）
        if (backgroundRect == null || backgroundRect.childCount == 0)
            return;

        // 获取摇杆手柄的 RectTransform 组件（第一个子对象）
        handleRect = backgroundRect.GetChild(0).GetComponent<RectTransform>();

        // 获取 Canvas 的 RectTransform 组件
        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        // 根据 Canvas 渲染模式确定是否需要世界相机
        Camera worldCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : parentCanvas.worldCamera;

        // 将屏幕坐标转换为 Canvas 局部坐标
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPosition, worldCam, out Vector2 localPos);

        // 设置摇杆背景的锚点位置为触摸位置
        backgroundRect.anchoredPosition = localPos;

        // 初始化手柄位置为摇杆中心
        if (handleRect != null)
            handleRect.anchoredPosition = Vector2.zero;

        // 根据 Canvas 缩放因子计算实际最大半径（确保不同分辨率下视觉大小一致）
        float canvasScale = parentCanvas.scaleFactor;
        effectiveMaxRadius = maxRadius * canvasScale;

        // 记录触摸起始位置和初始输入方向
        startTouchPosition = screenPosition;
        inputDirection = Vector2.zero;
    }

    // 根据当前触摸位置更新摇杆手柄位置
    public void UpdateJoystick(Vector2 currentPosition)
    {
        // 安全检查：确保摇杆和相关组件存在
        if (currentJoystick == null || handleRect == null || backgroundRect == null)
            return;

        // 获取 Canvas 的 RectTransform 和世界相机
        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        Camera worldCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : parentCanvas.worldCamera;

        // 将当前屏幕坐标转换为 Canvas 局部坐标
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, currentPosition, worldCam, out Vector2 localCur);

        // 计算手柄相对摇杆中心的偏移量
        Vector2 deltaLocal = localCur - backgroundRect.anchoredPosition;
        // 限制偏移量在最大半径范围内
        deltaLocal = Vector2.ClampMagnitude(deltaLocal, effectiveMaxRadius);

        // 更新手柄的局部位置
        handleRect.anchoredPosition = deltaLocal;
        // 计算并存储归一化后的输入方向（范围 -1 到 1）
        inputDirection = deltaLocal / effectiveMaxRadius;
    }

    // 销毁当前虚拟摇杆
    public void DestroyJoystick()
    {
        // 检查摇杆是否存在
        if (currentJoystick != null)
        {
            // 销毁摇杆游戏对象
            Destroy(currentJoystick);
            // 清空引用
            currentJoystick = null;
            backgroundRect = null;
            handleRect = null;
        }

        // 重置输入方向为零向量
        inputDirection = Vector2.zero;
    }

    // 编辑器/独立运行时使用鼠标模拟触摸输入的处理方法
#if UNITY_EDITOR || UNITY_STANDALONE
    void HandleEditorInput()
    {
        // 鼠标按下
        if (Input.GetMouseButtonDown(0))
        {
            // 检查鼠标位置是否在 UI 元素上
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
            // 在鼠标位置创建摇杆
            CreateJoystick(Input.mousePosition);
        }
        // 鼠标保持按下（拖拽中）
        else if (Input.GetMouseButton(0))
        {
            // 更新摇杆
            UpdateJoystick(Input.mousePosition);
        }
        // 鼠标释放
        else if (Input.GetMouseButtonUp(0))
        {
            // 销毁摇杆
            DestroyJoystick();
        }
    }
#endif
}
