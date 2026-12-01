using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 蛇口。水がずっと出ていて、水の下に入った皿の泡を流す（すすぎ）。
/// 汚れも泡もなくなった皿はきらきらっと光る（Dish.Rinse の中で呼ばれる）。
/// 置き場所（シンクの奥の壁の上）は Sink が決める。
/// </summary>
public class Faucet : MonoBehaviour
{
    private const float SpoutHeight = 0.42f;  // 壁の上から、水の出口までの高さ(m)
    private const float SpoutReach = 0.16f;   // 壁から手前へ、水の出口までの長さ(m)
    private const float StreamWidth = 0.03f;  // 流れる水の太さ(m)
    private const float RinseZoneWidth = 0.16f; // すすげる範囲の幅(m)。水の筋より少し太くして、当てやすくする

    // 今、水の下にいる皿
    private readonly HashSet<Dish> dishesUnderWater = new HashSet<Dish>();

    /// <summary>
    /// 蛇口を作る。置き場所は、呼んだ側（Sink）が transform.localPosition で決める。
    /// </summary>
    /// <param name="parent">親（シンク）</param>
    /// <param name="wallHeight">シンクの壁の高さ(m)。水の筋をシンクの底まで届かせるのに使う</param>
    /// <param name="metalMaterial">蛇口の見た目</param>
    /// <param name="streamMaterial">流れる水の見た目（半透明）</param>
    public static Faucet Create(Transform parent, float wallHeight, Material metalMaterial, Material streamMaterial)
    {
        GameObject root = new GameObject("Faucet");
        root.transform.SetParent(parent, false);
        Transform t = root.transform;

        // 縦の柱と、手前に伸びる口。当たり判定はなし（皿を運ぶときに引っかからないように）
        PrimitiveBuilder.CreateBox("Post", t, new Vector3(0f, SpoutHeight * 0.5f, 0.01f),
            new Vector3(0.035f, SpoutHeight + 0.02f, 0.035f), metalMaterial, false);
        PrimitiveBuilder.CreateBox("Spout", t, new Vector3(0f, SpoutHeight, 0.01f - SpoutReach * 0.5f),
            new Vector3(0.03f, 0.03f, SpoutReach + 0.03f), metalMaterial, false);

        // 流れる水：出口からシンクの底まで届く細い円柱
        float top = SpoutHeight - 0.015f;
        float bottom = -wallHeight;          // 壁の上から見て、シンクの底の高さ
        float length = top - bottom;
        Vector3 streamCenter = new Vector3(0f, (top + bottom) * 0.5f, -SpoutReach);

        GameObject stream = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stream.name = "Water Stream";
        DestroyImmediate(stream.GetComponent<Collider>());
        stream.transform.SetParent(t, false);
        stream.transform.localPosition = streamCenter;
        // Cylinder は高さ 2 なので、高さ方向は長さの半分を掛ける
        stream.transform.localScale = new Vector3(StreamWidth, length * 0.5f, StreamWidth);
        MeshRenderer streamRenderer = stream.GetComponent<MeshRenderer>();
        streamRenderer.sharedMaterial = streamMaterial;
        streamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // すすぎの判定（水の筋のまわり）
        BoxCollider zone = root.AddComponent<BoxCollider>();
        zone.isTrigger = true;
        zone.center = streamCenter;
        zone.size = new Vector3(RinseZoneWidth, length, RinseZoneWidth);

        // 水の流れる音（ずっと鳴らしておく。小さめ）
        AudioSource water = stream.AddComponent<AudioSource>();
        water.clip = DishSoundGenerator.CreateRunningWater("Running Water");
        water.loop = true;
        water.volume = 0.12f;
        water.spatialBlend = 0.5f;
        water.rolloffMode = AudioRolloffMode.Linear;
        water.minDistance = 5f;
        water.maxDistance = 30f;
        water.Play();

        return root.AddComponent<Faucet>();
    }

    private void OnTriggerEnter(Collider other)
    {
        Dish dish = other.GetComponentInParent<Dish>();
        if (dish != null)
        {
            dishesUnderWater.Add(dish);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Dish dish = other.GetComponentInParent<Dish>();
        if (dish != null)
        {
            dishesUnderWater.Remove(dish);
        }
    }

    private void FixedUpdate()
    {
        float amount = GameBalance.RinsePerSecond * Time.fixedDeltaTime;

        foreach (Dish dish in dishesUnderWater)
        {
            if (dish != null)
            {
                dish.Rinse(amount);
            }
        }
    }
}
