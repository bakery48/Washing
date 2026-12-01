using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 水切りラック。きれいな皿を置く（手から離して少し待つ）とお金が入り、
/// その皿は汚れた状態に戻って皿の山の上に落ちてくる（＝新しい汚れた皿が出る）。
/// 金額は汚れの種類で変わる（油汚れは高い）。新しい汚れの種類はランダムに決まる。
///
/// 皿を壊して作り直すのではなく同じ皿を使い回すので、オブジェクトプールと同じ効果がある。
/// 汚れた皿を置いても何も起きない。
/// </summary>
public class Rack : MonoBehaviour
{
    private Wallet wallet;

    // ラックの判定の中にいる皿と、手から離れてきれいな状態で置かれている時間
    private readonly Dictionary<Dish, float> dishesInside = new Dictionary<Dish, float>();

    // FixedUpdate のたびに new しないよう使い回すリスト
    private readonly List<Dish> work = new List<Dish>();

    /// <summary>
    /// ラックを組み立てる。
    /// </summary>
    /// <param name="parent">親</param>
    /// <param name="position">床の上の中心位置</param>
    /// <param name="width">幅(m)（左右）</param>
    /// <param name="depth">奥行き(m)（前後）</param>
    /// <param name="material">見た目</param>
    /// <param name="wallet">お金を入れる先</param>
    public static Rack Create(Transform parent, Vector3 position, float width, float depth, Material material, Wallet wallet)
    {
        const float baseThickness = 0.02f;
        const float rimHeight = 0.05f;   // 縁を低くして、投げ入れても入りやすく、取り出しやすくする
        const float rimThickness = 0.02f;
        const float zoneHeight = 0.3f;   // 判定の高さ。皿が斜めに立てかかっていても入るように

        GameObject root = new GameObject("Rack");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        Transform t = root.transform;

        PrimitiveBuilder.CreateBox("Base", t, new Vector3(0f, baseThickness * 0.5f, 0f), new Vector3(width, baseThickness, depth), material);

        float rimY = baseThickness + rimHeight * 0.5f;
        float sideX = width * 0.5f - rimThickness * 0.5f;
        float sideZ = depth * 0.5f - rimThickness * 0.5f;
        PrimitiveBuilder.CreateBox("Rim Left", t, new Vector3(-sideX, rimY, 0f), new Vector3(rimThickness, rimHeight, depth), material);
        PrimitiveBuilder.CreateBox("Rim Right", t, new Vector3(sideX, rimY, 0f), new Vector3(rimThickness, rimHeight, depth), material);
        PrimitiveBuilder.CreateBox("Rim Front", t, new Vector3(0f, rimY, -sideZ), new Vector3(width, rimHeight, rimThickness), material);
        PrimitiveBuilder.CreateBox("Rim Back", t, new Vector3(0f, rimY, sideZ), new Vector3(width, rimHeight, rimThickness), material);

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, baseThickness + zoneHeight * 0.5f, 0f);
        trigger.size = new Vector3(width, zoneHeight, depth);

        Rack rack = root.AddComponent<Rack>();
        rack.wallet = wallet;
        return rack;
    }

    private void OnTriggerEnter(Collider other)
    {
        Dish dish = other.GetComponentInParent<Dish>();
        if (dish != null && !dishesInside.ContainsKey(dish))
        {
            dishesInside.Add(dish, 0f);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Dish dish = other.GetComponentInParent<Dish>();
        if (dish != null)
        {
            dishesInside.Remove(dish);
        }
    }

    private void FixedUpdate()
    {
        // Dictionary は回している最中に中身を書き換えられないので、いったんリストに写す
        work.Clear();
        work.AddRange(dishesInside.Keys);

        foreach (Dish dish in work)
        {
            if (dish == null)
            {
                dishesInside.Remove(dish);
                continue;
            }

            // きれいで、手から離れているときだけ時間を数える
            if (!dish.IsClean || dish.IsHeld)
            {
                dishesInside[dish] = 0f;
                continue;
            }

            float time = dishesInside[dish] + Time.fixedDeltaTime;
            if (time < GameBalance.RackSettleSeconds)
            {
                dishesInside[dish] = time;
                continue;
            }

            // 置けた：洗う前の汚れの種類に応じたお金を入れて、皿を新しい汚れで山に戻す
            dishesInside.Remove(dish);
            if (wallet != null)
            {
                wallet.Add(CleaningRules.Reward(dish.DirtType));
            }
            dish.ResetAsDirty(CleaningRules.RollDirtType(Random.value));
        }
    }
}
