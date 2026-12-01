using UnityEngine;

/// <summary>
/// ゲームの起動役。シーンに置く唯一のコンポーネント。
/// 床・皿・カメラ位置などを、▶ を押したときにすべてコードで作る。
///
/// RequireComponent により、エディタでこれを付けると DishGrabber も自動で付く。
/// （つかみ操作の数値を Inspector で調整・保存できるようにするため）
/// </summary>
[RequireComponent(typeof(DishGrabber))]
public class GameBootstrap : MonoBehaviour
{
    [Header("床")]
    [Tooltip("床の一辺の長さ(m)")]
    [SerializeField] private float floorSize = 4f;
    [SerializeField] private Color floorColor = new Color(0.45f, 0.47f, 0.5f);

    [Header("皿")]
    [SerializeField] private int dishCount = 10;
    [Tooltip("直径(m)。一般的な平皿は 0.2〜0.27 くらい")]
    [SerializeField] private float dishDiameter = 0.25f;
    [Tooltip("厚み(m)。薄すぎると物理が不安定になるので、本物より少し厚めにしている")]
    [SerializeField] private float dishThickness = 0.025f;
    [Tooltip("重さ(kg)")]
    [SerializeField] private float dishMass = 0.4f;
    [Tooltip("積むときの皿同士のすき間(m)。0だと生成直後に重なって弾け飛ぶことがある")]
    [SerializeField] private float stackGap = 0.004f;
    [Tooltip("皿の山の位置（床の上の水平位置）")]
    [SerializeField] private Vector3 pilePosition = new Vector3(0f, 0f, 0f);
    [SerializeField] private Color dishColor = new Color(0.95f, 0.95f, 0.92f);

    [Header("皿の物理素材")]
    [Range(0f, 1f)] [SerializeField] private float dishFriction = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float dishBounciness = 0.1f;

    [Header("カメラ（仮：固定か可動かは未決定）")]
    [SerializeField] private Vector3 cameraPosition = new Vector3(0f, 1.5f, -1.5f);
    [SerializeField] private Vector3 cameraLookAt = new Vector3(0f, 0.15f, 0f);

    private void Start()
    {
        SetupCamera();
        SetupLight();
        // 皿を作る前に音の係を用意する（生成直後の衝突でも鳴らせるように）
        SetupSound();

        // 床を先に作り、その既定マテリアル(URP の Lit)を皿の色違いマテリアルの元にする
        Material baseMaterial = CreateFloor();
        CreateDishPile(baseMaterial);
    }

    private void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            // シーンにカメラがなければ作る
            GameObject camObject = new GameObject("Main Camera");
            camObject.tag = "MainCamera";
            cam = camObject.AddComponent<Camera>();
            camObject.AddComponent<AudioListener>();
        }

        cam.transform.position = cameraPosition;
        cam.transform.LookAt(cameraLookAt);
        // 手元の皿を近くで見るので、近くが切れないようにする
        cam.nearClipPlane = 0.05f;

        DishGrabber grabber = GetComponent<DishGrabber>();
        grabber.targetCamera = cam;
    }

    private void SetupLight()
    {
        // テンプレートのシーンには Directional Light がある。なければ作る
        if (FindAnyObjectByType<Light>() != null) return;

        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private void SetupSound()
    {
        // Inspector で DishSoundPlayer を付けてあればそれを使う（値を調整・保存できる）。
        // 付けていなければ、既定値のまま実行時に付ける
        if (GetComponent<DishSoundPlayer>() == null)
        {
            gameObject.AddComponent<DishSoundPlayer>();
        }
    }

    private Material CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(transform, false);
        // 厚み 0.2m の板。上面がちょうど y=0 になるように半分下げる
        floor.transform.localScale = new Vector3(floorSize, 0.2f, floorSize);
        floor.transform.position = new Vector3(0f, -0.1f, 0f);

        MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
        Material baseMaterial = renderer.sharedMaterial;

        Material floorMaterial = new Material(baseMaterial);
        floorMaterial.color = floorColor;
        renderer.sharedMaterial = floorMaterial;

        return baseMaterial;
    }

    private void CreateDishPile(Material baseMaterial)
    {
        Transform pileParent = new GameObject("Dishes").transform;
        pileParent.SetParent(transform, false);

        Material dishMaterial = new Material(baseMaterial);
        dishMaterial.color = dishColor;

        PhysicsMaterial dishPhysics = new PhysicsMaterial("Dish");
        dishPhysics.dynamicFriction = dishFriction;
        dishPhysics.staticFriction = dishFriction;
        dishPhysics.bounciness = dishBounciness;

        // 落ちた皿を戻す位置：山のてっぺんより少し上
        float pileHeight = dishCount * (dishThickness + stackGap);
        Vector3 respawn = new Vector3(pilePosition.x, pileHeight + 0.5f, pilePosition.z);

        for (int i = 0; i < dishCount; i++)
        {
            // 下から順に積む。少しだけ水平にずらして、手で積んだような山にする
            float y = dishThickness * 0.5f + i * (dishThickness + stackGap);
            Vector3 jitter = new Vector3(Random.Range(-0.01f, 0.01f), 0f, Random.Range(-0.01f, 0.01f));
            Vector3 position = new Vector3(pilePosition.x, y, pilePosition.z) + jitter;

            Dish dish = DishFactory.CreateDish(
                position, dishDiameter, dishThickness, dishMass,
                dishMaterial, dishPhysics, pileParent);
            dish.name = "Dish " + (i + 1);
            dish.respawnPosition = respawn;
        }
    }
}
