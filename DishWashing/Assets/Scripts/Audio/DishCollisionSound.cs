using UnityEngine;

/// <summary>
/// 皿1枚に付けて、ぶつかったときに音を鳴らす。
/// 実際に鳴らすのは DishSoundPlayer で、ここは「鳴らすかどうか」と「どれくらいの強さか」を決める。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DishCollisionSound : MonoBehaviour
{
    [Tooltip("これより遅い衝突は鳴らさない(m/s)。積んだ皿の微振動で鳴り続けるのを防ぐ")]
    public float minImpactSpeed = 0.5f;

    [Tooltip("この速さ以上の衝突は最大音量(m/s)")]
    public float maxImpactSpeed = 4f;

    [Tooltip("一番弱い衝突（minImpactSpeed ちょうど）のときの音量")]
    [Range(0f, 1f)] public float minVolume = 0.08f;

    [Tooltip("同じ皿が続けて鳴るまでの最短間隔(秒)。跳ねた瞬間に何度も鳴るのを防ぐ")]
    public float cooldown = 0.05f;

    // 皿同士がぶつかると、両方の皿で OnCollisionEnter が呼ばれる。
    // 2回鳴らないよう、番号の小さい方だけが鳴らすために使う
    private static int nextId;
    private int id;

    private float lastPlayTime = -999f;

    private void Awake()
    {
        id = nextId++;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // 1. 衝突の強さ。弱すぎる衝突は鳴らさない
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;

        // 2. 相手も皿なら、番号の小さい方だけが鳴らす
        if (collision.rigidbody != null)
        {
            DishCollisionSound other = collision.rigidbody.GetComponent<DishCollisionSound>();
            if (other != null && other.id < id) return;
        }

        // 3. 続けて鳴りすぎないようにする
        if (Time.time - lastPlayTime < cooldown) return;

        DishSoundPlayer player = DishSoundPlayer.Instance;
        if (player == null) return;

        lastPlayTime = Time.time;

        // 速さを 0〜1 に直し、音量にする。弱い衝突は小さく、叩きつけると大きく
        float strength = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, speed);
        float volume = Mathf.Lerp(minVolume, 1f, strength);

        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        player.Play(point, volume);
    }
}
