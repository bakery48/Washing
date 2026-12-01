using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面右上の強化ボタンの一覧。UpgradeTable.All の順に縦に並べる。
/// お金や強化レベルが変わるたびに、各ボタンの文字と押せるかどうかを更新する。
/// </summary>
public class UpgradePanel : MonoBehaviour
{
    private Upgrades upgrades;
    private Wallet wallet;

    // ボタンと文字を、UpgradeTable.All と同じ順番で持つ
    private Button[] buttons;
    private Text[] labels;

    /// <summary>
    /// パネルを作る。
    /// </summary>
    public static UpgradePanel Create(Canvas canvas, Upgrades upgrades, Wallet wallet)
    {
        // 右上に置く、縦並びの入れ物
        GameObject panelObject = new GameObject("Upgrade Panel");
        panelObject.transform.SetParent(canvas.transform, false);

        RectTransform rect = panelObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-24f, -24f);

        // 子を上から順に並べる
        VerticalLayoutGroup layout = panelObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperRight;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // 中身の量に合わせて入れ物の大きさを自動で変える
        ContentSizeFitter fitter = panelObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Text title = UIFactory.CreateText("Title", panelObject.transform, 34, TextAnchor.MiddleLeft);
        title.text = "強化";
        LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredWidth = 400f;
        titleLayout.preferredHeight = 48f;

        UpgradePanel panel = panelObject.AddComponent<UpgradePanel>();
        panel.upgrades = upgrades;
        panel.wallet = wallet;

        int count = UpgradeTable.All.Length;
        panel.buttons = new Button[count];
        panel.labels = new Text[count];

        for (int i = 0; i < count; i++)
        {
            UpgradeId id = UpgradeTable.All[i].Id;
            panel.buttons[i] = UIFactory.CreateButton("Upgrade " + id, panelObject.transform,
                new Vector2(400f, 80f), out panel.labels[i]);

            // ボタンを押したら買う。id をそのまま使うと全部同じ値になるので、ループ内の変数に入れてから渡している
            panel.buttons[i].onClick.AddListener(() => panel.OnClickBuy(id));
        }

        wallet.MoneyChanged += panel.OnMoneyChanged;
        upgrades.Changed += panel.OnUpgradeChanged;
        panel.Refresh();
        return panel;
    }

    private void OnDestroy()
    {
        if (wallet != null) wallet.MoneyChanged -= OnMoneyChanged;
        if (upgrades != null) upgrades.Changed -= OnUpgradeChanged;
    }

    private void OnClickBuy(UpgradeId id)
    {
        // 成功するとお金と強化レベルが変わり、イベント経由で Refresh が呼ばれる
        upgrades.TryBuy(id, wallet);

        // 押したボタンが「選ばれた状態」で残らないようにする（スペースキーで押されてしまうのを防ぐ）
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void OnMoneyChanged(double money)
    {
        Refresh();
    }

    private void OnUpgradeChanged(UpgradeId id)
    {
        Refresh();
    }

    /// <summary>全部のボタンの文字と、押せるかどうかを今の状態に合わせる</summary>
    private void Refresh()
    {
        for (int i = 0; i < UpgradeTable.All.Length; i++)
        {
            UpgradeDefinition definition = UpgradeTable.All[i];
            int level = upgrades.GetLevel(definition.Id);
            string current = definition.GetLevelName(level);

            // 1行目：名前と説明、2行目：今 → 次 と価格
            string line1 = definition.Name + "  <size=20>" + definition.Description + "</size>";
            string line2;
            if (upgrades.IsMaxed(definition.Id))
            {
                line2 = current + "（最大）";
            }
            else
            {
                string next = definition.GetLevelName(level + 1);
                line2 = current + " → " + next + "    ¥ " + upgrades.GetCost(definition.Id).ToString("N0");
            }

            labels[i].text = line1 + "\n" + line2;
            buttons[i].interactable = upgrades.CanBuy(definition.Id, wallet);
        }
    }
}
