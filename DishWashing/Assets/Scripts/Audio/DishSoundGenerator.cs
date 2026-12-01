using UnityEngine;

/// <summary>
/// 仮の皿の衝突音を、音声ファイルなしでコードから作る。
/// 本物の音声素材が用意できたら、このクラスは使わなくなる想定。
///
/// 作り方：陶器の皿を叩いたときの「カチン」に近づけるため、
/// 整数倍ではない（＝金属的・陶器的に聞こえる）複数の周波数のサイン波を重ね、
/// それぞれを指数関数的に減衰させる。高い音ほど早く消える。
/// 叩いた瞬間の「カッ」という感じは、ごく短いノイズで出す。
/// </summary>
public static class DishSoundGenerator
{
    // 基本の周波数に対する倍率。円い板が振動するときの比率に近い値（仮）
    private static readonly float[] PartialRatios = { 1.00f, 2.32f, 4.25f, 6.63f };
    // それぞれの音の大きさ
    private static readonly float[] PartialAmplitudes = { 1.00f, 0.55f, 0.30f, 0.15f };
    // それぞれの減衰の速さ（1秒あたり）。大きいほど早く消える
    private static readonly float[] PartialDecays = { 16f, 24f, 36f, 52f };

    /// <summary>
    /// 「カチン」という短い音を1つ作る。
    /// </summary>
    /// <param name="name">クリップ名（デバッグ用）</param>
    /// <param name="baseFrequency">一番低い成分の周波数(Hz)。高いほど小さい皿っぽくなる</param>
    /// <param name="duration">長さ(秒)</param>
    /// <param name="seed">乱数の種。変えると同じ設定でも少し違う音になる</param>
    public static AudioClip CreateClink(string name, float baseFrequency, float duration, int seed)
    {
        int sampleRate = AudioSettings.outputSampleRate;
        int sampleCount = Mathf.Max(1, (int)(sampleRate * duration));
        float[] data = new float[sampleCount];

        System.Random random = new System.Random(seed);

        // 成分ごとに、少しだけ周波数をずらし、開始位相をばらばらにする（機械的な音を避ける）
        int partialCount = PartialRatios.Length;
        float[] frequencies = new float[partialCount];
        float[] phases = new float[partialCount];
        for (int k = 0; k < partialCount; k++)
        {
            float detune = 1f + (float)(random.NextDouble() * 0.02 - 0.01); // ±1%
            frequencies[k] = baseFrequency * PartialRatios[k] * detune;
            phases[k] = (float)(random.NextDouble() * Mathf.PI * 2.0);
        }

        float peak = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            for (int k = 0; k < partialCount; k++)
            {
                float envelope = Mathf.Exp(-PartialDecays[k] * t);
                sample += PartialAmplitudes[k] * envelope * Mathf.Sin(2f * Mathf.PI * frequencies[k] * t + phases[k]);
            }

            // 叩いた瞬間のノイズ（数ミリ秒で消える）
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            sample += 0.4f * noise * Mathf.Exp(-t * 400f);

            // 最初の1ミリ秒で音量を0から立ち上げる。いきなり始めると「プツッ」とノイズが乗るため
            sample *= Mathf.Clamp01(t / 0.001f);

            data[i] = sample;
            peak = Mathf.Max(peak, Mathf.Abs(sample));
        }

        // 一番大きいところが 0.9 になるようにそろえる（どのクリップも同じくらいの音量にするため）
        if (peak > 0f)
        {
            float scale = 0.9f / peak;
            for (int i = 0; i < sampleCount; i++)
            {
                data[i] *= scale;
            }
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// 皿がきれいになったときの「キラーン」という音を作る（仮の音）。
    /// 高い音を少しずつずらして順に鳴らし（ソ・ド・ミ・ソ の上昇）、鈴のように減衰させる。
    /// </summary>
    public static AudioClip CreateSparkle(string name)
    {
        // 鳴らす音の高さ(Hz)：G6, C7, E7, G7
        float[] notes = { 1568f, 2093f, 2637f, 3136f };
        const float noteInterval = 0.045f; // 音と音の間隔(秒)
        const float decay = 9f;            // 減衰の速さ
        const float duration = 0.75f;

        int sampleRate = AudioSettings.outputSampleRate;
        int sampleCount = (int)(sampleRate * duration);
        float[] data = new float[sampleCount];

        float peak = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0f;

            for (int n = 0; n < notes.Length; n++)
            {
                float local = t - n * noteInterval; // この音が鳴り始めてからの時間
                if (local < 0f) continue;

                float envelope = Mathf.Exp(-decay * local) * Mathf.Clamp01(local / 0.002f);
                float amplitude = 1f - n * 0.12f; // 後の音ほど少し小さく
                // 基本の音に、2倍の高さの音を少し混ぜて鈴っぽくする
                float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * local)
                           + 0.3f * Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * local);
                sample += amplitude * envelope * wave;
            }

