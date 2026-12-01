using UnityEngine;

/// <summary>
/// 皿1枚に付けるコンポーネント。
/// ・つかめる皿である目印
/// ・汚れの状態（1 = 真っ汚れ 〜 0 = きれい）と、それに合わせた色
/// ・画面外に落ちたときの復帰、ラックに置かれた後の「汚れた皿として山に戻る」処理
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Dish : MonoBehaviour
{
    [Tooltip("この高さより下に落ちたら、山の上に戻す")]
    public float fallLimitY = -3f;

    [Tooltip("山に戻すときの位置（DishFactory が設定する）")]
    public Vector3 respawnPosition = new Vector3(0f, 1f, 0f);

    [Tooltip("きれいなときの色")]
    public Color cleanColor = new Color(0.95f, 0.95f, 0.92f);

    [Tooltip("汚れているときの色")]
    public Color dirtyColor = new Color(0.45f, 0.33f, 0.2f);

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

    /// <summary>汚れを amount だけ落とす（シンクが呼ぶ）</summary>
    public void Clean(float amount)
    {
        if (IsClean || amount <= 0f) return;

        Dirt = Mathf.Max(0f, Dirt - amount);
        UpdateColor();
    }

    /// <summary>汚れた状態に戻して、皿の山の上に落とす（ラックでお金になった後に呼ばれる）</summary>
    public void ResetAsDirty()
    {
        Dirt = 1f;
        IsHeld = false;
        UpdateColor();
        MoveToPile();
    }

    private void MoveToPile()
    {
        // 同じ場所に重ねて出すと弾け飛ぶので、少しだけ水平にずらす
        Vector3 jitter = new Vector3(Random.Range(-0.02f, 0.02f), 0f, Random.Range(-0.02f, 0.02f));

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = respawnPosition + jitter;
        body.rotation = Quaternion.identity;
    }

    private void UpdateColor()
    {
        // 汚れ 1 → dirtyColor、汚れ 0 → cleanColor の間をなめらかに変える
        ownMaterial.color = Color.Lerp(cleanColor, dirtyColor, Dirt);
    }
}
