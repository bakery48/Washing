using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 手の見た目（仮）。箱を組み合わせた手のひら・指・親指・袖でできている。当たり判定はない。
/// ・物を持っているとき：皿なら手前の縁、スポンジなら上から包む位置に来て、指を曲げる
/// ・右手が空のとき：マウスカーソルの位置に浮かぶ（右手＝カーソル）
/// ・左手が空のとき：決まった休み位置に置いておく。スペースキーを押している間はカーソルの所へ伸ばす
/// 位置はなめらかに追いかける（ぴったり張り付くと機械っぽく見えるため）。
/// </summary>
public class HandVisual : MonoBehaviour
{
    // 手の大きさ(m)。指はローカルの +z 方向、手のひらは下向き
    private const float PalmWidth = 0.085f;
    private const float PalmLength = 0.09f;
    private const float PalmThickness = 0.025f;
    private const float FingerLength = 0.065f;
    private const float FingerWidth = 0.017f;

    [Tooltip("空の右手を浮かべる高さ(m)")]
    [SerializeField] private float hoverHeight = 0.3f;

    [Tooltip("追いかける速さ。大きいほどすぐ追いつく")]
    [SerializeField] private float followSpeed = 20f;

    [Tooltip("指を曲げ切ったときの角度(度)")]
    [SerializeField] private float maxCurlAngle = 75f;

    private bool isLeft;
    private HandSlot slot;
    private Camera cam;
    private Vector3 restPosition;

    private Transform[] fingerPivots;
    private Transform thumbPivot;
    private float curl;

    /// <summary>
    /// 手を作る。
    /// </summary>
    /// <param name="parent">親</param>
    /// <param name="isLeft">左手か</param>
    /// <param name="slot">この手が持っている物の状態（DishGrabber の左手・右手）</param>
    /// <param name="cam">カーソル位置を調べるカメラ</param>
    /// <param name="restPosition">空のときに休ませる位置（左手だけ使う）</param>
    /// <param name="skinMaterial">肌の見た目</param>
    /// <param name="sleeveMaterial">袖の見た目</param>
    public static HandVisual Create(Transform parent, bool isLeft, HandSlot slot, Camera cam, Vector3 restPosition,
        Material skinMaterial, Material sleeveMaterial)
    {
        GameObject root = new GameObject(isLeft ? "Left Hand" : "Right Hand");
        root.transform.SetParent(parent, false);
        root.transform.position = restPosition;

        HandVisual hand = root.AddComponent<HandVisual>();
        hand.isLeft = isLeft;
        hand.slot = slot;
        hand.cam = cam;
        hand.restPosition = restPosition;
        hand.Build(skinMaterial, sleeveMaterial);
        return hand;
    }

    private void Build(Material skin, Material sleeve)
    {
        Transform t = transform;

        // 手のひら
        PrimitiveBuilder.CreateBox("Palm", t, Vector3.zero, new Vector3(PalmWidth, PalmThickness, PalmLength), skin, false);

        // 袖（手首の後ろ）
        PrimitiveBuilder.CreateBox("Sleeve", t, new Vector3(0f, 0.004f, -PalmLength * 0.5f - 0.06f),
            new Vector3(PalmWidth * 0.95f, PalmThickness * 2f, 0.12f), sleeve, false);

        // 指4本。根元に「関節」となる空の GameObject を置き、それを回して指を曲げる
        fingerPivots = new Transform[4];
        float[] lengths = { 0.9f, 1f, 0.95f, 0.75f }; // 人差し指〜小指の長さの比
        for (int i = 0; i < 4; i++)
        {
            // 右手は親指が左側(-x)にあるので、人差し指は左寄り。左手は逆
            float side = isLeft ? 1f : -1f;
            float x = side * (PalmWidth * 0.5f - FingerWidth * 0.5f - i * (PalmWidth - FingerWidth) / 3f);

            Transform pivot = new GameObject("Finger Joint " + i).transform;
            pivot.SetParent(t, false);
            pivot.localPosition = new Vector3(x, 0f, PalmLength * 0.5f);

            float length = FingerLength * lengths[i];
            PrimitiveBuilder.CreateBox("Finger", pivot, new Vector3(0f, 0f, length * 0.5f),
                new Vector3(FingerWidth, FingerWidth, length), skin, false);
            fingerPivots[i] = pivot;
        }

        // 親指：手のひらの内側の横から、斜め前に伸びる
        float thumbSide = isLeft ? 1f : -1f;
        thumbPivot = new GameObject("Thumb Joint").transform;
        thumbPivot.SetParent(t, false);
        thumbPivot.localPosition = new Vector3(thumbSide * PalmWidth * 0.5f, -0.004f, -0.005f);
        thumbPivot.localRotation = Quaternion.Euler(0f, thumbSide * 45f, 0f);
        PrimitiveBuilder.CreateBox("Thumb", thumbPivot, new Vector3(0f, 0f, 0.025f),
            new Vector3(FingerWidth * 1.15f, FingerWidth * 1.1f, 0.05f), skin, false);
    }

