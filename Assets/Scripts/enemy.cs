using UnityEngine;

public class Enemy : MonoBehaviour
{
    Projectile projectiles;
    PlayerHealth player;
    float speed;
    float halfW;
    float halfH;

    //debounce for enemy damage
    bool hasHit;

    Transform target;

    //health (1 for normal enemies, more for tanks)
    int health = 1;
    SpriteRenderer[] segments;

    public float HalfW => halfW;
    public float HalfH => halfH;

    //enemy shooting
    bool canShoot = true;
    float fireInterval = 2f;
    float bulletSpeed = 4f;
    float bulletRange = 12f;
    float bulletSize = 0.25f;
    float fireTimer;
    Sprite bulletSprite;
    Color bulletColor;

    public void Init(Projectile projectileManager, Sprite sprite, float moveSpeed, float size, Sprite gunSprite,
                     Transform playerTransform, Color color,
                     bool tank = false, float tankWidth = 2f, float tankHeight = 1f, int tankHealth = 2)
    {
        projectiles = projectileManager;
        player = FindFirstObjectByType<PlayerHealth>();
        speed = moveSpeed;
        target = playerTransform;
        bulletSprite = sprite;
        bulletColor = color;

        if (tank)
        {
            //wide rectangle, no shooting, more health
            canShoot = false;
            halfW = tankWidth / 2f;
            halfH = tankHeight / 2f;
            health = Mathf.Max(1, tankHealth);

            VectorShapes.Loop(transform, new Vector2[]
            {
                new Vector2(-halfW, -halfH), new Vector2(-halfW, halfH),
                new Vector2( halfW,  halfH), new Vector2( halfW, -halfH)
            }, color, 0.1f, 0);

            if (sprite != null)
                BuildHealthBar(sprite, tankWidth);

            return;
        }

        halfW = halfH = size / 2f;

        //enemy sprite
        transform.localScale = Vector3.one * size;
        VectorShapes.Loop(transform, VectorShapes.Diamond(0.5f), color, 0.08f, 0);

        if (gunSprite != null)
        {
            const float gunWidth = 0.9f;

            GameObject gun = new GameObject("Gun");
            gun.transform.SetParent(transform, false);
            gun.transform.localPosition = new Vector3(-0.6f, -0.1f, 0f);
            gun.transform.localScale = Vector3.one * (gunWidth / gunSprite.bounds.size.x);

            SpriteRenderer gsr = gun.AddComponent<SpriteRenderer>();
            gsr.sprite = gunSprite;
            gsr.sortingOrder = 1;
            VectorShapes.ApplyGunGlow(gsr, color);
        }
    }

    void BuildHealthBar(Sprite sprite, float width)
    {
        float gap = 0.05f;
        float segWidth = (width - gap * (health - 1)) / health;
        float barY = halfH + 0.3f;

        segments = new SpriteRenderer[health];
        for (int i = 0; i < health; i++)
        {
            GameObject seg = new GameObject("HealthSegment" + i);
            seg.transform.SetParent(transform, false);

            float segX = -width / 2f + segWidth / 2f + i * (segWidth + gap);
            seg.transform.localPosition = new Vector3(segX, barY, 0f);
            seg.transform.localScale = new Vector3(segWidth, 0.22f, 1f);

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0f, 1f, 0.5f);
            sr.sortingOrder = 2;
            VectorShapes.ApplySpriteGlow(sr);
            segments[i] = sr;
        }
    }

    void Update()
    {
        //track the player
        if (target != null)
        {
            Vector3 direction = (target.position - transform.position).normalized;
            transform.position += direction * speed * Time.deltaTime;
        }

        //getting shot
        if (projectiles != null && projectiles.TryHit(transform.position, halfW, halfH, this))
        {
            TakeHit(1);
            if (health <= 0) return;
        }

        //shooting
        if (canShoot && target != null)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireInterval)
            {
                fireTimer = 0f;
                Shoot();
            }
        }

        //damaging player
        if (!hasHit && player != null && player.Overlaps(transform.position, halfW, halfH))
        {
            hasHit = true;
            player.TakeDamage(1);
        }
    }

    public void TakeHit(int amount = 1)
    {
        if (health <= 0) return;

        for (int i = 0; i < amount && health > 0; i++)
        {
            health--;
            if (segments != null && health >= 0 && health < segments.Length)
                segments[health].enabled = false;
        }

        if (health <= 0)
            Destroy(gameObject);
    }

    void Shoot()
    {
        Vector2 dir = target.position - transform.position;

        GameObject b = new GameObject("EnemyBullet");
        b.transform.position = transform.position;

        EnemyBullet bullet = b.AddComponent<EnemyBullet>();
        bullet.Init(player, dir, bulletSpeed, bulletRange, bulletSize, bulletSprite, bulletColor);
    }
}