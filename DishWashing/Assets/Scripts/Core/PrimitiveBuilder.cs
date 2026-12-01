using UnityEngine;

/// <summary>
/// 試作用の箱（Cube）を作る小さな道具。シンクやラックの壁・底を組み立てるのに使う。
/// </summary>
public static class PrimitiveBuilder
{
    /// <summary>
    /// 箱を1つ作る。
    /// </summary>
    /// <param name="name">ヒエラルキーに表示される名前</param>
    /// <param name="parent">親</param>
    /// <param name="localPosition">親から見た中心の位置</param>
    /// <param name="size">大きさ(m)</param>
    /// <param name="material">見た目</param>
    /// <param name="withCollider">当たり判定を残すか。見た目だけの飾りなら false</param>
    public static GameObject CreateBox(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool withCollider = true)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localScale = size;

        if (material != null)
        {
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        if (!withCollider)
        {
            Object.DestroyImmediate(box.GetComponent<Collider>());
        }

        return box;
    }
}
