using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// マテリアルを作る小さな道具。
/// </summary>
public static class MaterialUtil
{
    /// <summary>元のマテリアルを複製して色だけ変える</summary>
    public static Material Colored(Material source, Color color)
    {
        Material material = new Material(source);
        material.color = color;
        return material;
    }

    /// <summary>
    /// URP の Lit マテリアルを複製して、半透明（後ろが透けて見える）にする。水などに使う。
    /// エディタの Inspector で「Surface Type を Transparent にする」のと同じ設定を、コードで行っている。
    /// </summary>
    /// <param name="source">元のマテリアル（色はこれを使う）</param>
    /// <param name="alpha">不透明度。小さいほど透ける</param>
    /// <param name="smoothness">つるつる度。大きいほど光を反射して水っぽくなる</param>
    public static Material Transparent(Material source, float alpha, float smoothness)
    {
        Material material = new Material(source);

        material.SetFloat("_Surface", 1f); // 0 = 不透明, 1 = 半透明
        material.SetFloat("_Blend", 0f);   // 半透明の混ぜ方：0 = 普通のアルファブレンド
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);  // 透ける物は奥行きを書き込まない（後ろの物が隠れないように）
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
        // 奥行きだけを書くパスと影のパスを切る（後ろの物が隠れたり、影が出たりしないように）
        material.SetShaderPassEnabled("DepthOnly", false);
        material.SetShaderPassEnabled("ShadowCaster", false);

        Color color = material.color;
        color.a = alpha;
        material.color = color;
        material.SetFloat("_Smoothness", smoothness);

        return material;
    }
}
