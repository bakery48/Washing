using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面左上に所持金を表示する。Canvas（UI を載せる板）ごとコードで作る。
/// Wallet の MoneyChanged を聞いて、お金が変わったときだけ文字を書き換える。
/// </summary>
public class MoneyDisplay : MonoBehaviour
{
    private Text label;
    private Wallet wallet;

    /// <summary>
    /// 表示を作る。
    /// </summary>
    /// <param name="parent">親</param>
    /// <param name="wallet">表示する所持金</param>
    public static MoneyDisplay Create(Transform parent, Wallet wallet)
    {
        // Canvas：画面に重ねて UI を描く板
        GameObject canvasObject = new GameObject("UI Canvas");
        canvasObject.transform.SetParent(parent, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // 画面サイズが変わっても文字の大きさの比率が同じになるようにする（1920x1080 基準）
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // M4 でボタンを押せるようにするための部品（今は使っていない）
        canvasObject.AddComponent<GraphicRaycaster>();

        // 文字
        GameObject textObject = new GameObject("Money Text");
        textObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        // 左上を基準に置く
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(32f, -24f);
        rect.sizeDelta = new Vector2(800f, 80f);

        Text text = textObject.AddComponent<Text>();
        // Unity に最初から入っているフォント。追加のアセット取り込みが要らない
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 56;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.raycastTarget = false; // 文字がクリックを邪魔しないように

        // 床の色に埋もれないよう、黒い影を付ける
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(3f, -3f);

        MoneyDisplay display = canvasObject.AddComponent<MoneyDisplay>();
        display.label = text;
        display.wallet = wallet;
        wallet.MoneyChanged += display.OnMoneyChanged;
        display.OnMoneyChanged(wallet.Money);
        return display;
    }

    private void OnDestroy()
    {
        // 聞くのをやめておかないと、消えた後も呼ばれてエラーになる
        if (wallet != null)
        {
            wallet.MoneyChanged -= OnMoneyChanged;
        }
    }

    private void OnMoneyChanged(double money)
    {
        // N0 = 3桁ごとにカンマ、小数なし（例：12,345）
        label.text = "¥ " + money.ToString("N0");
    }
}
