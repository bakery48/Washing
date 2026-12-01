using UnityEngine;

/// <summary>
/// 皿の衝突音をまとめて鳴らす係。シーンに1つだけ置く（GameBootstrap と同じ GameObject）。
///
/// 音割れや騒がしすぎを防ぐため、次のようにしている。
/// ・AudioSource を最初に maxVoices 個だけ作り、それを使い回す（＝同時発音数の上限）
/// ・全部使用中なら、一番前に鳴り始めた（もうほぼ消えている）ものを止めて使う
/// ・たくさん鳴っているときほど、新しく鳴らす音を小さくする
/// </summary>
public class DishSoundPlayer : MonoBehaviour
{
    /// <summary>どこからでも呼べるように、自分自身を入れておく</summary>
    public static DishSoundPlayer Instance { get; private set; }

    [Header("同時発音")]
    [Tooltip("同時に鳴らせる音の数の上限。起動前に設定する（▶中に変えても反映されない）")]
    [SerializeField] private int maxVoices = 12;

    [Header("音量・音程")]
    [Tooltip("全体の音量")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.5f;

    [Tooltip("音程をランダムにずらす幅。0.08 なら ±8%")]
    [Range(0f, 0.3f)] [SerializeField] private float pitchRandomRange = 0.08f;

    [Header("立体音響")]
    [Tooltip("0 = 左右の区別なし、1 = 鳴った場所に応じて左右に振れる")]
    [Range(0f, 1f)] [SerializeField] private float spatialBlend = 0.5f;

    [Header("仮の音（起動時に生成）")]
    [Tooltip("音のバリエーションごとの基本周波数(Hz)。数を増やすと種類が増える")]
    [SerializeField] private float[] clinkFrequencies = { 1500f, 1800f, 2150f };

    [Tooltip("1つの音の長さ(秒)")]
    [SerializeField] private float clinkDuration = 0.35f;

    private AudioSource[] voices;
    private float[] voiceStartTimes;
    private AudioClip[] clips;

    private void Awake()
    {
        Instance = this;

        // 仮の音を作る
        clips = new AudioClip[clinkFrequencies.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i] = DishSoundGenerator.CreateClink("Clink " + i, clinkFrequencies[i], clinkDuration, 1000 + i);
        }

        // 音を鳴らす AudioSource を、上限の数だけ子オブジェクトとして作る
        voices = new AudioSource[Mathf.Max(1, maxVoices)];
        voiceStartTimes = new float[voices.Length];
        for (int i = 0; i < voices.Length; i++)
        {
            GameObject voiceObject = new GameObject("Voice " + i);
            voiceObject.transform.SetParent(transform, false);

            AudioSource source = voiceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            // カメラから数m の距離では音量が下がらないようにする（左右の定位だけ欲しいため）
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 5f;
            source.maxDistance = 30f;
            source.dopplerLevel = 0f; // 投げた皿の音程が速度で変わらないように

            voices[i] = source;
            voiceStartTimes[i] = -999f;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// 衝突音を1回鳴らす。
    /// </summary>
    /// <param name="position">鳴った場所</param>
    /// <param name="volume01">強さ（0〜1）。衝突の速さから計算した値</param>
    public void Play(Vector3 position, float volume01)
    {
        if (clips == null || clips.Length == 0) return;

        // 今鳴っている数を数えつつ、空いている AudioSource を探す
        int playingCount = 0;
        int freeIndex = -1;
        int oldestIndex = 0;
        for (int i = 0; i < voices.Length; i++)
        {
            if (voices[i].isPlaying)
            {
                playingCount++;
                if (voiceStartTimes[i] < voiceStartTimes[oldestIndex])
                {
                    oldestIndex = i;
                }
            }
            else if (freeIndex < 0)
            {
                freeIndex = i;
            }
        }

        // 空きがなければ、一番前に鳴り始めたものを止めて使う（もう小さくなっているので目立たない）
        int index = freeIndex >= 0 ? freeIndex : oldestIndex;
        AudioSource voice = voices[index];

        // たくさん鳴っているほど小さくする。1つなら等倍、4つ鳴っていれば 1/2 倍
        // （音を足し合わせたときに大きくなりすぎて割れるのを防ぐ）
        float crowdScale = 1f / Mathf.Sqrt(playingCount + 1);

        voice.Stop();
        voice.transform.position = position;
        voice.clip = clips[Random.Range(0, clips.Length)];
        voice.pitch = 1f + Random.Range(-pitchRandomRange, pitchRandomRange);
        voice.volume = Mathf.Clamp01(volume01) * masterVolume * crowdScale;
        voice.Play();
        voiceStartTimes[index] = Time.time;
    }
}
