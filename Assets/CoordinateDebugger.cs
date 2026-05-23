using UnityEngine;
using UnityEngine.UI;

public class CoordinateDebugger : MonoBehaviour {
    public RawImage leftImage;
    public RawImage rightImage;

    void Update() {
        // 实时显示鼠标指向的图片坐标（不点击）
        DebugMousePosition("Left", leftImage);
        DebugMousePosition("Right", rightImage);

        // 或者按鼠标左键时输出一次
        if (Input.GetMouseButtonDown(0)) {
            OutputClickInfo("Left", leftImage);
            OutputClickInfo("Right", rightImage);
        }
    }

    private void DebugMousePosition(string side, RawImage img) {
        if (img == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            img.rectTransform,
            Input.mousePosition,
            null,
            out Vector2 localPoint
        );

        Rect rect = img.rectTransform.rect;
        if (rect.Contains(localPoint)) {
            // 计算 UV
            float u = (localPoint.x - rect.xMin) / rect.width;
            float v = (localPoint.y - rect.yMin) / rect.height;

            // 像素坐标（纹理尺寸）
            int texW = img.texture.width;
            int texH = img.texture.height;
            int px = Mathf.FloorToInt(u * texW);
            int py = Mathf.FloorToInt(v * texH);
            px = Mathf.Clamp(px, 0, texW - 1);
            py = Mathf.Clamp(py, 0, texH - 1);
            Vector2 pixel = new Vector2(px, py);

            // 对于左侧，计算右侧镜像像素坐标（假设纹理宽度一致）
            if (side == "Left") {
                Vector2 rightPixel = new Vector2(texW - px, py);
                Debug.Log($"[{side}] 局部:{localPoint:F2}  UV:({u:F3},{v:F3})  像素:{pixel}  右侧镜像像素:{rightPixel}");
            } else {
                Debug.Log($"[{side}] 局部:{localPoint:F2}  UV:({u:F3},{v:F3})  像素:{pixel}");
            }
        }
    }

    private void OutputClickInfo(string side, RawImage img) {
        if (img == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            img.rectTransform,
            Input.mousePosition,
            null,
            out Vector2 localPoint
        );

        Rect rect = img.rectTransform.rect;
        if (rect.Contains(localPoint)) {
            float u = (localPoint.x - rect.xMin) / rect.width;
            float v = (localPoint.y - rect.yMin) / rect.height;
            // 注意：v 可能需要翻转？先不翻转，观察数值
            Debug.Log($"点击 {side} 图片: localPoint={localPoint}, uv=({u:F3},{v:F3})");
        }
    }
}