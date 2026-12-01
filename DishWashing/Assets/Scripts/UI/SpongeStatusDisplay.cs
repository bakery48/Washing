using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 所持金の下に、スポンジに残っている洗剤の量を表示する。
/// 空になったら、補充の仕方を赤い文字で知らせる。
/// </summary>
public class SpongeStatusDisplay : MonoBehaviour
{
    private Text label;
    private SpongeState state;

    /// <summary>
    /// 表示を作る。
    /// </summary>
    public static SpongeStatusDisplay Create(Canvas canvas, SpongeState state)
    {
        Text text = UIFactory.CreateText("Sponge Status Text", canvas.transform, 32, TextAnchor.UpperLeft);

        RectTransform rect = text.rectTransform;
        // 左上、所持金のすぐ下に置く
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(32f, -100f);
        rect.sizeDelta = new Vector2(900f, 50f);

        SpongeStatusDisplay display = text.gameObject.AddComponent<SpongeStatusDisplay>();
        display.label = text;
        display.state = state;
        state.Changed += display.Refresh;
        display.Refresh();
        return display;
    }

    private void OnDestroy()
    {
        if (state != null)
        {
            state.Changed -= Refresh;
        }
    }

    private void Refresh()
    {
        if (state.Charges <= 0)
        {
            label.text = "洗剤がない！ スポンジを緑のボトルに近づけて補充";
            label.color = new Color(1f, 0.45f, 0.4f);
        }
        else
        {
            label.text = "スポンジの洗剤：あと " + state.Charges + " / " + state.Capacity + " 枚分";
            label.color = Color.white;
        }
    }
}
