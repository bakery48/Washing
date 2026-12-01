using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// シンク。洗う手順は「浸け置き → スポンジでこする（泡）→ 蛇口ですすぐ」。
/// ・シンク：水に浸かっている皿の汚れを、ある程度までゆるめる（浸け置き）
/// ・スポンジ（Sponge）：シンクの上で、持った皿をこすると汚れが落ちて泡が立つ
/// ・蛇口（Faucet）：水の下に皿を入れると泡が流れる
/// シンクは蛇口と洗剤ボトルも作り、広さが変わったら一緒に動かす。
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

    /// <summary>シンクについている蛇口</summary>
    public Faucet Faucet { get; private set; }

    /// <summary>洗剤ボトル（スポンジを近づけると洗剤がつく）</summary>
    public Transform DetergentBottle { get; private set; }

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
    /// <param name="upgrades">強化の状態（シンクの広さを読む）</param>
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
        Material transparentWater = MaterialUtil.Transparent(waterMaterial, 0.35f, 0.9f);
        GameObject water = PrimitiveBuilder.CreateBox("Water Surface", t, Vector3.zero, Vector3.one,
            transparentWater, false);
        // 水面が影を落とすと底が暗くなりすぎるので、影は出さない
        water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        sink.waterSurface = water.transform;

        sink.trigger = root.AddComponent<BoxCollider>();
        sink.trigger.isTrigger = true;

        // 蛇口（流れる水は水面より少し濃く見えるようにする）
        sink.Faucet = Faucet.Create(t, wallHeight, wallMaterial, MaterialUtil.Transparent(waterMaterial, 0.55f, 0.9f));

        // 洗剤ボトル（見た目だけ。当たり判定なし）
        sink.DetergentBottle = CreateBottle(t, waterMaterial);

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

        // 蛇口は奥の壁の上、洗剤ボトルは奥の壁の外側・右寄りに置く
        float backZ = innerDepth * 0.5f + Wall;
        Faucet.transform.localPosition = new Vector3(0f, Wall + wallHeight, backZ);
        DetergentBottle.localPosition = new Vector3(innerWidth * 0.5f - 0.06f, 0f, backZ + 0.07f);
    }

    /// <summary>スポンジでこすれる場所（シンクの真上）にこの皿があるか</summary>
    public bool Contains(Dish dish)
    {
        return dishesInside.Contains(dish);
    }

    /// <summary>洗剤ボトルを作る（本体＋キャップ）</summary>
    private static Transform CreateBottle(Transform parent, Material baseMaterial)
    {
        Transform bottle = new GameObject("Detergent Bottle").transform;
        bottle.SetParent(parent, false);

        const float height = 0.2f;
        const float diameter = 0.07f;
        Material bodyMaterial = MaterialUtil.Colored(baseMaterial, new Color(0.2f, 0.75f, 0.35f));
        Material capMaterial = MaterialUtil.Colored(baseMaterial, new Color(0.95f, 0.95f, 0.95f));

        // Cylinder は高さ 2 なので、高さ方向は欲しい高さの半分を掛ける
        CreateCylinder("Body", bottle, new Vector3(0f, height * 0.5f, 0f), new Vector3(diameter, height * 0.5f, diameter), bodyMaterial);
        CreateCylinder("Cap", bottle, new Vector3(0f, height + 0.02f, 0f), new Vector3(diameter * 0.45f, 0.02f, diameter * 0.45f), capMaterial);
        return bottle;
    }

    private static void CreateCylinder(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        DestroyImmediate(cylinder.GetComponent<Collider>());
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = localPosition;
        cylinder.transform.localScale = scale;
        cylinder.GetComponent<MeshRenderer>().sharedMaterial = material;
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
        float amount = GameBalance.SoakCleanPerSecond * Time.fixedDeltaTime;

        // 浸け置き：水面より下にある皿は、汚れがある程度までゆるむ（落ちる）。残りはスポンジでこする
        foreach (Dish dish in dishesInside)
        {
            if (dish == null) continue;
            if (dish.Body.position.y < waterLevel)
            {
                dish.Soak(amount, GameBalance.SoakDirtFloor);
            }
        }
    }
}
