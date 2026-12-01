using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ゲームの起動役。シーンに置く唯一のコンポーネント。
/// 床・皿・シンク・ラック・UI・カメラ位置などを、▶ を押したときにすべてコードで作る。
/// 並びは左から「汚れた皿の山 → シンク → ラック」。
///
/// RequireComponent により、エディタでこれを付けると DishGrabber も自動で付く。
/// （つかみ操作の数値を Inspector で調整・保存できるようにするため）
/// </summary>
[RequireComponent(typeof(DishGrabber))]
public class GameBootstrap : MonoBehaviour
{
    [Header("床")]
    [Tooltip("床の一辺の長さ(m)")]
    [SerializeField] private float floorSize = 4f;
    [SerializeField] private Color floorColor = new Color(0.45f, 0.47f, 0.5f);

    // 皿の枚数は強化で増えるので、GameBalance.DishCountBase で決めている
    [Header("皿")]
    [Tooltip("直径(m)。一般的な平皿は 0.2〜0.27 くらい")]
    [SerializeField] private float dishDiameter = 0.25f;
    [Tooltip("厚み(m)。薄すぎると物理が不安定になるので、本物より少し厚めにしている")]
    [SerializeField] private float dishThickness = 0.025f;
    [Tooltip("重さ(kg)")]
    [SerializeField] private float dishMass = 0.4f;
    [Tooltip("積むときの皿同士のすき間(m)。0だと生成直後に重なって弾け飛ぶことがある")]
    [SerializeField] private float stackGap = 0.004f;
    // 名前を pilePosition から変えたのは、M1 でシーンに保存された古い値(0,0,0)ではなく、
    // この新しい既定値を使わせるため（Inspector に保存された値はコードの既定値より優先される）
    [Tooltip("皿の山の位置（床の上の水平位置）")]
    [SerializeField] private Vector3 dishPilePosition = new Vector3(-0.75f, 0f, 0f);
    [Tooltip("きれいな皿の色")]
    [SerializeField] private Color dishColor = new Color(0.95f, 0.95f, 0.92f);
    [Tooltip("普通の汚れの色")]
    [SerializeField] private Color dirtyDishColor = new Color(0.45f, 0.33f, 0.2f);
    [Tooltip("油汚れの色")]
    [SerializeField] private Color oilDishColor = new Color(0.9f, 0.7f, 0.1f);

    [Header("皿の物理素材")]
    [Range(0f, 1f)] [SerializeField] private float dishFriction = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float dishBounciness = 0.1f;

    [Header("シンク")]
    // シンクの広さは強化で変わるので、GameBalance.SinkWidth / SinkDepth で決めている
    [SerializeField] private Vector3 sinkPosition = new Vector3(0f, 0f, 0.05f);
    [Tooltip("壁の高さ(m)")]
    [SerializeField] private float sinkWallHeight = 0.15f;
    [SerializeField] private Color sinkColor = new Color(0.75f, 0.78f, 0.8f);
    [SerializeField] private Color waterColor = new Color(0.45f, 0.7f, 0.9f);

    [Header("水切りラック")]
    [SerializeField] private Vector3 rackPosition = new Vector3(0.75f, 0f, 0f);
    [SerializeField] private float rackWidth = 0.5f;
    [SerializeField] private float rackDepth = 0.5f;
    [SerializeField] private Color rackColor = new Color(0.35f, 0.65f, 0.45f);

    [Header("スポンジ")]
    [Tooltip("スポンジを最初に置く場所（シンクの右手前）")]
    [SerializeField] private Vector3 spongeHomePosition = new Vector3(0.25f, 0f, -0.4f);

    [Header("手（仮の見た目）")]
    [SerializeField] private Color skinColor = new Color(0.96f, 0.78f, 0.64f);
    [SerializeField] private Color sleeveColor = new Color(0.25f, 0.4f, 0.75f);
    [Tooltip("何も持っていない左手を休ませる位置")]
    [SerializeField] private Vector3 leftHandRestPosition = new Vector3(-0.45f, 0.3f, -0.6f);

    [Header("カメラ（仮：固定か可動かは未決定）")]
    [SerializeField] private Vector3 cameraPosition = new Vector3(0f, 1.5f, -1.5f);
    [SerializeField] private Vector3 cameraLookAt = new Vector3(0f, 0.15f, 0f);

    // ---- 数値層 ----
    // 所持金。ラックが増やし、強化の購入で減り、画面表示が読む
    private Wallet wallet;
    // 強化のレベル。シンク・皿の山・強化ボタンが読む
    private Upgrades upgrades;
    // スポンジに残っている洗剤の量
    private SpongeState spongeState;

