using UnityEngine;
using UnityEngine.UI;

// Bottom-of-screen controls bar.
public class KeybindUI : MonoBehaviour
{
    const string KeyColor = "#33E6FF";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindFirstObjectByType<KeybindUI>() == null)
            new GameObject("KeybindUI").AddComponent<KeybindUI>();
    }

    void Awake()
    {
        Build();
    }

    void Build()
    {
        // canvas
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // dark strip along the bottom
        GameObject bar = new GameObject("Bar");
        bar.transform.SetParent(transform, false);

        Image bg = bar.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        bg.raycastTarget = false;

        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.sizeDelta = new Vector2(0f, 48f);
        barRect.anchoredPosition = Vector2.zero;

        // text
        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(bar.transform, false);

        Text text = textGo.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 1f, 1f, 0.85f);
        text.raycastTarget = false;
        text.supportRichText = true;
        text.text =
            "Movement - " + Key("W A S D") + "          |          " +
            "Click - " + Key("Shoot") + "          |          " +
            "Aim Change - " + Key("Z") + "          |          " +
            "Weapon Swap - " + Key("Space");

        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    static string Key(string s)
    {
        return "<color=" + KeyColor + ">" + s + "</color>";
    }
}