using UnityEngine;

/// <summary>
/// 皿1枚に付けるコンポーネント。
/// M1 では「つかめる皿である」という目印と、画面外に落ちたときの復帰だけを担当する。
/// M3 以降で汚れの状態などをここに足していく予定。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Dish : MonoBehaviour
{
    [Tooltip("この高さより下に落ちたら、山の上に戻す")]
    public float fallLimitY = -3f;

    [Tooltip("落下したときに戻す位置（DishFactory が設定する）")]
    public Vector3 respawnPosition = new Vector3(0f, 1f, 0f);

    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        // 投げた皿が床の外へ飛んでいっても、皿が減らないように戻す。
        // 皿は割れない・失わない仕様なので、ペナルティなしで復帰させるだけ。
        if (body.position.y < fallLimitY)
        {
            Respawn();
        }
    }

    private void Respawn()
    {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = respawnPosition;
        body.rotation = Quaternion.identity;
    }
}
