using UnityEngine;

/// <summary>
/// 皿1枚に付けるコンポーネント。
/// ・つかめる皿である目印
/// ・汚れの種類と汚れ具合（1 = 真っ汚れ 〜 0 = きれい）、それに合わせた色
/// ・画面外に落ちたときの復帰、ラックに置かれた後の「汚れた皿として山に戻る」処理
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Dish : MonoBehaviour
{
    [Tooltip("この高さより下に落ちたら、山の上に戻す")]
    public float fallLimitY = -3f;

    [Tooltip("戻す先の皿の山（DishPile が設定する）")]
    public DishPile pile;

    [Tooltip("きれいなときの色")]
    public Color cleanColor = new Color(0.95f, 0.95f, 0.92f);

    [Tooltip("普通の汚れの色")]
    public Color dirtyColor = new Color(0.45f, 0.33f, 0.2f);

    [Tooltip("油汚れの色")]
    public Color oilColor = new Color(0.9f, 0.7f, 0.1f);

    /// <summary>汚れの種類</summary>
    public DirtType DirtType { get; private set; } = DirtType.Normal;

    /// <summary>汚れ具合。1 = 真っ汚れ、0 = きれい</summary>
    public float Dirt { get; private set; } = 1f;

    /// <summary>汚れが完全に落ちているか</summary>
    public bool IsClean => Dirt <= 0f;

    /// <summary>今プレイヤーがつかんでいるか（DishGrabber が書き換える）</summary>
    public bool IsHeld { get; set; }

    /// <summary>この皿の Rigidbody</summary>
    public Rigidbody Body => body;

    private Rigidbody body;
    private Material ownMaterial;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();

        // 皿ごとに色を変えるため、マテリアルを自分専用に複製する
        // （共有のマテリアルの色を変えると、全部の皿の色が変わってしまう）
        ownMaterial = GetComponent<Renderer>().material;
    }

    private void Start()
    {
        UpdateColor();
    }

    private void OnDestroy()
    {
        // 自分で複製したマテリアルは自動では消えないので、後片付けする
        if (ownMaterial != null)
        {
            Destroy(ownMaterial);
        }
    }

    private void FixedUpdate()
    {
        // 投げた皿が床の外へ飛んでいっても、皿が減らないように戻す。
        // 皿は割れない・失わない仕様なので、ペナルティなしで復帰させるだけ。
        if (body.position.y < fallLimitY)
        {
            MoveToPile();
        }
    }

    /// <summary>汚れの種類を決めて、真っ汚れの状態にする（生成直後に DishPile が呼ぶ）</summary>
    public void SetDirt(DirtType type)
    {
        DirtType = type;
        Dirt = 1f;
        if (ownMaterial != null)
        {
            UpdateColor();
        }
    }

    /// <summary>汚れを amount だけ落とす（シンクが呼ぶ）</summary>
    public void Clean(float amount)
    {
        if (IsClean || amount <= 0f) return;

        Dirt = Mathf.Max(0f, Dirt - amount);
        UpdateColor();

        // ちょうど今きれいになった瞬間に、きらきらっとさせる（ご褒美の演出）
        if (IsClean && CleanSparkleEffect.Instance != null)
        {
            CleanSparkleEffect.Instance.Play(transform.position);
        }
    }

    /// <summary>新しい汚れ方の汚れた皿に戻して、皿の山の上に落とす（ラックでお金になった後に呼ばれる）</summary>
    public void ResetAsDirty(DirtType type)
    {
        IsHeld = false;
        SetDirt(type);
        MoveToPile();
    }

    private void MoveToPile()
    {
        if (pile == null) return;

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = pile.GetDropPosition();
        body.rotation = Quaternion.identity;
    }

    private void UpdateColor()
    {
        // 汚れ 1 → 汚れの色、汚れ 0 → きれいな色 の間をなめらかに変える
        Color dirtColor = DirtType == DirtType.Oil ? oilColor : dirtyColor;
        ownMaterial.color = Color.Lerp(cleanColor, dirtColor, Dirt);
    }
}