    private void Start()
    {
        wallet = new Wallet();
        upgrades = new Upgrades();
        spongeState = new SpongeState(CleaningRules.SpongeCapacity(upgrades));

        SetupCamera();
        SetupLight();
        // 皿を作る前に音の係を用意する（生成直後の衝突でも鳴らせるように）
        SetupSound();

        // 床を先に作り、その既定マテリアル(URP の Lit)を皿の色違いマテリアルの元にする
        Material baseMaterial = CreateFloor();
        CreateDishPile(baseMaterial);

        Sink sink = Sink.Create(transform, sinkPosition, sinkWallHeight,
            MakeMaterial(baseMaterial, sinkColor), MakeMaterial(baseMaterial, waterColor), upgrades);
        Rack.Create(transform, rackPosition, rackWidth, rackDepth, MakeMaterial(baseMaterial, rackColor), wallet);

        // スポンジ（右手でつかむ。持つ処理は DishGrabber）
        DishGrabber grabber = GetComponent<DishGrabber>();
        Sponge.Create(transform, spongeHomePosition, grabber, sink, spongeState, upgrades, baseMaterial);

        // 手の見た目（左手・右手）
        Material skin = MakeMaterial(baseMaterial, skinColor);
        Material sleeve = MakeMaterial(baseMaterial, sleeveColor);
        HandVisual.Create(transform, true, grabber.LeftHand, grabber.targetCamera, leftHandRestPosition, skin, sleeve);
        HandVisual.Create(transform, false, grabber.RightHand, grabber.targetCamera, leftHandRestPosition, skin, sleeve);

        Canvas canvas = UIFactory.CreateCanvas(transform);
        MoneyDisplay.Create(canvas, wallet);
        SpongeStatusDisplay.Create(canvas, spongeState);
        UpgradePanel.Create(canvas, upgrades, wallet);
        CreateControlsHint(canvas);
    }

    /// <summary>画面左下に操作説明を出す</summary>
    private static void CreateControlsHint(Canvas canvas)
    {
        Text hint = UIFactory.CreateText("Controls Hint", canvas.transform, 26, TextAnchor.LowerLeft);
        RectTransform rect = hint.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(32f, 24f);
        rect.sizeDelta = new Vector2(1500f, 200f);
        hint.text =
            "スペース押しっぱなし：左手で皿をつかんで、その場で持つ　　左クリック押しっぱなし：右手でスポンジか皿をつかんで運ぶ\n" +
            "左手で皿、右手でスポンジを持って、皿の上でぐりぐり：こする　　ホイール：右手の高さ\n" +
            "スポンジを緑のボトルに近づける：洗剤を補充\n" +
            "浸ける → こすって泡 → 蛇口の水ですすぐ → ラックへ";
    }

    /// <summary>元のマテリアルを複製して色だけ変える</summary>
    private static Material MakeMaterial(Material baseMaterial, Color color)
    {
        Material material = new Material(baseMaterial);
        material.color = color;
        return material;
    }

    private void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            // シーンにカメラがなければ作る
            GameObject camObject = new GameObject("Main Camera");
            camObject.tag = "MainCamera";
            cam = camObject.AddComponent<Camera>();
            camObject.AddComponent<AudioListener>();
        }

        cam.transform.position = cameraPosition;
        cam.transform.LookAt(cameraLookAt);
        // 手元の皿を近くで見るので、近くが切れないようにする
        cam.nearClipPlane = 0.05f;

        DishGrabber grabber = GetComponent<DishGrabber>();
        grabber.targetCamera = cam;
    }

    private void SetupLight()
    {
        // テンプレートのシーンには Directional Light がある。なければ作る
        if (FindAnyObjectByType<Light>() != null) return;

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private void SetupSound()
    {
        // Inspector で DishSoundPlayer を付けてあればそれを使う（値を調整・保存できる）。
        // 付けていなければ、既定値のまま実行時に付ける
        if (GetComponent<DishSoundPlayer>() == null)
        {
            gameObject.AddComponent<DishSoundPlayer>();
        }

        // 皿がきれいになったときの、きらきらエフェクトと効果音
        if (GetComponent<CleanSparkleEffect>() == null)
        {
            gameObject.AddComponent<CleanSparkleEffect>();
        }
    }

    private Material CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(transform, false);
        // 厚み 0.2m の板。上面がちょうど y=0 になるように半分下げる
        floor.transform.localScale = new Vector3(floorSize, 0.2f, floorSize);
        floor.transform.position = new Vector3(0f, -0.1f, 0f);

        MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
        Material baseMaterial = renderer.sharedMaterial;

        renderer.sharedMaterial = MakeMaterial(baseMaterial, floorColor);

        return baseMaterial;
    }

    private void CreateDishPile(Material baseMaterial)
    {
        GameObject pileObject = new GameObject("Dish Pile");
        pileObject.transform.SetParent(transform, false);
        pileObject.transform.position = dishPilePosition;
        DishPile pile = pileObject.AddComponent<DishPile>();

        PhysicsMaterial dishPhysics = new PhysicsMaterial("Dish");
        dishPhysics.dynamicFriction = dishFriction;
        dishPhysics.staticFriction = dishFriction;
        dishPhysics.bounciness = dishBounciness;

        pile.dishDiameter = dishDiameter;
        pile.dishThickness = dishThickness;
        pile.dishMass = dishMass;
        pile.stackGap = stackGap;
        // 皿の色は Dish が汚れ具合に合わせて変えるので、ここでは元になるマテリアルだけ渡す
        pile.dishMaterial = MakeMaterial(baseMaterial, dishColor);
        pile.dishPhysics = dishPhysics;
        pile.cleanColor = dishColor;
        pile.dirtyColor = dirtyDishColor;
        pile.oilColor = oilDishColor;
        pile.foamMaterial = MakeMaterial(baseMaterial, Color.white);

        pile.Build(upgrades);
    }
}
