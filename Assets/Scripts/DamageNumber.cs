using UnityEngine;
using TMPro;
using System.Collections;

public class DamageNumber : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI _text;
    RectTransform _rectTransform;

    void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        if (_text == null)
            _text = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void Show(Vector3 worldPosition, int damage, Color color, float duration = 1f)
    {
        // 设置世界坐标位置（假设Canvas是World Space模式）
        _rectTransform.position = worldPosition;
        
        // 设置文本和颜色
        _text.text = damage.ToString();
        // 强制将颜色的 Alpha 值设为 1，确保淡出动画正常工作
        color.a = 1f;
        _text.color = color;
        _text.alpha = 1f;
        
        // 重置位置偏移
        Vector3 pos = _rectTransform.anchoredPosition3D;
        pos.y = 0;
        _rectTransform.anchoredPosition3D = pos;
        
        // 启动动画协程
        StartCoroutine(FloatUpCoroutine(duration));
    }

    IEnumerator FloatUpCoroutine(float duration)
    {
        float elapsed = 0f;
        float startY = _rectTransform.anchoredPosition3D.y;
        float floatDistance = 150f; // 上浮距离（像素）
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // 计算新位置（向上移动）
            Vector3 pos = _rectTransform.anchoredPosition3D;
            pos.y = startY + floatDistance * t;
            _rectTransform.anchoredPosition3D = pos;
            
            // 逐渐淡出
            _text.alpha = 1f - t;
            
            yield return null;
        }
        
        // 动画结束，回收对象
        ReturnToPool();
    }

    void ReturnToPool()
    {
        DamageNumberManager.Instance.ReturnToPool(this);
    }

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
        if (!active)
            StopAllCoroutines();
    }

    void Update()
    {
        if (Camera.main != null)
        {
            // 让文字正面朝向摄像机，同时保持文字向上方向与摄像机一致
            transform.rotation = Quaternion.LookRotation(
                Camera.main.transform.forward,   // 文字正面朝向摄像机前方
                Camera.main.transform.up        // 文字的向上方向跟随摄像机
            );
        }
    }
}