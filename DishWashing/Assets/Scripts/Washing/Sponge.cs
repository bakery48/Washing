using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 右手のスポンジ。マウスカーソルにずっとついてくる。
/// ・左手（スペースキー）で皿を持ったまま、マウスの左ボタンを押すと皿がその場で止まり（DishGrabber）、
///   スポンジを皿の上で動かすとこすれる。汚れが落ちて泡が立つ
/// ・こするにはスポンジに洗剤が必要。皿を洗い始めるときに1枚ぶん（油は2枚ぶん）使う
/// ・スポンジを洗剤ボトルに近づけると、洗剤がついて満タンになる
/// </summary>
public class Sponge : MonoBehaviour
{
    [Tooltip("皿を持っていないときのスポンジの高さ(m)")]
    [SerializeField] private float idleHeight = 0.26f;

    [Tooltip("洗剤ボトルにこの距離(m)まで近づけると洗剤がつく")]
    [SerializeField] private float refillDistance = 0.1f;

    [Tooltip("スポンジを動かせる、原点からの水平距離の上限(m)")]
    [SerializeField] private float maxReach = 2.5f;

    private Camera cam;
    private DishGrabber grabber;
    private Sink sink;
    private SpongeState state;
    private Upgrades upgrades;

    private Transform visual;
    private Vector3 lastPosition;
    private bool wasScrubbing;

    private AudioSource audioSource;
    private AudioClip refillClip;
    private AudioClip noDetergentClip;
    private float lastWarningTime = -999f;

    /// <summary>
    /// スポンジを作る。
    /// </summary>
    public static Sponge Create(Transform parent, Camera cam, DishGrabber grabber, Sink sink,
        SpongeState state, Upgrades upgrades, Material baseMaterial)
    {
        GameObject root = new GameObject("Sponge");
        root.transform.SetParent(parent, false);

        Sponge sponge = root.AddComponent<Sponge>();
        sponge.cam = cam;
        sponge.grabber = grabber;
        sponge.sink = sink;
        sponge.state = state;
        sponge.upgrades = upgrades;

        // 見た目：黄色いスポンジに、緑の硬い面を重ねる。当たり判定はなし（皿を押しのけないように）
        sponge.visual = new GameObject("Sponge Visual").transform;
        sponge.visual.SetParent(root.transform, false);
        PrimitiveBuilder.CreateBox("Soft", sponge.visual, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.03f, 0.065f),
            MaterialUtil.Colored(baseMaterial, new Color(1f, 0.85f, 0.2f)), false);
        PrimitiveBuilder.CreateBox("Hard", sponge.visual, new Vector3(0f, 0.02f, 0f), new Vector3(0.1f, 0.01f, 0.065f),
            MaterialUtil.Colored(baseMaterial, new Color(0.2f, 0.55f, 0.25f)), false);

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

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || cam == null) return;

        Dish dish = grabber.HeldDish;

        // スポンジを動かす高さ：皿を持っていれば皿のすぐ上、持っていなければ決まった高さ
        float height = idleHeight;
        if (dish != null)
        {
            height = dish.Body.position.y + dish.transform.lossyScale.y + 0.02f;
        }

        // カーソルのレイと、その高さの水平面の交点にスポンジを置く
        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        Plane plane = new Plane(Vector3.up, new Vector3(0f, height, 0f));
        if (!plane.Raycast(ray, out float enter)) return;

        Vector3 point = ray.GetPoint(enter);
        Vector2 flat = Vector2.ClampMagnitude(new Vector2(point.x, point.z), maxReach);
        Vector3 position = new Vector3(flat.x, height, flat.y);
        visual.position = position;

        // 洗剤ボトルに近づけたら満タンにする
        TryRefill(position);

        // こする：皿を持って止めている（＝マウス左ボタンを押している）間だけ
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool scrubbing = dish != null && grabber.IsFrozen && !overUI;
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
