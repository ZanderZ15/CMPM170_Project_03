using UnityEngine;

public class Enemy : MonoBehaviour
{
    Projectile projectiles;
    PlayerHealth player;         
    float speed;
    float halfSize;
    float despawnX;

    //debounce for enemy damage
    bool hasHit;

    Transform target;
        //enemy shooting
    float fireInterval = 2f;     
    float bulletSpeed = 4f;     
    float bulletRange = 12f;      
    float bulletSize = 0.25f;
    float fireTimer;
    Sprite bulletSprite;
    Color bulletColor;

    public void Init(Projectile projectileManager, Sprite sprite, float moveSpeed, float size, Sprite gunSprite, Transform playerTransform, Color color)
    {
        projectiles = projectileManager;
        player = FindFirstObjectByType<PlayerHealth>();
        speed = moveSpeed;
        halfSize = size / 2f;
        target = playerTransform;
        bulletSprite = sprite;
        bulletColor = color;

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

    void Update()
    {
        //track the player
        if (target != null)
        {
            Vector3 direction = (target.position - transform.position).normalized;
            transform.position += direction * speed * Time.deltaTime;
        }

        if (projectiles != null && projectiles.TryHit(transform.position, halfSize))
        {
            Destroy(gameObject);
            return;
        }
        
        if (target != null)
        {
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireInterval)
            {
                fireTimer = 0f;
                Shoot();
            }
        }

        //damaging player
        if (!hasHit && player != null && player.Overlaps(transform.position, halfSize))
        {
            hasHit = true;
            player.TakeDamage(1);
        }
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
