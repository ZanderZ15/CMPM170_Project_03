using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] Projectile projectileManager;
    [SerializeField] float spawnInterval = 3f;
    [SerializeField] float enemySpeed = 1.3f;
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

    [Header("Tank Stage (green spawners)")]
    [SerializeField] Color tankColor = Color.green;
    [SerializeField] Color tankBlockColor = new Color(0f, 0.45f, 0.1f);   
    [SerializeField] float tankBlockSize = 2.8f;
    [SerializeField] float blockGap = 0.3f;              
    [SerializeField] float tankIntervalMultiplier = 4f; 
    [SerializeField] float tankSpeed = 0.9f;
    [SerializeField] float tankWidth = 2f;
    [SerializeField] float tankHeight = 1f;
    [SerializeField] int tankHealth = 2;

    class Block
    {
        public GameObject go;
        public SpriteRenderer[] segments;
        public int health;
        public float size;
    }

    Camera cam;
    Sprite squareSprite;
    float timer;
    Transform playerTransform;

    List<Block> blocks = new List<Block>();
    int currentBlockHealth;
    float currentSpawnInterval;
    float currentEnemySpeed;
    int spawnerIndex;
    Color currentEnemyColor;
    Vector3 lastBlockPos;
    bool stageCleared;

    // 0 = red, 1 = yellow, 2 = green tanks
    int StageType { get { return spawnerIndex % 3; } }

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

        SpawnStage();
    }

    void SpawnStage()
    {
        Vector2 center = (playerTransform != null)
            ? (Vector2)playerTransform.position
            : (Vector2)cam.transform.position;

        float minR = Mathf.Max(0f, Mathf.Min(minSpawnRadius, maxSpawnRadius));
        float maxR = Mathf.Max(minR, Mathf.Max(minSpawnRadius, maxSpawnRadius));
        float radius = Random.Range(minR, maxR);
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 spawnPos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

        timer = 0f;
        Color purple = new Color(0.7f, 0.2f, 1f);

        if (StageType == 0)
        {
            currentEnemyColor = firstEnemyColor;
            BuildBlock(spawnPos, purple, blockSize, false);
        }
        else if (StageType == 1)
        {
            currentEnemyColor = secondEnemyColor;
            BuildBlock(spawnPos, purple, blockSize, false);
        }
        else
        {
            // three dark green filled blocks stacked in a triangle (1 on top, 2 below)
            currentEnemyColor = tankColor;
            float step = tankBlockSize + blockGap;
            // extra vertical clearance so the bottom blocks' health bars sit cleanly below the top block
            float rowStep = step + 0.45f;
            Vector2[] offsets =
            {
                new Vector2(0f, rowStep * 0.5f),
                new Vector2(-step * 0.5f, -rowStep * 0.5f),
                new Vector2(step * 0.5f, -rowStep * 0.5f)
            };
            foreach (Vector2 offset in offsets)
                BuildBlock(spawnPos + offset, tankBlockColor, tankBlockSize, true);
        }
    }

    void BuildBlock(Vector2 pos, Color bodyColor, float size, bool filled)
    {
        int maxHealth = currentBlockHealth;

        Block b = new Block();
        b.health = maxHealth;
        b.size = size;

        b.go = new GameObject("SpawnerBlock");
        b.go.transform.position = new Vector3(pos.x, pos.y, 0f);

        if (filled)
        {
            // solid square for the green spawners
            GameObject body = new GameObject("Body");
            body.transform.SetParent(b.go.transform, false);
            body.transform.localScale = Vector3.one * size;
            SpriteRenderer bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = squareSprite;
            bodySr.color = bodyColor;
            bodySr.sortingOrder = 0;
            VectorShapes.ApplySpriteGlow(bodySr);
        }
        else
        {
            VectorShapes.Loop(b.go.transform, VectorShapes.Square(size / 2f), bodyColor, 0.1f, 0);
        }

        //health bar
        float barY = size / 2f + 0.3f;
        float gap = 0.05f;
        float segWidth = (size - gap * (maxHealth - 1)) / maxHealth;

        b.segments = new SpriteRenderer[maxHealth];
        for (int i = 0; i < maxHealth; i++)
        {
            GameObject seg = new GameObject("HealthSegment" + i);
            seg.transform.SetParent(b.go.transform, false);

            float segX = -size / 2f + segWidth / 2f + i * (segWidth + gap);

            seg.transform.localPosition = new Vector3(segX, barY, 0f);
            seg.transform.localScale = new Vector3(segWidth, 0.22f, 1f);

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0f, 1f, 0.5f);
            sr.sortingOrder = 2;
            VectorShapes.ApplySpriteGlow(sr);
            b.segments[i] = sr;
        }

        blocks.Add(b);
    }

    void Update()
    {
        if (stageCleared)
        {
            stageCleared = false;
            FinishStage();
            return;
        }

        if (blocks.Count == 0) return;

        // damage check for each block (snapshot avoids index shifts if AoE destroys another block)
        List<Block> snapshot = new List<Block>(blocks);
        foreach (Block b in snapshot)
        {
            if (b.health <= 0 || b.go == null) continue;

            if (projectileManager != null &&
                projectileManager.TryHit(b.go.transform.position, b.size / 2f, b.size / 2f, b))
            {
                //apply damage
                TakeBlockHit(b);
            }
        }

        // every block of this stage is destroyed: next stage
        if (stageCleared || blocks.Count == 0)
        {
            stageCleared = false;
            FinishStage();
            return;
        }

        timer += Time.deltaTime;
        float interval = (StageType == 2) ? currentSpawnInterval * tankIntervalMultiplier : currentSpawnInterval;
        if (timer >= interval)
        {
            //spawn enemies
            timer = 0f;
            SpawnEnemy();
        }
    }

    public void ApplyAoE(Vector2 center, float radius, object excludeTarget)
    {
        List<Block> snapshot = new List<Block>(blocks);
        foreach (Block b in snapshot)
        {
            if (b == excludeTarget || b.health <= 0 || b.go == null) continue;

            float half = b.size * 0.5f;
            if (Projectile.CircleOverlapsRect(center, radius, b.go.transform.position, half, half))
                TakeBlockHit(b);
        }
    }

    void TakeBlockHit(Block b)
    {
        if (b == null || b.health <= 0) return;

        b.health--;

        if (b.health >= 0 && b.health < b.segments.Length)
            b.segments[b.health].enabled = false;

        if (b.health <= 0)
        {
            lastBlockPos = b.go.transform.position;

            //destroy spawner
            Destroy(b.go);
            blocks.Remove(b);
            if (blocks.Count == 0)
                stageCleared = true;
        }
    }

    // runs once when the last block of a stage dies
    void FinishStage()
    {
        UpgradePickup.UpgradeType dropType = (StageType == 2)
            ? UpgradePickup.UpgradeType.ProjectileCount
            : UpgradePickup.UpgradeType.ProjectileSpeed;
        SpawnDrop(lastBlockPos, dropType);

        spawnerIndex++;
        currentBlockHealth++;
        currentSpawnInterval = Mathf.Max(minSpawnInterval, currentSpawnInterval * spawnIntervalMultiplier);
        currentEnemySpeed += enemySpeedIncrease;

        SpawnStage();
    }

    void SpawnDrop(Vector3 position, UpgradePickup.UpgradeType upgradeType)
    {
        GameObject drop = new GameObject("UpgradePickup");
        drop.transform.position = position;
        UpgradePickup pickup = drop.AddComponent<UpgradePickup>();
        pickup.Init(projectileManager, playerTransform, upgradeType);
    }

    void SpawnEnemy()
    {
        if (StageType == 2)
        {
            // every green block spawns a tank out of its bottom edge
            float speed = tankSpeed + (currentEnemySpeed - enemySpeed) * 0.5f;

            foreach (Block b in blocks)
            {
                Vector3 p = b.go.transform.position;
                float y = p.y - b.size / 2f - tankHeight / 2f;

                GameObject t = new GameObject("Tank");
                t.transform.position = new Vector3(p.x, y, 0f);

                Enemy tank = t.AddComponent<Enemy>();
                tank.Init(projectileManager, squareSprite, speed, enemySize, null,
                          playerTransform, tankColor, true, tankWidth, tankHeight, tankHealth);
            }
            return;
        }

        Block block = blocks[0];

        //pick a random side: 0=left, 1=right, 2=top, 3=bottom
        int side = Random.Range(0, 4);
        float x = block.go.transform.position.x;
        float yy = block.go.transform.position.y;
        float offset = block.size / 2f + enemySize / 2f;

        switch (side)
        {
            case 0: x -= offset; break;
            case 1: x += offset; break;
            case 2: yy += offset; break;
            case 3: yy -= offset; break;
        }

        GameObject e = new GameObject("Enemy");
        e.transform.position = new Vector3(x, yy, 0f);

        //gun
        Enemy enemy = e.AddComponent<Enemy>();
        enemy.Init(projectileManager, squareSprite, currentEnemySpeed, enemySize, showGun ? gunSprite : null, playerTransform, currentEnemyColor);
    }
}