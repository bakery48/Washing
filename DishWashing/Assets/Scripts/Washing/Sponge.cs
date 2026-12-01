using UnityEngine;

/// <summary>
/// スポンジ。シンクの近くに置いてあり、右手（マウスの左ボタン）でつかむ。離すと落ちてその場に置かれる。
/// ・左手（スペースキー）で皿を持ち、右手でスポンジを持って皿の上でぐりぐり動かすとこすれる。汚れが落ちて泡が立つ
/// ・こするにはスポンジに洗剤が必要。皿を洗い始めるときに1枚ぶん（油は2枚ぶん）使う
/// ・スポンジを洗剤ボトルに近づけると、洗剤がついて満タンになる
/// 持つ・離す・動かすのは DishGrabber が行う。ここは「こする」「補充する」を担当する。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Sponge : MonoBehaviour
{
    private static readonly Vector3 Size = new Vector3(0.1f, 0.04f, 0.065f);

    [Tooltip("洗剤ボトルにこの距離(m)まで近づけると洗剤がつく")]
    [SerializeField] private float refillDistance = 0.1f;

    [Tooltip("この高さより下に落ちたら、最初の置き場所に戻す")]
    [SerializeField] private float fallLimitY = -3f;

    private DishGrabber grabber;
    private Sink sink;
    private SpongeState state;
    private Upgrades upgrades;

    private Rigidbody body;
    private BoxCollider boxCollider;
    private Vector3 homePosition;
    private bool isHeld;

    private Vector3 lastPosition;
    private bool wasScrubbing;

    private AudioSource audioSource;
    private AudioClip refillClip;
    private AudioClip noDetergentClip;
    private float lastWarningTime = -999f;

    /// <summary>
    /// 手に持たれているか（DishGrabber の HandSlot が書き換える）。
    /// 持っている間は当たり判定をすり抜けにする。皿の上に重ねてこするとき、皿を押しのけないように。
    /// </summary>
    public bool IsHeld
    {
        get => isHeld;
        set
        {
            isHeld = value;
            boxCollider.isTrigger = value;
            wasScrubbing = false;
        }
    }

    /// <summary>
    /// スポンジを作る。
    /// </summary>
    /// <param name="parent">親</param>
    /// <param name="homePosition">最初に置く場所（床の上）</param>
    /// <param name="grabber">左手の皿を知るため</param>
    /// <param name="sink">シンク（こせる場所か、洗剤ボトルの位置）</param>
    /// <param name="state">洗剤の残量</param>
    /// <param name="upgrades">道具・洗剤の量の強化</param>
    /// <param name="baseMaterial">色を付ける元のマテリアル</param>
    public static Sponge Create(Transform parent, Vector3 homePosition, DishGrabber grabber, Sink sink,
        SpongeState state, Upgrades upgrades, Material baseMaterial)
    {
        GameObject root = new GameObject("Sponge");
        root.transform.SetParent(parent, false);
        root.transform.position = homePosition + Vector3.up * Size.y * 0.5f;

        // 見た目：黄色いスポンジに、緑の硬い面を重ねる。見た目の部品には当たり判定を付けない
        float softHeight = Size.y * 0.75f;
        float hardHeight = Size.y - softHeight;
        PrimitiveBuilder.CreateBox("Soft", root.transform, new Vector3(0f, -Size.y * 0.5f + softHeight * 0.5f, 0f),
            new Vector3(Size.x, softHeight, Size.z), MaterialUtil.Colored(baseMaterial, new Color(1f, 0.85f, 0.2f)), false);
        PrimitiveBuilder.CreateBox("Hard", root.transform, new Vector3(0f, Size.y * 0.5f - hardHeight * 0.5f, 0f),
            new Vector3(Size.x, hardHeight, Size.z), MaterialUtil.Colored(baseMaterial, new Color(0.2f, 0.55f, 0.25f)), false);

        // 当たり判定は全体で1つの箱
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.size = Size;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = 0.05f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        Sponge sponge = root.AddComponent<Sponge>();
        sponge.grabber = grabber;
        sponge.sink = sink;
        sponge.state = state;
        sponge.upgrades = upgrades;
        sponge.body = body;
        sponge.boxCollider = collider;
        sponge.homePosition = root.transform.position;

        // 効果音
        sponge.audioSource = root.AddComponent<AudioSource>();
        sponge.audioSource.playOnAwake = false;
        sponge.audioSource.spatialBlend = 0f;
        sponge.refillClip = DishSoundGenerator.CreateRefill("Refill");
        sponge.noDetergentClip = DishSoundGenerator.CreateBuzz("No Detergent");

        // 「洗剤の量」の強化を買ったら、満タンの量を増やす
        upgrades.Changed += sponge.OnUpgradeChanged;
        return sponge;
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
        if (id == UpgradeId.Detergent)
        {
            state.SetCapacity(CleaningRules.SpongeCapacity(upgrades));
        }
    }

    private void FixedUpdate()
    {
        // 投げて床の外に落ちても、なくならないように最初の場所へ戻す
        if (!isHeld && body.position.y < fallLimitY)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = homePosition;
            body.rotation = Quaternion.identity;
        }
    }

    private void Update()
    {
        if (!isHeld) return;

        Vector3 position = transform.position;

        // 洗剤ボトルに近づけたら満タンにする
        TryRefill(position);

        // こする：右手でスポンジ、左手で皿を持っている間
        Dish dish = grabber.LeftDish;
        bool scrubbing = dish != null;
        if (scrubbing)
        {
            if (wasScrubbing)
            {
                Scrub(dish, position);
            }
            lastPosition = position;
        }
        wasScrubbing = scrubbing;
    }

    private void TryRefill(Vector3 spongePosition)
    {
        if (state.IsFull || sink == null || sink.DetergentBottle == null) return;

        Vector3 bottle = sink.DetergentBottle.position;
        Vector2 offset = new Vector2(spongePosition.x - bottle.x, spongePosition.z - bottle.z);
        if (offset.magnitude <= refillDistance)
        {
            state.Refill();
            audioSource.PlayOneShot(refillClip, 0.5f);
        }
    }

    private void Scrub(Dish dish, Vector3 spongePosition)
    {
        // シンクの上でなければこすれない
        if (!sink.Contains(dish)) return;
        if (dish.Dirt <= 0f) return;

        // スポンジが皿の上にあるか（水平方向の距離で調べる）
        Vector3 center = dish.Body.position;
        Vector2 fromCenter = new Vector2(spongePosition.x - center.x, spongePosition.z - center.z);
        if (fromCenter.magnitude > dish.Radius) return;

        // 動かした距離。カーソルが一瞬で飛んでも落ちすぎないよう、速さの上限で切る
        Vector3 moved = spongePosition - lastPosition;
        float distance = Mathf.Min(new Vector2(moved.x, moved.z).magnitude, GameBalance.ScrubMaxSpeed * Time.deltaTime);
        if (distance <= 0f) return;

        // この皿を洗い始めるときに、洗剤を使う
        if (!dish.DetergentApplied)
        {
            if (!state.TryUse(CleaningRules.DetergentUse(dish.DirtType)))
            {
                WarnNoDetergent();
                return;
            }
            dish.DetergentApplied = true;
        }

        float amount = GameBalance.ScrubCleanPerMeter
                     * CleaningRules.ScrubMultiplier(upgrades)
                     * CleaningRules.ScrubDirtMultiplier(dish.DirtType)
                     * distance;
        dish.Scrub(amount, GameBalance.FoamPerClean);
    }

    private void WarnNoDetergent()
    {
        // 洗剤がないことを音で知らせる（鳴らしすぎないよう、1秒に1回まで）
        if (Time.time - lastWarningTime < 1f) return;
        lastWarningTime = Time.time;
        audioSource.PlayOneShot(noDetergentClip, 0.4f);
    }
}
