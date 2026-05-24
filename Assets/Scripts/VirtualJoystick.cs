using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour
{
    public static VirtualJoystick Instance { get; private set; }

    [Header("References")]
    [SerializeField] private GameObject joystickPrefab;
    [SerializeField] private Canvas parentCanvas;

    [Header("Settings")]
    [SerializeField] private float maxRadius = 100f;

    private GameObject currentJoystick;
    private RectTransform backgroundRect;
    private RectTransform handleRect;
    private Vector2 startTouchPosition;
    private Vector2 inputDirection;

    public Vector2 InputDirection => inputDirection;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleEditorInput();
#endif

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    OnTouchBegan(touch);
                    break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    OnTouchMoved(touch);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    OnTouchEnded(touch);
                    break;
            }
        }
    }

    void OnTouchBegan(Touch touch)
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
            return;

        CreateJoystick(touch.position);
    }

    void OnTouchMoved(Touch touch)
    {
        UpdateJoystick(touch.position);
    }

    void OnTouchEnded(Touch touch)
    {
        DestroyJoystick();
    }

    /// <summary>
    /// 在指定屏幕坐标创建摇杆。
    /// 坐标转换关键点：
    /// 1. 使用 RectTransformUtility.ScreenPointToLocalPointInRectangle 将屏幕坐标转换为 Canvas 局部坐标
    /// 2. 对于 Screen Space Overlay 模式，worldCamera 传 null
    /// 3. 对于 Screen Space Camera 模式，传入 Canvas 的 worldCamera
    /// 4. 背景的 anchoredPosition 直接使用转换后的局部坐标
    /// </summary>
    public void CreateJoystick(Vector2 screenPosition)
    {
        if (currentJoystick != null)
            DestroyJoystick();

        if (joystickPrefab == null || parentCanvas == null)
            return;

        currentJoystick = Instantiate(joystickPrefab, parentCanvas.transform);
        backgroundRect = currentJoystick.GetComponent<RectTransform>();

        if (backgroundRect == null || backgroundRect.childCount == 0)
            return;

        handleRect = backgroundRect.GetChild(0).GetComponent<RectTransform>();

        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        Camera worldCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : parentCanvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPosition, worldCam, out Vector2 localPos);

        backgroundRect.anchoredPosition = localPos;

        if (handleRect != null)
            handleRect.anchoredPosition = Vector2.zero;

        startTouchPosition = screenPosition;
        inputDirection = Vector2.zero;
    }

    /// <summary>
    /// 更新摇杆手柄位置。
    /// 坐标转换关键点：
    /// 1. 将当前触摸位置转换为 Canvas 局部坐标
    /// 2. 计算相对于背景中心的偏移量 deltaLocal = localCur - backgroundRect.anchoredPosition
    /// 3. 由于 anchoredPosition 已经是局部坐标，deltaLocal 自动适应 Canvas 缩放
    /// 4. 使用 Canvas 的 localScale.x 作为缩放因子来调整 maxRadius，以保持物理手感一致
    /// </summary>
    public void UpdateJoystick(Vector2 currentPosition)
    {
        if (currentJoystick == null || handleRect == null || backgroundRect == null)
            return;

        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        Camera worldCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : parentCanvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, currentPosition, worldCam, out Vector2 localCur);

        Vector2 deltaLocal = localCur - backgroundRect.anchoredPosition;

        float scaleFactor = canvasRect.localScale.x;
        float scaledRadius = maxRadius * scaleFactor;
        deltaLocal = Vector2.ClampMagnitude(deltaLocal, scaledRadius);

        handleRect.anchoredPosition = deltaLocal;
        inputDirection = deltaLocal / scaledRadius;
    }

    public void DestroyJoystick()
    {
        if (currentJoystick != null)
        {
            Destroy(currentJoystick);
            currentJoystick = null;
            backgroundRect = null;
            handleRect = null;
        }

        inputDirection = Vector2.zero;
    }

#if UNITY_EDITOR || UNITY_STANDALONE
    void HandleEditorInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
            CreateJoystick(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0))
        {
            UpdateJoystick(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(0))
        {
            DestroyJoystick();
        }
    }
#endif
}