            data[i] = sample;
            peak = Mathf.Max(peak, Mathf.Abs(sample));
        }

        if (peak > 0f)
        {
            float scale = 0.9f / peak;
            for (int i = 0; i < sampleCount; i++)
            {
                data[i] *= scale;
            }
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// 蛇口から水が流れる「サー」という音（ループ再生用、仮の音）。
    /// ノイズを「なめらかにする処理（ローパスフィルター）」に通して、耳に痛い高い成分を減らしている。
    /// </summary>
    public static AudioClip CreateRunningWater(string name)
    {
        const float duration = 2f;
        int sampleRate = AudioSettings.outputSampleRate;
        int sampleCount = (int)(sampleRate * duration);
        float[] data = new float[sampleCount];

        System.Random random = new System.Random(42);
        float smooth = 0f;
        float peak = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            // 前の値に少しずつ近づける＝高い音が削れて、柔らかいノイズになる
            smooth += 0.25f * (noise - smooth);
            // ゆっくり揺らして、水の流れのムラを出す
            float t = (float)i / sampleRate;
            float wobble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 3f * t);
            data[i] = smooth * wobble;
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }

        // ループのつなぎ目で「プツッ」と鳴らないよう、最初と最後を少しだけ重ねてなじませる
        int fade = sampleRate / 20; // 0.05秒
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            data[i] = data[i] * w + data[sampleCount - fade + i] * (1f - w);
        }
        System.Array.Resize(ref data, sampleCount - fade);

        Normalize(data, peak, 0.8f);
        return MakeClip(name, data, sampleRate);
    }

    /// <summary>
    /// スポンジに洗剤がついたときの「ぷしゅっ」という音（仮の音）。
    /// 上がっていく音程の短い泡の音を2つ重ねる。
    /// </summary>
    public static AudioClip CreateRefill(string name)
    {
        const float duration = 0.25f;
        int sampleRate = AudioSettings.outputSampleRate;
        int sampleCount = (int)(sampleRate * duration);
        float[] data = new float[sampleCount];

        float peak = 0f;
        float phaseA = 0f;
        float phaseB = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            // 音程が上がっていく（ポコッという泡の音）
            float freqA = 500f + 1400f * t / duration;
            float freqB = 800f + 1800f * t / duration;
            phaseA += 2f * Mathf.PI * freqA / sampleRate;
            phaseB += 2f * Mathf.PI * freqB / sampleRate;

            float envA = Mathf.Exp(-t * 25f);
            float tb = t - 0.06f;
            float envB = tb > 0f ? Mathf.Exp(-tb * 25f) : 0f;

            float sample = envA * Mathf.Sin(phaseA) + 0.7f * envB * Mathf.Sin(phaseB);
            sample *= Mathf.Clamp01(t / 0.002f);
            data[i] = sample;
            peak = Mathf.Max(peak, Mathf.Abs(sample));
        }

        Normalize(data, peak, 0.9f);
        return MakeClip(name, data, sampleRate);
    }

    /// <summary>
    /// 洗剤がないときの「ブッ」という低い音（仮の音）。
    /// </summary>
    public static AudioClip CreateBuzz(string name)
    {
        const float duration = 0.15f;
        int sampleRate = AudioSettings.outputSampleRate;
        int sampleCount = (int)(sampleRate * duration);
        float[] data = new float[sampleCount];

        float peak = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            // 低い音に倍音を混ぜて「ブッ」とさせ、最後に消えるようにする
            float wave = Mathf.Sin(2f * Mathf.PI * 160f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 320f * t);
            float envelope = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((duration - t) / 0.03f);
            data[i] = wave * envelope;
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }

        Normalize(data, peak, 0.8f);
        return MakeClip(name, data, sampleRate);
    }

    // 一番大きいところが target になるようにそろえる
    private static void Normalize(float[] data, float peak, float target)
    {
        if (peak <= 0f) return;
        float scale = target / peak;
        for (int i = 0; i < data.Length; i++)
        {
            data[i] *= scale;
        }
    }

    private static AudioClip MakeClip(string name, float[] data, int sampleRate)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
