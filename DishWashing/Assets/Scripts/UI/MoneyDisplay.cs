using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面左上に所持金を表示する。
/// Wallet の MoneyChanged を聞いて、お金が変わったときだけ文字を書き換える。
/// </summary>
public class MoneyDisplay : MonoBehaviour
{
    private Text label;
    private Wallet wallet;

    /// <summary>
    /// 表示を作る。
    /// </summary>
    /// <param name="canvas">載せる Canvas</param>
    /// <param name="wallet">表示する所持金</param>
    public static MoneyDisplay Create(Canvas canvas, Wallet wallet)
    {
        Text text = UIFactory.CreateText("Money Text", canvas.transform, 56, TextAnchor.UpperLeft);

        RectTransform rect = text.rectTransform;
        // 左上を基準に置く
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(32f, -24f);
        rect.sizeDelta = new Vector2(800f, 80f);

        MoneyDisplay display = text.gameObject.AddComponent<MoneyDisplay>();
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
