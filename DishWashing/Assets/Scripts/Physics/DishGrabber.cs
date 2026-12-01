using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 左手で皿をつかんで運ぶ。左手はスペースキー（右手のマウスはスポンジ。Sponge を参照）。
/// ・スペースキーを押したとき、マウスカーソルの下にある皿をつかむ
/// ・押している間、カーソルの指す位置へ皿を引っ張る
/// ・離すとその時の速度のまま飛んでいく（振って離せば投げられる）
/// ・つかんでいる間、ホイールで持ち上げる高さを変えられる
/// ・マウスの左ボタンを押している間は、皿をその場で止める（右手のスポンジでこするため）
///
/// 皿の位置を直接書き換えるとほかの皿をすり抜けるので、
/// 「目標位置に向かう速度」を毎回与えて動かしている。
/// </summary>
public class DishGrabber : MonoBehaviour
{
    [Tooltip("マウス位置からレイを飛ばすカメラ。空なら Camera.main を使う")]
    public Camera targetCamera;

    [Header("引っ張り")]
    [Tooltip("目標までの距離に掛ける係数。大きいほどキビキビ追従する")]
    [SerializeField] private float pullGain = 20f;

    [Tooltip("引っ張るときの最高速度(m/s)。投げたときの最高速度にもなる")]
    [SerializeField] private float maxSpeed = 12f;

    [Tooltip("つかんでいる間の回転の減衰。大きいほどクルクル回らない")]
    [SerializeField] private float heldAngularDamping = 5f;

    [Header("持つ高さ")]
    [Tooltip("つかんだ瞬間、つかんだ高さからどれだけ持ち上げるか(m)")]
    [SerializeField] private float liftHeight = 0.25f;

    [SerializeField] private float minHoldHeight = 0.1f;
    [SerializeField] private float maxHoldHeight = 1.2f;

    [Tooltip("ホイール1目盛りで変わる高さ(m)")]
    [SerializeField] private float scrollStep = 0.05f;

    [Header("範囲")]
    [Tooltip("皿を運べる、原点からの水平距離の上限(m)。地平線方向を指したとき遠くへ飛ばないように")]
    [SerializeField] private float maxReach = 2.5f;

    [Tooltip("皿を探す距離(m)")]
    [SerializeField] private float maxGrabDistance = 50f;

    /// <summary>今つかんでいる皿（つかんでいなければ null）</summary>
    public Dish HeldDish => heldDish;

    /// <summary>皿をその場で止めているか（スポンジでこすっている最中）</summary>
    public bool IsFrozen { get; private set; }

    // つかんでいる皿（つかんでいなければ null）
    private Rigidbody held;
    private Dish heldDish;
    private Vector3 frozenPoint; // 止めているときの位置
    private float holdHeight;
    private Vector3 targetPoint;
    private bool hasTarget;

    // つかむ前の設定。離したときに元に戻す
    private float savedAngularDamping;
    private bool savedUseGravity;

    private void Update()
    {
        // 入力は Update で読む（FixedUpdate だとクリックを取りこぼすことがある）
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        if (mouse == null || keyboard == null) return;

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

        // 左手：スペースキー
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            TryGrab(ray);
        }
        if (keyboard.spaceKey.wasReleasedThisFrame)
        {
            Release();
        }

        // 右手（スポンジ）を使っている間は、皿をその場で止める
        bool wantFreeze = held != null && mouse.leftButton.isPressed;
        if (wantFreeze && !IsFrozen)
        {
            frozenPoint = held.worldCenterOfMass;
        }
        IsFrozen = wantFreeze;

        if (held != null && !IsFrozen)
        {
            // ホイールの値は環境によって 1 だったり 120 だったりするので、向きだけ使う
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f)
            {
                holdHeight = Mathf.Clamp(holdHeight + Mathf.Sign(scroll) * scrollStep, minHoldHeight, maxHoldHeight);
            }

            // マウスのレイと「高さ holdHeight の水平面」の交点を目標にする
            Plane holdPlane = new Plane(Vector3.up, new Vector3(0f, holdHeight, 0f));
            if (holdPlane.Raycast(ray, out float enter))
            {
                Vector3 point = ray.GetPoint(enter);
                Vector2 flat = Vector2.ClampMagnitude(new Vector2(point.x, point.z), maxReach);
                targetPoint = new Vector3(flat.x, holdHeight, flat.y);
                hasTarget = true;
            }
        }
    }

    private void FixedUpdate()
    {
        // 物理への働きかけは FixedUpdate で行う
        if (held == null) return;
        if (!IsFrozen && !hasTarget) return;

        // 目標までのズレに比例した速度を与える。近づくほど遅くなるので行き過ぎにくい
        // 止めているときは、止めた位置を目標にする（押されてずれても戻る）
        Vector3 target = IsFrozen ? frozenPoint : targetPoint;
        Vector3 toTarget = target - held.worldCenterOfMass;
        Vector3 velocity = Vector3.ClampMagnitude(toTarget * pullGain, maxSpeed);
        held.linearVelocity = velocity;
    }

    private void TryGrab(Ray ray)
    {
        // シンクやラックの見えない判定(トリガー)に当たると皿をつかめないので、トリガーは無視する
        if (!Physics.Raycast(ray, out RaycastHit hit, maxGrabDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        if (hit.rigidbody == null) return;

        Dish dish = hit.rigidbody.GetComponent<Dish>();
        if (dish == null) return; // 床などはつかまない

        held = hit.rigidbody;
        heldDish = dish;
        heldDish.IsHeld = true;
        holdHeight = Mathf.Clamp(hit.point.y + liftHeight, minHoldHeight, maxHoldHeight);
        hasTarget = false;

        savedAngularDamping = held.angularDamping;
        savedUseGravity = held.useGravity;

        // 持っている間は重力を切る。毎回速度を上書きするので、重力があると少し垂れ下がるため
        held.useGravity = false;
        held.angularDamping = heldAngularDamping;
        held.WakeUp();
    }

    private void Release()
    {
        if (held == null) return;

        // 速度はそのまま残す。これで「振って離すと飛ぶ」になる
        held.useGravity = savedUseGravity;
        held.angularDamping = savedAngularDamping;
        if (heldDish != null)
        {
            heldDish.IsHeld = false;
        }
        held = null;
        heldDish = null;
        hasTarget = false;
        IsFrozen = false;
    }

    private void OnDisable()
    {
        // コンポーネントが無効になったとき、皿が浮いたまま残らないようにする
        Release();
    }
}
