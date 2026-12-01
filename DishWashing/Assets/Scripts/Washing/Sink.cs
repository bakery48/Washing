using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// シンク。汚れの落とし方は「浸け置き＋こする」の両方（開発者と決定済み）。
/// ・水に浸かっている皿は、時間でゆっくり汚れが落ちる（浸け置き）
/// ・シンクの上で皿を持って動かすと、動かした距離に応じて速く落ちる（こする）
///
/// 判定は、シンクの内側に置いた「見えない箱」（トリガー）で行う。
/// トリガーは物を跳ね返さず、「入った」「出た」だけを知らせてくれるコライダー。
/// </summary>
public class Sink : MonoBehaviour
{
    /// <summary>この高さ（ワールド座標）より下にある皿は「水に浸かっている」とみなす</summary>
    public float waterLevel;

    // 今シンクの判定の中にいる皿
    private readonly HashSet<Dish> dishesInside = new HashSet<Dish>();

    /// <summary>
    /// シンクを組み立てる。
    /// </summary>
    /// <param name="parent">親</param>
    /// <param name="position">床の上の中心位置</param>
    /// <param name="innerWidth">内側の幅(m)（左右）</param>
    /// <param name="innerDepth">内側の奥行き(m)（前後）</param>
    /// <param name="wallHeight">壁の高さ(m)</param>
    /// <param name="wallMaterial">壁の見た目</param>
    /// <param name="waterMaterial">内側の底（水）の見た目</param>
    public static Sink Create(Transform parent, Vector3 position, float innerWidth, float innerDepth, float wallHeight,
        Material wallMaterial, Material waterMaterial)
    {
        const float wall = 0.03f;          // 壁と底の厚み
        const float scrubZoneHeight = 0.8f; // こする判定の高さ。持ったまま底まで下げなくてもこすれるよう、縁より上まで取る

        GameObject root = new GameObject("Sink");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        Transform t = root.transform;

        float outerWidth = innerWidth + wall * 2f;
        float outerDepth = innerDepth + wall * 2f;
        float wallCenterY = wall + wallHeight * 0.5f;

        // 底。水色にして「水が張ってある」ことを表す（透明な水の表現は後回し）
        PrimitiveBuilder.CreateBox("Bottom (Water)", t, new Vector3(0f, wall * 0.5f, 0f),
            new Vector3(outerWidth, wall, outerDepth), waterMaterial);

        // 四方の壁
        float sideX = innerWidth * 0.5f + wall * 0.5f;
        float sideZ = innerDepth * 0.5f + wall * 0.5f;
        PrimitiveBuilder.CreateBox("Wall Left", t, new Vector3(-sideX, wallCenterY, 0f), new Vector3(wall, wallHeight, outerDepth), wallMaterial);
        PrimitiveBuilder.CreateBox("Wall Right", t, new Vector3(sideX, wallCenterY, 0f), new Vector3(wall, wallHeight, outerDepth), wallMaterial);
        PrimitiveBuilder.CreateBox("Wall Front", t, new Vector3(0f, wallCenterY, -sideZ), new Vector3(innerWidth, wallHeight, wall), wallMaterial);
        PrimitiveBuilder.CreateBox("Wall Back", t, new Vector3(0f, wallCenterY, sideZ), new Vector3(innerWidth, wallHeight, wall), wallMaterial);

        // 判定用のトリガー（内側全体、縁より上まで）
        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, wall + scrubZoneHeight * 0.5f, 0f);
        trigger.size = new Vector3(innerWidth, scrubZoneHeight, innerDepth);

        Sink sink = root.AddComponent<Sink>();
        // 水面は壁の高さの 7 割（底に寝かせた皿や、斜めに沈んだ皿が浸かる高さ）
        sink.waterLevel = position.y + wall + wallHeight * 0.7f;
        return sink;
    }

    private void OnTriggerEnter(Collider other)
    {
        Dish dish = other.GetComponentInParent<Dish>();
        if (dish != null)
        {
            dishesInside.Add(dish);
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
        float dt = Time.fixedDeltaTime;

        foreach (Dish dish in dishesInside)
        {
            if (dish == null || dish.IsClean) continue;

            float amount = 0f;

            // 浸け置き：水面より下にあれば、時間で落ちる
            if (dish.Body.position.y < waterLevel)
            {
                amount += GameBalance.SoakCleanPerSecond * dt;
            }

            // こする：持ったまま動かしていれば、動かした距離（速さ×時間）に応じて落ちる
            if (dish.IsHeld)
            {
                float speed = Mathf.Min(dish.Body.linearVelocity.magnitude, GameBalance.ScrubMaxSpeed);
                amount += GameBalance.ScrubCleanPerMeter * speed * dt;
            }

            dish.Clean(amount);
        }
    }
}
