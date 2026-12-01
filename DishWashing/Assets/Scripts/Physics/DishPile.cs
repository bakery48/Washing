using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 汚れた皿の山。皿を作り、「皿の量」の強化が上がったら皿を足す。
/// 洗い終わった皿や、床の外に落ちた皿は、ここから山の上に落ちてくる。
/// </summary>
public class DishPile : MonoBehaviour
{
    // ---- 皿の作り方（GameBootstrap が Build の前に設定する） ----
    [HideInInspector] public float dishDiameter;
    [HideInInspector] public float dishThickness;
    [HideInInspector] public float dishMass;
    [HideInInspector] public float stackGap;
    [HideInInspector] public Material dishMaterial;
    [HideInInspector] public PhysicsMaterial dishPhysics;
    [HideInInspector] public Color cleanColor;
    [HideInInspector] public Color dirtyColor;
    [HideInInspector] public Color oilColor;
    [HideInInspector] public Material foamMaterial;

    [Tooltip("山のてっぺんから、どれだけ上に皿を落とすか(m)")]
    [SerializeField] private float dropHeight = 0.35f;

    private readonly List<Dish> dishes = new List<Dish>();
    private Upgrades upgrades;

    // 同じ瞬間に何枚も落とすときに、空中で重ならないよう高さをずらすための記録
    private float lastDropTime = -999f;
    private int dropsInBurst;

    /// <summary>今ある皿の枚数</summary>
    public int Count => dishes.Count;

    /// <summary>
    /// 最初の皿を積む。設定（public の値）を入れてから呼ぶ。
    /// </summary>
    public void Build(Upgrades upgradesToWatch)
    {
        upgrades = upgradesToWatch;
        upgrades.Changed += OnUpgradeChanged;

        // 最初の皿はきれいに積んだ状態で作る
        for (int i = 0; i < GameBalance.DishCountBase; i++)
        {
            float y = dishThickness * 0.5f + i * (dishThickness + stackGap);
            Vector3 jitter = new Vector3(Random.Range(-0.01f, 0.01f), 0f, Random.Range(-0.01f, 0.01f));
            CreateDish(transform.position + new Vector3(0f, y, 0f) + jitter);
        }
    }

    private void OnDestroy()
    {
        if (upgrades != null)
        {
            upgrades.Changed -= OnUpgradeChanged;
        }
    }

    private void OnUpgradeChanged(UpgradeId id)
    {
        if (id != UpgradeId.DishCount) return;

        // 目標の枚数になるまで、山の上から皿を降らせる
        int target = GameBalance.DishCountBase + upgrades.GetLevel(UpgradeId.DishCount) * GameBalance.DishesPerLevel;
        while (dishes.Count < target)
        {
            CreateDish(GetDropPosition());
        }
    }

    /// <summary>
    /// 皿を落とす位置。山のてっぺんを真上からのレイで調べて、その少し上にする。
    /// （皿の枚数が増えて山が高くなっても、山の中に出現しないように）
    /// </summary>
    public Vector3 GetDropPosition()
    {
        Vector3 center = transform.position;
        float topY = center.y;

        Ray down = new Ray(center + Vector3.up * 5f, Vector3.down);
        if (Physics.Raycast(down, out RaycastHit hit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            topY = hit.point.y;
        }

        // 同じ瞬間（0.2秒以内）に続けて落とすなら、1枚ごとに少しずつ高くする
        if (Time.time - lastDropTime < 0.2f)
        {
            dropsInBurst++;
        }
        else
        {
            dropsInBurst = 0;
        }
        lastDropTime = Time.time;

        float y = topY + dropHeight + dropsInBurst * (dishThickness + 0.04f);
        Vector3 jitter = new Vector3(Random.Range(-0.02f, 0.02f), 0f, Random.Range(-0.02f, 0.02f));
        return new Vector3(center.x, y, center.z) + jitter;
    }

    private void CreateDish(Vector3 position)
    {
        Dish dish = DishFactory.CreateDish(position, dishDiameter, dishThickness, dishMass,
            dishMaterial, dishPhysics, transform);
        dish.name = "Dish " + (dishes.Count + 1);
        dish.pile = this;
        dish.cleanColor = cleanColor;
        dish.dirtyColor = dirtyColor;
        dish.oilColor = oilColor;
        dish.SetupFoam(foamMaterial);
        dish.SetDirt(CleaningRules.RollDirtType(Random.value));
        dishes.Add(dish);
    }
}
