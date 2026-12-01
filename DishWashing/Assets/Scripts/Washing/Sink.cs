using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// シンク。汚れの落とし方は「浸け置き＋こする」の両方（開発者と決定済み）。
/// ・水に浸かっている皿は、時間でゆっくり汚れが落ちる（浸け置き）
/// ・シンクの上で皿を持って動かすと、動かした距離に応じて速く落ちる（こする）
/// 落ちる速さは、汚れの種類と強化（道具・洗剤）で変わる。計算は CleaningRules にある。
///
/// 判定は、シンクの内側に置いた「見えない箱」（トリガー）で行う。
/// トリガーは物を跳ね返さず、「入った」「出た」だけを知らせてくれるコライダー。
///
/// 「シンク」の強化を買うと、壁を外側に動かして広くなる。
/// </summary>
public class Sink : MonoBehaviour
{
    private const float Wall = 0.03f;            // 壁と底の厚み
    private const float ScrubZoneHeight = 0.8f;  // こする判定の高さ。持ったまま底まで下げなくてもこすれるよう、縁より上まで取る
    private const float WaterLevelRatio = 0.7f;  // 水面の高さ（壁の高さに対する割合）

    /// <summary>この高さ（ワールド座標）より下にある皿は「水に浸かっている」とみなす</summary>
    public float waterLevel;

    // 今シンクの判定の中にいる皿
    private readonly HashSet<Dish> dishesInside = new HashSet<Dish>();

    private Upgrades upgrades;
    private float wallHeight;

    // 広さを変えるときに動かす部品
    private Transform bottom;
    private Transform wallLeft;
    private Transform wallRight;
    private Transform wallFront;
    private Transform wallBack;
    private Transform waterSurface;
    private BoxCollider trigger;

    /// <summary>
    /// シンクを組み立てる。広さは強化のレベルに合わせて GameBalance から決まる。
    /// </summary>
    /// <param name="parent">親</param>
    /// <param name="position">床の上の中心位置</param>
    /// <param name="wallHeight">壁の高さ(m)</param>
    /// <param name="wallMaterial">壁と底の見た目</param>
    /// <param name="waterMaterial">水面の見た目の元。色はそのままで、半透明にして使う</param>
    /// <param name="upgrades">強化の状態（道具・洗剤・シンクの広さを読む）</param>
    public static Sink Create(Transform parent, Vector3 position, float wallHeight,
        Material wallMaterial, Material waterMaterial, Upgrades upgrades)
    {
        GameObject root = new GameObject("Sink");
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        Transform t = root.transform;

        Sink sink = root.AddComponent<Sink>();
        sink.upgrades = upgrades;
        sink.wallHeight = wallHeight;
        sink.waterLevel = position.y + Wall + wallHeight * WaterLevelRatio;

        // 部品を作る。位置と大きさは ApplySize でまとめて決めるので、ここでは仮の値
        sink.bottom = PrimitiveBuilder.CreateBox("Bottom", t, Vector3.zero, Vector3.one, wallMaterial).transform;
        sink.wallLeft = PrimitiveBuilder.CreateBox("Wall Left", t, Vector3.zero, Vector3.one, wallMaterial).transform;
        sink.wallRight = PrimitiveBuilder.CreateBox("Wall Right", t, Vector3.zero, Vector3.one, wallMaterial).transform;
        sink.wallFront = PrimitiveBuilder.CreateBox("Wall Front", t, Vector3.zero, Vector3.one, wallMaterial).transform;
        sink.wallBack = PrimitiveBuilder.CreateBox("Wall Back", t, Vector3.zero, Vector3.one, wallMaterial).transform;

        // 水面（仮の見た目）。当たり判定なしの薄い半透明の板を水面の高さに置く。
        // 水面より下にある皿は、水の色越しに少し青っぽく見える
        GameObject water = PrimitiveBuilder.CreateBox("Water Surface", t, Vector3.zero, Vector3.one,
            CreateWaterMaterial(waterMaterial), false);
        // 水面が影を落とすと底が暗くなりすぎるので、影は出さない
        water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        sink.waterSurface = water.transform;

        sink.trigger = root.AddComponent<BoxCollider>();
        sink.trigger.isTrigger = true;

        sink.ApplySize();
        upgrades.Changed += sink.OnUpgradeChanged;
        return sink;
    }

    private void OnDestroy()
    {
        if (upgrades != null)
        {
            upgrades.Changed -= OnUpgradeChanged;
        }
    }