    private void LateUpdate()
    {
        // 物の位置が決まった後（物理と DishGrabber の後）に手を動かすため、LateUpdate を使う
        Vector3 targetPosition;
        float targetCurl;

        if (slot.IsHolding && slot.Sponge != null)
        {
            // スポンジ：上から包むように持つ
            targetPosition = slot.Body.position + new Vector3(0f, 0.035f, -0.01f);
            targetCurl = 0.55f;
        }
        else if (slot.IsHolding && slot.Dish != null)
        {
            // 皿：手前の縁を、少し左右に寄せてつかむ（左手は左寄り、右手は右寄り）
            float radius = slot.Dish.Radius;
            float side = isLeft ? -1f : 1f;
            Vector3 dishCenter = slot.Body.position;
            targetPosition = dishCenter + new Vector3(side * radius * 0.4f, 0.018f, -radius * 0.95f);
            targetCurl = 1f;
        }
        else if ((!isLeft || slot.IsReaching) && TryGetCursorPoint(out Vector3 cursor))
        {
            // 空の右手、またはつかもうとしている左手：カーソルの位置に浮かぶ。
            // 指先がカーソルに来るよう少し手前に置き、両手が重ならないよう左右に少しずらす
            float side = isLeft ? -1f : 1f;
            targetPosition = cursor + new Vector3(side * 0.05f, 0f, -PalmLength * 0.5f);
            // つかもうとしている間は、指を少し曲げて「つかむ構え」にする
            targetCurl = slot.IsReaching ? 0.4f : 0.15f;
        }
        else
        {
            // 空の左手：休み位置
            targetPosition = restPosition;
            targetCurl = 0.3f;
        }

        // なめらかに追いかける（フレームレートが変わっても同じ速さになる書き方）
        float blend = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, blend);
        transform.rotation = Quaternion.identity; // 指は奥(+z)向き、手のひらは下向きのまま

        curl = Mathf.Lerp(curl, targetCurl, blend);
        ApplyCurl();
    }

    private void ApplyCurl()
    {
        // 関節を x 軸まわりに回すと、指先が下（手のひら側）に曲がる
        Quaternion fingerBend = Quaternion.Euler(curl * maxCurlAngle, 0f, 0f);
        foreach (Transform pivot in fingerPivots)
        {
            pivot.localRotation = fingerBend;
        }

        float thumbSide = isLeft ? 1f : -1f;
        thumbPivot.localRotation = Quaternion.Euler(curl * 35f, thumbSide * (45f - curl * 25f), 0f);
    }

    private bool TryGetCursorPoint(out Vector3 point)
    {
        point = Vector3.zero;
        Mouse mouse = Mouse.current;
        if (mouse == null || cam == null) return false;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        Plane plane = new Plane(Vector3.up, new Vector3(0f, hoverHeight, 0f));
        if (!plane.Raycast(ray, out float enter)) return false;

        point = ray.GetPoint(enter);
        return true;
    }
}
