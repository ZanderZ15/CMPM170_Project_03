using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] Projectile projectileManager;
    [SerializeField] float spawnInterval = 3f;
    [SerializeField] float enemySpeed = 2f;
    [SerializeField] float enemySize = 1f;

    [Header("Spawner Block")]
    [SerializeField] float blockSize = 2f;
    [SerializeField] int blockHealth = 3;
    [SerializeField] float minSpawnRadius = 6f;
    [SerializeField] float maxSpawnRadius = 15f;
    [SerializeField] Sprite gunSprite;
    [SerializeField] bool showGun = false;

    [Header("Wave Scaling")]
    [SerializeField] float spawnIntervalMultiplier = 0.8f;
    [SerializeField] float minSpawnInterval = 0.35f;
    [SerializeField] float enemySpeedIncrease = 0.75f;

    [Header("Enemy Colors")]
    [SerializeField] Color firstEnemyColor = Color.red;
    [SerializeField] Color secondEnemyColor = Color.yellow;

    Camera cam;
    Sprite squareSprite;
    float timer;
    Transform playerTransform;

    GameObject block;
    SpriteRenderer[] segments;
    int health;
    int currentBlockHealth;
    float currentSpawnInterval;
    float currentEnemySpeed;
    int spawnerIndex;
    Color currentEnemyColor;

    void Start()
    {
        cam = Camera.main;

        //find the player
        GameObject player = GameObject.Find("Player");
        if (player != null)
            playerTransform = player.transform;

        //projectile component 
        if (projectileManager == null)
            projectileManager = GetComponent<Projectile>();

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        currentBlockHealth = Mathf.Max(1, blockHealth);
        currentSpawnInterval = Mathf.Max(minSpawnInterval, spawnInterval);
        currentEnemySpeed = enemySpeed;

        SpawnBlock();
    }

    void SpawnBlock()
    {
        Vector2 center = (playerTransform != null)
            ? (Vector2)playerTransform.position
            : (Vector2)cam.transform.position;

        float minR = Mathf.Max(0f, Mathf.Min(minSpawnRadius, maxSpawnRadius));
        float maxR = Mathf.Max(minR, Mathf.Max(minSpawnRadius, maxSpawnRadius));
        float radius = Random.Range(minR, maxR);
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 spawnPos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

        currentEnemyColor = (spawnerIndex % 2 == 0) ? firstEnemyColor : secondEnemyColor;

        health = currentBlockHealth;
        timer = 0f;
        BuildBlock(spawnPos, currentBlockHealth);
    }

    void BuildBlock(Vector2 pos, int maxHealth)
    {
        block = new GameObject("SpawnerBlock");
        block.transform.position = new Vector3(pos.x, pos.y, 0f);

        VectorShapes.Loop(block.transform, VectorShapes.Square(blockSize / 2f), new Color(0.7f, 0.2f, 1f), 0.1f, 0);

        // Health bar
        float barY = blockSize / 2f + 0.3f;
        float gap = 0.05f;
        float segWidth = (blockSize - gap * (maxHealth - 1)) / maxHealth;

        segments = new SpriteRenderer[maxHealth];
        for (int i = 0; i < maxHealth; i++)
        {
            GameObject seg = new GameObject("HealthSegment" + i);
            seg.transform.SetParent(block.transform, false);
            
            float segX = -blockSize / 2f + segWidth / 2f + i * (segWidth + gap);
            
            seg.transform.localPosition = new Vector3(segX, barY, 0f);   
            seg.transform.localScale = new Vector3(segWidth, 0.22f, 1f);

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0f, 1f, 0.5f);
            sr.sortingOrder = 2;
            VectorShapes.ApplySpriteGlow(sr);
            segments[i] = sr;
        }
    }

    void Update()
    {
        if (block == null) return;

        if (projectileManager != null &&
            projectileManager.TryHit(block.transform.position, blockSize / 2f))
        {
            //apply damage
            TakeBlockHit();
            if (block == null) return;
        }

        timer += Time.deltaTime;
        if (timer >= currentSpawnInterval)
        {
            //spawn enemies
            timer = 0f;
            SpawnEnemy();
        }
    }

    void TakeBlockHit()
    {
        health--;

        if (health >= 0 && health < segments.Length)
            segments[health].enabled = false;

        if (health <= 0)
        {
            Vector3 dropPos = block.transform.position;

            //destroy spawner
            Destroy(block);
            block = null;

            SpawnDrop(dropPos);

            spawnerIndex++;
            currentBlockHealth++;
            currentSpawnInterval = Mathf.Max(minSpawnInterval, currentSpawnInterval * spawnIntervalMultiplier);
            currentEnemySpeed += enemySpeedIncrease;

            SpawnBlock();
        }
    }

    void SpawnDrop(Vector3 position)
    {
        GameObject drop = new GameObject("UpgradePickup");
        drop.transform.position = position;
        UpgradePickup pickup = drop.AddComponent<UpgradePickup>();
        pickup.Init(projectileManager, playerTransform);
    }

    void SpawnEnemy()
    {
        //pick a random side: 0=left, 1=right, 2=top, 3=bottom
        int side = Random.Range(0, 4);
        float x = block.transform.position.x;
        float y = block.transform.position.y;
        float offset = blockSize / 2f + enemySize / 2f;

        switch (side)
        {
            case 0: // left
                x -= offset;
                break;
            case 1: // right
                x += offset;
                break;
            case 2: // topBuildBlock
                y += offset;
                break;
            case 3: // bottom
                y -= offset;
                break;
        }

        GameObject e = new GameObject("Enemy");
        e.transform.position = new Vector3(x, y, 0f);

        //gun
        Enemy enemy = e.AddComponent<Enemy>();
        enemy.Init(projectileManager, squareSprite, currentEnemySpeed, enemySize, showGun ? gunSprite : null, playerTransform, currentEnemyColor);
    }
}
