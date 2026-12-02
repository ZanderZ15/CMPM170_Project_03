using System.Collections.Generic;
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
    [SerializeField] float blockDistance = 15f;
    [SerializeField] float blockYOffset = 0f;
    [SerializeField] Sprite gunSprite;

    [Header("Enemy Colors")]
    [SerializeField] Color firstEnemyColor = Color.red;
    [SerializeField] Color secondEnemyColor = Color.yellow;

    [Header("Tank Stage (3rd spawners)")]
    [SerializeField] Color tankColor = Color.green;
    [SerializeField] float tankInterval = 5f;
    [SerializeField] float tankSpeed = 1.2f;
    [SerializeField] float tankWidth = 2f;
    [SerializeField] float tankHeight = 1f;
    [SerializeField] int tankHealth = 2;
    [SerializeField] float blockGap = 0.3f;  
    [SerializeField] Color tankBlockColor = new Color(0f, 0.45f, 0.1f);   
    [SerializeField] float tankBlockSize = 2.8f;                          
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
    int spawnerIndex;   // 0 = right, 1 = left, 2 = three below
    Color currentEnemyColor;
    float centerX;
    float centerY;

    void Start()
    {
        cam = Camera.main;
        centerX = cam.transform.position.x;
        centerY = cam.transform.position.y;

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

        SpawnStage();
    }

    void SpawnStage()
    {
        timer = 0f;
        Color purple = new Color(0.7f, 0.2f, 1f);

        if (spawnerIndex == 0)
        {
            currentEnemyColor = firstEnemyColor;
            BuildBlock(centerX + blockDistance, 0f, purple, blockSize, false);
        }
        else if (spawnerIndex == 1)
        {
            currentEnemyColor = secondEnemyColor;
            BuildBlock(centerX - blockDistance, 0f, purple, blockSize, false);
        }
        else if (spawnerIndex == 2)
        {
            currentEnemyColor = tankColor;
            float y = centerY - blockDistance;
            float step = tankBlockSize + blockGap;
            for (int i = -1; i <= 1; i++)
                BuildBlock(centerX + i * step, y, tankBlockColor, tankBlockSize, true);
        }
    }

    void BuildBlock(float x, float y, Color bodyColor, float size, bool filled)
    {
        Block b = new Block();
        b.health = blockHealth;
        b.size = size;

        b.go = new GameObject("SpawnerBlock");
        b.go.transform.position = new Vector3(x, y, 0f);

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
        }
        else
        {
            VectorShapes.Loop(b.go.transform, VectorShapes.Square(size / 2f), bodyColor, 0.1f, 0);
        }

        // Health bar
        float barY = size / 2f + 0.3f;
        float gap = 0.05f;
        float segWidth = (size - gap * (blockHealth - 1)) / blockHealth;

        b.segments = new SpriteRenderer[blockHealth];
        for (int i = 0; i < blockHealth; i++)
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
            b.segments[i] = sr;
        }

        blocks.Add(b);
    }

    void Update()
    {
        if (blocks.Count == 0)
        {
            if (spawnerIndex < 3)
            {
                spawnerIndex++;
                if (spawnerIndex < 3)
                    SpawnStage();
            }
            return;
        }

        // damage check for each block
        for (int i = blocks.Count - 1; i >= 0; i--)
        {
            Block b = blocks[i];
            if (projectileManager != null &&
                projectileManager.TryHit(b.go.transform.position, b.size / 2f))
            {
                TakeBlockHit(b);
            }
        }

        if (blocks.Count == 0) return;

        timer += Time.deltaTime;
        float interval = (spawnerIndex == 2) ? tankInterval : spawnInterval;
        if (timer >= interval)
        {
            timer = 0f;
            SpawnEnemy();
        }
    }

    void TakeBlockHit(Block b)
    {
        b.health--;

        if (b.health >= 0 && b.health < b.segments.Length)
            b.segments[b.health].enabled = false;

        if (b.health <= 0)
        {
            //destroy spawner
            Destroy(b.go);
            blocks.Remove(b);
        }
    }

    void SpawnEnemy()
    {
        if (spawnerIndex == 2)
        {
            foreach (Block b in blocks)
            {
                Vector3 p = b.go.transform.position;
                float y = p.y - b.size / 2f - tankHeight / 2f;

                GameObject t = new GameObject("Tank");
                t.transform.position = new Vector3(p.x, y, 0f);

                Enemy tank = t.AddComponent<Enemy>();
                tank.Init(projectileManager, squareSprite, tankSpeed, enemySize, null,
                          playerTransform, tankColor, true, tankWidth, tankHeight, tankHealth);
            }
            return;
        }

        Block block = blocks[0];

        //random side: 0=left, 1=right, 2=top, 3=bottom
        int side = Random.Range(0, 4);
        float x = block.go.transform.position.x;
        float yy = block.go.transform.position.y;
        float offset = blockSize / 2f + enemySize / 2f;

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
        enemy.Init(projectileManager, squareSprite, enemySpeed, enemySize, gunSprite, playerTransform, currentEnemyColor);
    }
}