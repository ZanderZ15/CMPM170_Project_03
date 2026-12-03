using UnityEngine;
using UnityEngine.UI;

public class ControlsHUD : MonoBehaviour
{
    [SerializeField] string controlsText = "WASD - Move / Click - Shoot / Z - Toggle direction/cursor aiming / Space - Swap weapons";
    [SerializeField] int fontSize = 24;
    [SerializeField] float bottomPadding = 24f;
    [SerializeField] Color textColor = new Color(1f, 1f, 1f, 0.75f);

    void Start()
    {
        GameObject canvasGo = new GameObject("ControlsCanvas");
        canvasGo.transform.SetParent(transform, false);

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textGo = new GameObject("ControlsText");
        textGo.transform.SetParent(canvasGo.transform, false);

        Text label = textGo.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = controlsText;
        label.fontSize = fontSize;
        label.alignment = TextAnchor.LowerCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.color = textColor;
        label.raycastTarget = false;

        RectTransform rt = label.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, bottomPadding);
        rt.sizeDelta = new Vector2(1800f, 60f);
    }
}
