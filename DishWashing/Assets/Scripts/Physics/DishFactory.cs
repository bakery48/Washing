using UnityEngine;

/// <summary>
/// 皿の GameObject をコードで組み立てる。
/// 試作段階なので見た目は Cylinder プリミティブを平たくしたもの。
/// 後でモデルに差し替えるときは、このクラスの中だけを直せばよい。
/// </summary>
public static class DishFactory
{
    /// <summary>
    /// 皿を1枚作る。
    /// </summary>
    /// <param name="position">中心の位置</param>
    /// <param name="diameter">直径（m）</param>
    /// <param name="thickness">厚み（m）</param>
    /// <param name="mass">重さ（kg）</param>
    /// <param name="material">見た目のマテリアル（null なら既定のまま）</param>
    /// <param name="physicsMaterial">摩擦・跳ね返りの設定</param>
    /// <param name="parent">ヒエラルキー上の親（整理用）</param>
    public static Dish CreateDish(
        Vector3 position,
        float diameter,
        float thickness,
        float mass,
        Material material,
        PhysicsMaterial physicsMaterial,
        Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Dish";
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        // Unity の Cylinder は「直径1m・高さ2m」なので、高さ方向は厚みの半分を掛ける
        go.transform.localScale = new Vector3(diameter, thickness * 0.5f, diameter);

        // Cylinder に最初から付いている CapsuleCollider は、両端が丸いので皿が積めない。
        // 削除して、見た目と同じ形の凸 MeshCollider に置き換える。
        // Destroy だとフレームの終わりまで残り、一瞬コライダーが2つになるため DestroyImmediate を使う。
        Object.DestroyImmediate(go.GetComponent<Collider>());

        MeshCollider meshCollider = go.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        meshCollider.convex = true; // Rigidbody で動かすコライダーは convex 必須
        meshCollider.sharedMaterial = physicsMaterial;

        if (material != null)
        {
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        Rigidbody body = go.AddComponent<Rigidbody>();
        body.mass = mass;
        // 皿は薄いので、速く動くと1フレームで他の皿を通り抜けてしまう。連続衝突判定で防ぐ。
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // 物理の更新(50回/秒)と描画のずれによるカクつきを補間で抑える
        body.interpolation = RigidbodyInterpolation.Interpolate;
        // 積み重ねを安定させるため、物理計算の反復回数を既定(6)より増やす
        body.solverIterations = 12;
        body.solverVelocityIterations = 4;

        Dish dish = go.AddComponent<Dish>();

        // ぶつかったときに音を鳴らす（M2）
        go.AddComponent<DishCollisionSound>();

        return dish;
    }
}
