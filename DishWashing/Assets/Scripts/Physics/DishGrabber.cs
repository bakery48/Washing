using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 左手と右手で物をつかんで運ぶ。
/// ・左手 = スペースキー：押している間、カーソルの所へ手を伸ばし、カーソルの下に来た皿をつかむ。
///   つかんだ皿は少し持ち上げて、その場で止めて持つ（カーソルにはついてこない）。離すと落ちる
/// ・右手 = マウスの左ボタン：押している間、カーソルの下に来たスポンジか皿をつかみ、カーソルで運ぶ。離すと離す
/// ・左手の皿を右手のスポンジでこする。皿を運ぶのは右手
/// ・右手で持っている物はホイールで高さを変えられる。離すとその時の速度で飛んでいく
///
/// 皿の位置を直接書き換えるとほかの皿をすり抜けるので、「目標位置に向かう速度」を毎回与えて動かしている。
/// （クラス名が DishGrabber のままなのは、シーンに保存済みのコンポーネントを付け直さずに済むようにするため）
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

    [Tooltip("左手で皿をつかんだとき、つかんだ場所からどれだけ持ち上げて止めるか(m)")]
    [SerializeField] private float leftLiftHeight = 0.12f;

    [Tooltip("左手の皿をスポンジでこするとき、スポンジを皿の上面からどれだけ上に持つか(m)")]
    [SerializeField] private float spongeAboveDish = 0.035f;

    [Header("範囲")]
    [Tooltip("物を運べる、原点からの水平距離の上限(m)。地平線方向を指したとき遠くへ飛ばないように")]
    [SerializeField] private float maxReach = 2.5f;

    [Tooltip("物を探す距離(m)")]
    [SerializeField] private float maxGrabDistance = 50f;

    [Tooltip("つかむ判定の太さ(m)。カーソルが物の端に少しかかっているだけでもつかめるように")]
    [SerializeField] private float grabRadius = 0.03f;

    [Header("調査用")]
    [Tooltip("オンにすると、つかもうとしたときに何に当たったかを Console に出す")]
    [SerializeField] private bool debugLog = true;

    private readonly HandSlot leftHand = new HandSlot("左手");
    private readonly HandSlot rightHand = new HandSlot("右手");

    // 右手のボタンを UI の上で押し始めたか（そのまま動かしても、つかまないようにする）
    private bool rightPressStartedOnUI;

    /// <summary>左手（手の見た目 HandVisual が読む）</summary>
    public HandSlot LeftHand => leftHand;

    /// <summary>右手（手の見た目 HandVisual が読む）</summary>
    public HandSlot RightHand => rightHand;

    /// <summary>左手で持っている皿（なければ null）</summary>
    public Dish LeftDish => leftHand.Dish;

    /// <summary>右手で持っているスポンジ（なければ null）</summary>
    public Sponge RightSponge => rightHand.Sponge;

    private void Start()
    {
        // 日本語入力(IME)がオンだと、スペースキーが変換に使われて左手が反応しないことがあるので、ゲーム中は切る
        if (Keyboard.current != null)
        {
            Keyboard.current.SetIMEEnabled(false);
        }
    }

    private void Update()
    {
        // 入力は Update で読む（FixedUpdate だとクリックを取りこぼすことがある）
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        if (mouse == null || keyboard == null) return;

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

        // 左手：スペースキー。押している間、空いていればカーソルの下の皿をつかもうとし続ける
        if (keyboard.spaceKey.wasPressedThisFrame && debugLog)
        {
            LogHits(leftHand, ray);
        }
        bool leftReaching = keyboard.spaceKey.isPressed && !leftHand.IsHolding;
        if (leftReaching)
        {
            TryGrab(leftHand, rightHand, ray, false);
        }
        if (keyboard.spaceKey.wasReleasedThisFrame)
        {
            leftHand.Release();
        }
        leftHand.IsReaching = keyboard.spaceKey.isPressed && !leftHand.IsHolding;

        // 右手：マウスの左ボタン。スポンジか皿をつかむ。
        // UI のボタンの上で押し始めたときは、ボタンを押しただけなので、つかまない
        if (mouse.leftButton.wasPressedThisFrame)
        {
            rightPressStartedOnUI = IsPointerOverUI();
            if (debugLog && !rightPressStartedOnUI)
            {
                LogHits(rightHand, ray);
            }
        }
        if (mouse.leftButton.isPressed && !rightPressStartedOnUI && !rightHand.IsHolding)
        {
            TryGrab(rightHand, leftHand, ray, true);
        }
        if (mouse.leftButton.wasReleasedThisFrame)
        {
            rightHand.Release();
        }
        rightHand.IsReaching = mouse.leftButton.isPressed && !rightPressStartedOnUI && !rightHand.IsHolding;

        // カーソルで動かすのは右手だけ。左手の皿はつかんだ場所で止まっている（TryGrab で止めている）
        HandSlot active = rightHand.IsHolding ? rightHand : null;

        if (active != null)
        {
            // ホイールの値は環境によって 1 だったり 120 だったりするので、向きだけ使う
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f)
            {
                active.HoldHeight = Mathf.Clamp(active.HoldHeight + Mathf.Sign(scroll) * scrollStep, minHoldHeight, maxHoldHeight);
            }

            float height = active.HoldHeight;

            // 右手のスポンジで左手の皿をこするときは、スポンジを皿のすぐ上の高さで動かす
            if (active.Sponge != null && leftHand.Dish != null)
            {
                Transform dish = leftHand.Dish.transform;
                height = leftHand.Body.position.y + dish.lossyScale.y + spongeAboveDish;
            }

            // カーソルのレイと「その高さの水平面」の交点を目標にする
            Plane holdPlane = new Plane(Vector3.up, new Vector3(0f, height, 0f));
            if (holdPlane.Raycast(ray, out float enter))
            {
                Vector3 point = ray.GetPoint(enter);
                Vector2 flat = Vector2.ClampMagnitude(new Vector2(point.x, point.z), maxReach);
                active.Target = new Vector3(flat.x, height, flat.y);
                active.HasTarget = true;
            }
        }
    }

    private void FixedUpdate()
    {
        // 物理への働きかけは FixedUpdate で行う
        leftHand.Pull(pullGain, maxSpeed);
        rightHand.Pull(pullGain, maxSpeed);
    }

    /// <summary>
    /// カーソルの下の物をつかむ。
    /// </summary>
    /// <param name="hand">つかむ手</param>
    /// <param name="otherHand">もう片方の手（同じ物を両手で持たないように調べる）</param>
    /// <param name="ray">カーソルからのレイ</param>
    /// <param name="canGrabSponge">スポンジもつかめるか（右手だけ）</param>
    private void TryGrab(HandSlot hand, HandSlot otherHand, Ray ray, bool canGrabSponge)
    {
        if (hand.IsHolding) return;

        RaycastHit[] hits = CastFromCursor(ray);

        foreach (RaycastHit hit in hits)
        {
            Rigidbody body = hit.rigidbody;
            if (body == null) continue;
            if (body == otherHand.Body) continue;

            bool isDish = body.GetComponent<Dish>() != null;
            bool isSponge = canGrabSponge && body.GetComponent<Sponge>() != null;
            if (!isDish && !isSponge) continue; // 床などはつかまない

            float holdHeight = Mathf.Clamp(hit.point.y + liftHeight, minHoldHeight, maxHoldHeight);
            hand.Grab(body, holdHeight, heldAngularDamping);

            // 左手は、つかんだ場所で少し持ち上げて止める
            if (hand == leftHand)
            {
                hand.FreezeAt(body.worldCenterOfMass + Vector3.up * leftLiftHeight);
            }
            return;
        }
    }

    /// <summary>
    /// カーソルから少し太いレイ（球を飛ばす）を出し、当たった物を手前から順に返す。
    /// シンクやラックの見えない判定(トリガー)は無視する。
    /// </summary>
    private RaycastHit[] CastFromCursor(Ray ray)
    {
        RaycastHit[] hits = Physics.SphereCastAll(ray, grabRadius, maxGrabDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        return hits;
    }

    // 調査用：押した瞬間に、カーソルから出したレイが当たった物を手前から順に Console に出す
    private void LogHits(HandSlot hand, Ray ray)
    {
        RaycastHit[] hits = CastFromCursor(ray);
        string names = "";
        for (int i = 0; i < hits.Length && i < 5; i++)
        {
            names += (i > 0 ? " → " : "") + hits[i].collider.name;
        }
        if (hits.Length == 0) names = "（何にも当たらなかった）";
        Debug.Log("[" + hand.Name + "] つかもうとした。レイが当たった物: " + names);
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void OnDisable()
    {
        // コンポーネントが無効になったとき、物が浮いたまま残らないようにする
        leftHand.Release();
        rightHand.Release();
    }
}
