using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// UI の部品（Canvas、文字、ボタン）をコードで作る道具。
/// エディタで UI を組まずに済むよう、ここにまとめている。
/// </summary>
public static class UIFactory
{
    private static Font cachedFont;

    /// <summary>
    /// 日本語が出せるフォント。Windows に入っているフォントを使い、無ければ Unity 内蔵のフォントにする。
    /// </summary>
    public static Font GetFont()
    {
        if (cachedFont == null)
        {
            // 先に書いたものから順に探す（Windows の日本語フォント）
            string[] names = { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS Gothic" };
            cachedFont = Font.CreateDynamicFontFromOSFont(names, 32);
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }
        return cachedFont;
    }

    /// <summary>
    /// 画面に重ねて UI を描く板（Canvas）を作る。1920x1080 基準で、画面サイズに合わせて拡大縮小する。
    /// </summary>
    public static Canvas CreateCanvas(Transform parent)
    {
        GameObject canvasObject = new GameObject("UI Canvas");
        canvasObject.transform.SetParent(parent, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // ボタンをクリックできるようにするための部品
        canvasObject.AddComponent<GraphicRaycaster>();

        EnsureEventSystem();
        return canvas;
    }

    /// <summary>
    /// ボタンのクリックを UI に届ける EventSystem が無ければ作る。
    /// 新 Input System を使っているので、入力の受け口は InputSystemUIInputModule にする。
    /// </summary>
    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;

        GameObject eventSystemObject = new GameObject("EventSystem");
        EventSystem eventSystem = eventSystemObject.AddComponent<EventSystem>();
        // キーボードでボタンを選んだり押したりする機能を切る。
        // 切らないと、クリックしたボタンが選ばれたまま残り、スペースキー（左手）でそのボタンが押されてしまう
        eventSystem.sendNavigationEvents = false;
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    /// <summary>
    /// 文字を作る。
    /// </summary>
    public static Text CreateText(string name, Transform parent, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        textObject.AddComponent<RectTransform>();

        Text text = textObject.AddComponent<Text>();
        text.font = GetFont();
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false; // 文字がクリックを邪魔しないように

        // 床の色に埋もれないよう、黒い影を付ける
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);

        return text;
    }

    /// <summary>
    /// ボタンを作る。中の文字は戻り値の label で書き換える。
    /// </summary>
    public static Button CreateButton(string name, Transform parent, Vector2 size, out Text label)
    {
        GameObject buttonObject = new GameObject(name);
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.AddComponent<RectTransform>();
        rect.sizeDelta = size;

        // ボタンの背景（画像なしの単色の四角）
        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.15f, 0.2f, 0.28f, 0.92f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        // 押せないとき（お金が足りない、最大レベル）は暗くする
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        button.colors = colors;

        // レイアウト（縦並び）で使う大きさ
        LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
        layout.preferredWidth = size.x;
        layout.preferredHeight = size.y;

        label = CreateText("Label", buttonObject.transform, 24, TextAnchor.MiddleLeft);
        RectTransform labelRect = label.rectTransform;
        // ボタンいっぱいに広げ、左右に余白を取る
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 4f);
        labelRect.offsetMax = new Vector2(-16f, -4f);

        return button;
    }
}
