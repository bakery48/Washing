using UnityEngine;

/// <summary>
/// 皿1枚に付けるコンポーネント。
/// ・つかめる皿である目印
/// ・汚れの種類、汚れ具合、泡の量と、それに合わせた見た目
/// ・画面外に落ちたときの復帰、ラックに置かれた後の「汚れた皿として山に戻る」処理
///
/// 洗う手順：浸け置き（Soak）→ スポンジでこする（Scrub、泡が立つ）→ 蛇口ですすぐ（Rinse、泡が消える）→ きれい
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Dish : MonoBehaviour
{
    private const int BubbleCount = 7; // 泡の玉の数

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

    /// <summary>汚れ具合。1 = 真っ汚れ、0 = 汚れなし</summary>
    public float Dirt { get; private set; } = 1f;

    /// <summary>泡の量。0 = なし、1 = 泡だらけ</summary>
    public float Foam { get; private set; }

    /// <summary>この皿にもう洗剤を使ったか（1枚につき1回だけ洗剤を減らすため）</summary>
    public bool DetergentApplied { get; set; }

    /// <summary>汚れも泡もない＝ラックに置けばお金になる</summary>
    public bool IsClean => Dirt <= 0f && Foam <= 0f;

    /// <summary>今プレイヤーがつかんでいるか（DishGrabber が書き換える）</summary>
    public bool IsHeld { get; set; }

    /// <summary>この皿の Rigidbody</summary>
    public Rigidbody Body => body;

    /// <summary>皿の半径(m)。スポンジが皿の上にあるかの判定に使う</summary>
    public float Radius => transform.lossyScale.x * 0.5f;

    private Rigidbody body;
    private Material ownMaterial;
    private Transform[] bubbles;
    private Vector3[] bubbleBaseScales;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();

        // 皿ごとに色を変えるため、マテリアルを自分専用に複製する
        // （共有のマテリアルの色を変えると、全部の皿の色が変わってしまう）
        ownMaterial = GetComponent<Renderer>().material;
    }

    private void Start()
    {
        UpdateLooks();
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

    /// <summary>
    /// 泡の見た目（白い玉）を作る。皿の上面に小さな玉を散らしておき、泡の量に合わせて出し入れする。
    /// </summary>
    public void SetupFoam(Material foamMaterial)
    {
        // 皿は平たく拡大縮小されているので、子の玉がつぶれないよう、その分を打ち消す
        Vector3 parentScale = transform.localScale;
        Vector3 inverse = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
        float radius = parentScale.x * 0.5f;
        float topY = parentScale.y; // Cylinder の高さは 2 なので、上面までは高さの半分 = scale.y

        bubbles = new Transform[BubbleCount];
        bubbleBaseScales = new Vector3[BubbleCount];
        for (int i = 0; i < BubbleCount; i++)
        {
            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "Foam Bubble";
            // 見た目だけなので当たり判定は消す。Destroy だと1フレーム残り、皿のコライダーの一部になってしまうため即座に消す
            DestroyImmediate(bubble.GetComponent<Collider>());
            bubble.GetComponent<MeshRenderer>().sharedMaterial = foamMaterial;
            bubble.transform.SetParent(transform, false);

            float size = Random.Range(0.035f, 0.06f);
            Vector2 spot = Random.insideUnitCircle * radius * 0.65f;
            Vector3 worldOffset = new Vector3(spot.x, topY + size * 0.2f, spot.y);

            bubble.transform.localPosition = Vector3.Scale(worldOffset, inverse);
            bubbleBaseScales[i] = Vector3.Scale(Vector3.one * size, inverse);
            bubbles[i] = bubble.transform;
        }
        UpdateLooks();
    }

    /// <summary>汚れの種類を決めて、真っ汚れの状態にする</summary>
    public void SetDirt(DirtType type)
    {
        DirtType = type;
        Dirt = 1f;
        Foam = 0f;
        DetergentApplied = false;
        UpdateLooks();
    }

    /// <summary>浸け置き：汚れを amount だけ落とす。ただし floor より下までは落ちない（シンクが呼ぶ）</summary>
    public void Soak(float amount, float floor)
    {
        if (Dirt <= floor || amount <= 0f) return;

        Dirt = Mathf.Max(floor, Dirt - amount);
        UpdateLooks();
    }

    /// <summary>こする：汚れを amount だけ落とし、落とした分だけ泡を立てる（スポンジが呼ぶ）</summary>
    public void Scrub(float amount, float foamPerClean)
    {
        if (Dirt <= 0f || amount <= 0f) return;

        float removed = Mathf.Min(Dirt, amount);
        Dirt -= removed;
        Foam = Mathf.Min(1f, Foam + removed * foamPerClean);
        UpdateLooks();
    }

    /// <summary>すすぐ：泡を amount だけ流す（蛇口が呼ぶ）。汚れも泡もなくなった瞬間にきらきらっとさせる</summary>
    public void Rinse(float amount)
    {
        if (Foam <= 0f || amount <= 0f) return;

        Foam = Mathf.Max(0f, Foam - amount);
        UpdateLooks();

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

    private void UpdateLooks()
    {
        if (ownMaterial != null)
        {
            // 汚れ 1 → 汚れの色、汚れ 0 → きれいな色 の間をなめらかに変える
            Color dirtColor = DirtType == DirtType.Oil ? oilColor : dirtyColor;
            ownMaterial.color = Color.Lerp(cleanColor, dirtColor, Dirt);
        }

        if (bubbles != null)
        {
            // 泡が多いほど、たくさんの玉を、大きく出す
            for (int i = 0; i < bubbles.Length; i++)
            {
                bool visible = Foam > (float)i / bubbles.Length;
                bubbles[i].gameObject.SetActive(visible);
                if (visible)
                {
                    bubbles[i].localScale = bubbleBaseScales[i] * (0.5f + 0.5f * Foam);
                }
            }
        }
    }
}
