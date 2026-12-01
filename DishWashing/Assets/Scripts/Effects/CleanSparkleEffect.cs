using UnityEngine;

/// <summary>
/// 皿がきれいになった瞬間の「きらきらっ」というエフェクトと効果音（どちらも仮の表現）。
/// パーティクル（光の粒）を1つだけ作っておき、きれいになった皿の位置へ動かして粒を出す。
/// 見た目の素材がまだないので、粒の画像も効果音もコードで作っている。
/// </summary>
public class CleanSparkleEffect : MonoBehaviour
{
    /// <summary>どこからでも呼べるように、自分自身を入れておく</summary>
    public static CleanSparkleEffect Instance { get; private set; }

    [Header("光の粒")]
    [Tooltip("1回に出す粒の数")]
    [SerializeField] private int particleCount = 24;

    [Tooltip("粒を出す範囲の半径(m)。皿の大きさくらい")]
    [SerializeField] private float radius = 0.13f;

    [Tooltip("粒の色（白〜この色の間でランダム）")]
    [SerializeField] private Color sparkleColor = new Color(1f, 0.92f, 0.55f);

    [Header("効果音")]
    [Range(0f, 1f)] [SerializeField] private float volume = 0.35f;

    [Tooltip("音程をランダムにずらす幅")]
    [Range(0f, 0.2f)] [SerializeField] private float pitchRandomRange = 0.04f;

    private ParticleSystem particles;
    private AudioSource audioSource;
    private AudioClip sparkleClip;

    private void Awake()
    {
        Instance = this;
        particles = CreateParticleSystem();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // ご褒美の音なので、どこで鳴っても同じ大きさで聞こえるようにする
        sparkleClip = DishSoundGenerator.CreateSparkle("Sparkle");
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>指定した位置で、きらきらっとさせる</summary>
    public void Play(Vector3 position)
    {
        // 粒は「ワールド座標」で動くので、出す場所へ動かしても、前に出した粒はその場に残る
        particles.transform.position = position;
        particles.Emit(particleCount);

        audioSource.pitch = 1f + Random.Range(-pitchRandomRange, pitchRandomRange);
        audioSource.PlayOneShot(sparkleClip, volume);
    }

    private ParticleSystem CreateParticleSystem()
    {
        GameObject effectObject = new GameObject("Clean Sparkle Particles");
        effectObject.transform.SetParent(transform, false);

        ParticleSystem system = effectObject.AddComponent<ParticleSystem>();
        // AddComponent した直後は再生中なので、設定を変える前に止める
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // ---- 粒の基本の性質 ----
        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);  // 0.4〜0.8秒で消える
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);     // ふわっと広がる速さ
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);    // 粒の大きさ(m)
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, sparkleColor);
        main.gravityModifier = -0.05f;                                     // 少しだけ上へ昇る
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1000;

        // 自動では出さない（Play で Emit したときだけ出す）
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;

        // 皿のまわりの球の中から出す
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;

        // 大きさ：ぱっと大きくなって、すっと小さくなる（またたく感じ）
        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // 色：だんだん暗く透明にして消す（加算合成なので、黒くなる＝見えなくなる）
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.black, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        // くるっと回る
        ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

        ParticleSystemRenderer particleRenderer = effectObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = CreateSparkleMaterial();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard; // 常にカメラの方を向く

        // ループ再生にしておき、粒は Emit で出す
        system.Play();
        return system;
    }

    /// <summary>
    /// 光の粒用のマテリアル。URP のパーティクル用シェーダーで、加算合成（重なるほど明るくなる）にする。
    /// </summary>
    private static Material CreateSparkleMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            // 見つからないときの予備（URP でも使える内蔵シェーダー）
            shader = Shader.Find("Sprites/Default");
        }

        Material material = new Material(shader);
        Texture2D texture = CreateSparkleTexture(64);
        material.mainTexture = texture;
        material.SetTexture("_BaseMap", texture);

        // 加算合成の設定（エディタの Inspector で Surface = Transparent, Blending = Additive にするのと同じ）
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return material;
    }

    /// <summary>
    /// 十字に光る星の画像をコードで描く。真ん中がぼんやり光り、縦横に細い光の筋が伸びる。
    /// </summary>
    private static Texture2D CreateSparkleTexture(int resolution)
    {
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[resolution * resolution];
        for (int py = 0; py < resolution; py++)
        {
            for (int px = 0; px < resolution; px++)
            {
                // 画像の中心を (0,0)、端を ±1 とした座標
                float x = (px + 0.5f) / resolution * 2f - 1f;
                float y = (py + 0.5f) / resolution * 2f - 1f;
                float distance = Mathf.Sqrt(x * x + y * y);

                float glow = Mathf.Exp(-distance * distance * 14f);                    // 真ん中のぼんやりした光
                float crossX = Mathf.Exp(-Mathf.Abs(y) * 30f) * Mathf.Exp(-Mathf.Abs(x) * 3f); // 横の筋
                float crossY = Mathf.Exp(-Mathf.Abs(x) * 30f) * Mathf.Exp(-Mathf.Abs(y) * 3f); // 縦の筋
                float edgeFade = Mathf.Clamp01(1f - distance);                          // 四角い端が見えないように

                float value = Mathf.Clamp01((glow * 0.8f + crossX + crossY) * edgeFade);
                pixels[py * resolution + px] = new Color(value, value, value, value);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
