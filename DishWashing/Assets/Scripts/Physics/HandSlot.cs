using UnityEngine;

/// <summary>
/// 片手ぶんの「持っている状態」。左手と右手で1つずつ使う（DishGrabber が持つ）。
/// 持っている物（皿かスポンジ）を、目標位置に向けて速度を与えて引っ張る。
/// 位置を直接書き換えないのは、ほかの皿をすり抜けさせないため。
/// </summary>
public class HandSlot
{
    /// <summary>画面に出す名前（デバッグ用）</summary>
    public readonly string Name;

    /// <summary>持っている物の Rigidbody（持っていなければ null）</summary>
    public Rigidbody Body { get; private set; }

    /// <summary>持っている皿（皿でなければ null）</summary>
    public Dish Dish { get; private set; }

    /// <summary>持っているスポンジ（スポンジでなければ null）</summary>
    public Sponge Sponge { get; private set; }

    /// <summary>何か持っているか</summary>
    public bool IsHolding => Body != null;

    /// <summary>持っている物を持ち上げる高さ（ワールド座標の y）</summary>
    public float HoldHeight;

    /// <summary>カーソルから決めた、引っ張る先</summary>
    public Vector3 Target;

    /// <summary>Target が決まっているか（つかんだ直後はまだ決まっていない）</summary>
    public bool HasTarget;

    /// <summary>空の手でつかもうとしている最中か（ボタンを押しているが、まだ何も持っていない）。手の見た目が使う</summary>
    public bool IsReaching;

    /// <summary>その場で止めているか（もう片方の手をカーソルで動かしている間）</summary>
    public bool IsFrozen { get; private set; }

    private Vector3 frozenPoint;
    private float savedAngularDamping;
    private bool savedUseGravity;

    public HandSlot(string name)
    {
        Name = name;
    }

    /// <summary>つかむ</summary>
    public void Grab(Rigidbody body, float holdHeight, float heldAngularDamping)
    {
        Body = body;
        Dish = body.GetComponent<Dish>();
        Sponge = body.GetComponent<Sponge>();
        HoldHeight = holdHeight;
        HasTarget = false;
        IsFrozen = false;

        if (Dish != null) Dish.IsHeld = true;
        if (Sponge != null) Sponge.IsHeld = true;

        savedAngularDamping = body.angularDamping;
        savedUseGravity = body.useGravity;

        // 持っている間は重力を切る。毎回速度を上書きするので、重力があると少し垂れ下がるため
        body.useGravity = false;
        body.angularDamping = heldAngularDamping;
        body.WakeUp();
    }

    /// <summary>離す。速度はそのまま残すので、振って離すと飛ぶ</summary>
    public void Release()
    {
        if (Body == null) return;

        Body.useGravity = savedUseGravity;
        Body.angularDamping = savedAngularDamping;
        if (Dish != null) Dish.IsHeld = false;
        if (Sponge != null) Sponge.IsHeld = false;

        Body = null;
        Dish = null;
        Sponge = null;
        HasTarget = false;
        IsFrozen = false;
    }

    /// <summary>止めるかどうかを切り替える。止めた瞬間の位置で止まる</summary>
    public void SetFrozen(bool frozen)
    {
        if (frozen && !IsFrozen && Body != null)
        {
            frozenPoint = Body.worldCenterOfMass;
        }
        IsFrozen = frozen;
    }

    /// <summary>目標に向けて引っ張る（FixedUpdate で呼ぶ）</summary>
    public void Pull(float pullGain, float maxSpeed)
    {
        if (Body == null) return;
        if (!IsFrozen && !HasTarget) return;

        // 目標までのズレに比例した速度を与える。近づくほど遅くなるので行き過ぎにくい
        // 止めているときは、止めた位置を目標にする（押されてずれても戻る）
        Vector3 target = IsFrozen ? frozenPoint : Target;
        Vector3 toTarget = target - Body.worldCenterOfMass;
        Body.linearVelocity = Vector3.ClampMagnitude(toTarget * pullGain, maxSpeed);
    }
}