    private void OnUpgradeChanged(UpgradeId id)
    {
        if (id == UpgradeId.Sink)
        {
            ApplySize();
        }
    }

    /// <summary>強化レベルに合わせて、壁・底・水面・判定の位置と大きさを決める</summary>
    private void ApplySize()
    {
        int level = Mathf.Min(upgrades.GetLevel(UpgradeId.Sink), GameBalance.SinkWidth.Length - 1);
        float innerWidth = GameBalance.SinkWidth[level];
        float innerDepth = GameBalance.SinkDepth[level];

        float outerWidth = innerWidth + Wall * 2f;
        float outerDepth = innerDepth + Wall * 2f;
        float wallCenterY = Wall + wallHeight * 0.5f;
        float sideX = innerWidth * 0.5f + Wall * 0.5f;
        float sideZ = innerDepth * 0.5f + Wall * 0.5f;

        SetBox(bottom, new Vector3(0f, Wall * 0.5f, 0f), new Vector3(outerWidth, Wall, outerDepth));
        SetBox(wallLeft, new Vector3(-sideX, wallCenterY, 0f), new Vector3(Wall, wallHeight, outerDepth));
        SetBox(wallRight, new Vector3(sideX, wallCenterY, 0f), new Vector3(Wall, wallHeight, outerDepth));
        SetBox(wallFront, new Vector3(0f, wallCenterY, -sideZ), new Vector3(innerWidth, wallHeight, Wall));
        SetBox(wallBack, new Vector3(0f, wallCenterY, sideZ), new Vector3(innerWidth, wallHeight, Wall));
        SetBox(waterSurface, new Vector3(0f, Wall + wallHeight * WaterLevelRatio, 0f), new Vector3(innerWidth, 0.004f, innerDepth));

        trigger.center = new Vector3(0f, Wall + ScrubZoneHeight * 0.5f, 0f);
        trigger.size = new Vector3(innerWidth, ScrubZoneHeight, innerDepth);
    }

    private static void SetBox(Transform box, Vector3 localPosition, Vector3 size)
    {
        box.localPosition = localPosition;
        box.localScale = size;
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
        float scrubMultiplier = CleaningRules.ScrubMultiplier(upgrades);

        foreach (Dish dish in dishesInside)
        {
            if (dish == null || dish.IsClean) continue;

            // 汚れの種類による落ちやすさ（油は洗剤がないとほぼ落ちない）
            float dirtMultiplier = CleaningRules.DirtMultiplier(dish.DirtType, upgrades);
            float amount = 0f;

            // 浸け置き：水面より下にあれば、時間で落ちる
            if (dish.Body.position.y < waterLevel)
            {
                amount += GameBalance.SoakCleanPerSecond * dt;
            }

            // こする：持ったまま動かしていれば、動かした距離（速さ×時間）に応じて落ちる。道具で速くなる
            if (dish.IsHeld)
            {
                float speed = Mathf.Min(dish.Body.linearVelocity.magnitude, GameBalance.ScrubMaxSpeed);
                amount += GameBalance.ScrubCleanPerMeter * scrubMultiplier * speed * dt;
            }

            dish.Clean(amount * dirtMultiplier);
        }
    }

    /// <summary>
    /// URP の Lit マテリアルを複製して、半透明（後ろが透けて見える）にする。
    /// エディタの Inspector で「Surface Type を Transparent にする」のと同じ設定を、コードで行っている。
    /// </summary>
    private static Material CreateWaterMaterial(Material source)
    {
        const float alpha = 0.35f;      // 不透明度。小さいほど透ける
        const float smoothness = 0.9f;  // つるつる度。大きいほど光を反射して水っぽくなる

        Material material = new Material(source);

        material.SetFloat("_Surface", 1f); // 0 = 不透明, 1 = 半透明
        material.SetFloat("_Blend", 0f);   // 半透明の混ぜ方：0 = 普通のアルファブレンド
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);  // 透ける物は奥行きを書き込まない（後ろの物が隠れないように）
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
        // 奥行きだけを書くパスと影のパスを切る（水面の下の皿が隠れたり、影が出たりしないように）
        material.SetShaderPassEnabled("DepthOnly", false);
        material.SetShaderPassEnabled("ShadowCaster", false);

        Color color = material.color;
        color.a = alpha;
        material.color = color;
        material.SetFloat("_Smoothness", smoothness);

        return material;
    }
}
