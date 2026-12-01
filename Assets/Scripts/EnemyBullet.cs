using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    PlayerHealth player;
    Vector2 dir;
    Vector2 startPos;
    float speed;
    float maxDist;
    float halfSize;

    public void Init(PlayerHealth playerHealth, Vector2 direction, float bulletSpeed, float range, float size, Sprite sprite, Color color)
    {
        player = playerHealth;
        dir = direction.normalized;
        speed = bulletSpeed;
        maxDist = range;
        halfSize = size / 2f;
        startPos = transform.position;

        transform.localScale = Vector3.one * size;
        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 2;
    }

    void Update()
    {
        //move
        transform.position += (Vector3)(dir * speed * Time.deltaTime);

        //hit the player
        if (player != null && player.gameObject.activeInHierarchy &&
            player.Overlaps(transform.position, halfSize))
        {
            player.TakeDamage(1);
            Destroy(gameObject);
            return;
        }

        //disappear after traveling max distance
        if (Vector2.Distance(startPos, transform.position) > maxDist)
        {
            Destroy(gameObject);
        }
    }
}