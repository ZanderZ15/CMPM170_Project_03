using UnityEngine;

public class UpgradePickup : MonoBehaviour
{
    public enum UpgradeType
    {
        ProjectileCount,
        ProjectileSpeed
    }

    const float PickupRadius = 1.0f;
    const float SpinSpeed = 75f;
    const float ProjectileCountChance = 0.2f;

    Projectile projectileManager;
    Transform player;
    Transform visualRoot;
    UpgradeType upgradeType;

    public void Init(Projectile projectiles, Transform playerTransform)
    {
        UpgradeType chosen = (Random.value < ProjectileCountChance)
            ? UpgradeType.ProjectileCount
            : UpgradeType.ProjectileSpeed;
        Init(projectiles, playerTransform, chosen);
    }

    public void Init(Projectile projectiles, Transform playerTransform, UpgradeType chosenType)
    {
        projectileManager = projectiles;
        player = playerTransform;
        upgradeType = chosenType;

        Color color = (upgradeType == UpgradeType.ProjectileCount)
            ? new Color(1f, 0.55f, 0.1f)
            : new Color(0.2f, 0.9f, 1f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(transform, false);
        visualRoot = visual.transform;

        VectorShapes.Loop(visualRoot, VectorShapes.Diamond(0.45f), color, 0.08f, 1);
        VectorShapes.Loop(visualRoot, VectorShapes.Square(0.2f), color, 0.06f, 1);

        BuildLabel(color);
    }

    void BuildLabel(Color color)
    {
        GameObject label = new GameObject("Label");
        label.transform.SetParent(transform, false);
        label.transform.localPosition = new Vector3(0f, 0.72f, 0f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        TextMesh tm = label.AddComponent<TextMesh>();
        tm.text = (upgradeType == UpgradeType.ProjectileCount) ? "+PROJ" : "+SPEED";
        tm.font = font;
        tm.fontSize = 48;
        tm.characterSize = 0.05f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;

        MeshRenderer mr = label.GetComponent<MeshRenderer>();
        mr.material = font.material;
        mr.sortingOrder = 4;
    }

    void Update()
    {
        if (visualRoot != null)
            visualRoot.Rotate(0f, 0f, SpinSpeed * Time.deltaTime);

        if (player == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) player = p.transform;
        }

        if (player == null || !player.gameObject.activeInHierarchy) return;

        if (Vector2.Distance(transform.position, player.position) <= PickupRadius)
        {
            ApplyUpgrade();
            Destroy(gameObject);
        }
    }

    void ApplyUpgrade()
    {
        if (projectileManager == null) return;

        if (upgradeType == UpgradeType.ProjectileCount)
            projectileManager.IncreaseProjectileCount();
        else
            projectileManager.IncreaseProjectileSpeed();
    }
}
