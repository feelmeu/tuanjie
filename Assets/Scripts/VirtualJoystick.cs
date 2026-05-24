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
    private float effectiveMaxRadius;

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

        float canvasScale = parentCanvas.scaleFactor;
        effectiveMaxRadius = maxRadius * canvasScale;

        startTouchPosition = screenPosition;
        inputDirection = Vector2.zero;
    }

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
        deltaLocal = Vector2.ClampMagnitude(deltaLocal, effectiveMaxRadius);

        handleRect.anchoredPosition = deltaLocal;
        inputDirection = deltaLocal / effectiveMaxRadius;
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
