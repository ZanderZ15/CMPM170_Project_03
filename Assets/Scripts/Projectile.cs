using System.Collections.Generic;
using System.Linq;
//using Unity.VisualScripting;
//using UnityEditor.Rendering.BuiltIn.ShaderGraph;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    List<ProjClass> bulletArray;

    [SerializeField] GameObject bulletPrefab;
    [SerializeField] float bulletSpeed = 8f;
    [SerializeField] float bulletVisualScale = 3.5f;  
    [SerializeField] float bulletRange = 28f;       
    [SerializeField] float bulletHitHalf = 0.8f;    
    [SerializeField] int bulletsPerShot = 1;
    [SerializeField] float multiShotSpread = 8f;
    [SerializeField] float primaryCooldown = 0.85f;

    [Header("Primary AoE")]
    [SerializeField] float primaryAoeRadius = 3.5f;
    [SerializeField] float primaryAoeDuration = 0.24f;
    [SerializeField] Color primaryAoeColor = new Color(1f, 0.7f, 0.25f);

    //SHOTGUN: pellet pool and settings
    List<ProjClass> pelletArray;
    Sprite pelletSprite;

    [Header("Shotgun")]
    [SerializeField] int pelletsPerShot = 3;
    [SerializeField] int pelletPoolSize = 50;
    [SerializeField] float coneAngle = 65f;      
    [SerializeField] float pelletSpeed = 15f;
    [SerializeField] float pelletRange = 6.5f;  
    [SerializeField] float pelletSize = 0.18f;
    [SerializeField] float shotgunCooldown = 0.6f;

    //LASER: rapid-fire thin bolts, held to fire
    List<ProjClass> laserArray;

    [Header("Laser")]
    [SerializeField] int laserPoolSize = 30;
    [SerializeField] int lasersPerShot = 1;
    [SerializeField] float laserBurstInterval = 0.06f;
    [SerializeField] float laserCooldown = 0.45f;  
    [SerializeField] float laserSpeed = 25f;
    [SerializeField] float laserRange = 8f;         
    [SerializeField] float laserHitHalf = 0.1f;    
    [SerializeField] float laserSpread = 2f;        
    [SerializeField] float laserLength = 0.6f;     
    [SerializeField] float laserWidth = 0.14f;     
    [SerializeField] Color laserColor = new Color(0.3f, 1f, 1f);

    [Header("Upgrades")]
    [SerializeField] int bonusPelletsPerUpgrade = 2;
    [SerializeField] float bonusPrimaryAoePerUpgrade = 0.75f;
    [SerializeField] float speedUpgradeMultiplier = 1.25f;
    [SerializeField] float cooldownUpgradeMultiplier = 0.9f;
    [SerializeField] float primarySpeedUpgradeMultiplier = 1.08f;
    [SerializeField] float primaryCooldownUpgradeMultiplier = 0.97f;
    [SerializeField] float minPrimaryCooldown = 0.45f;
    [SerializeField] float minShotgunCooldown = 0.15f;
    [SerializeField] float minLaserCooldown = 0.1f;

    float nextPrimaryTime;
    float nextShotgunTime;
    float nextLaserTime;

    int pendingLaserBurst;
    float nextBurstLaserTime;
    float activeBurstStep;
    Vector2 lastLaserOrigin;
    Vector2 lastLaserFacing;

    Movement playerMovement;
    EnemySpawner enemySpawner;
    readonly List<AoeRing> activeAoeRings = new List<AoeRing>();

    class AoeRing
    {
        public GameObject go;
        public LineRenderer lr;
        public float elapsed;
    }
    

    void Start()
    {
        playerMovement = FindFirstObjectByType<Movement>();
        enemySpawner = GetComponent<EnemySpawner>();
        if (enemySpawner == null)
            enemySpawner = FindFirstObjectByType<EnemySpawner>();

        bulletArray = new List<ProjClass>();
        for (int i = 0; i < 5; i++)
            CreateBullet();

        //shotgun - build pellet pool
        BuildPelletPool();

        //laser
        BuildLaserPool();
    }

    ProjClass CreateBullet()
    {
        Vector2 spawnLocation = new Vector2(-1000, -1000);
        GameObject bullet = Instantiate(bulletPrefab, spawnLocation, Quaternion.identity);
        ProjClass pClass = new ProjClass(bullet);
        pClass.SetSpeed(bulletSpeed);
        pClass.SetMaxDist(bulletRange);
        pClass.SetHitHalf(bulletHitHalf);
        bullet.transform.localScale *= bulletVisualScale;
        pClass.SetActive(false);
        bulletArray.Add(pClass);
        return pClass;
    }

    //shotgun - creates a pool of tiny white square pellets
    void BuildPelletPool()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        pelletSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        pelletArray = new List<ProjClass>();
        for (int i = 0; i < pelletPoolSize; i++)
            CreatePellet();
    }

    ProjClass CreatePellet()
    {
        GameObject go = new GameObject("Pellet");
        go.transform.position = new Vector2(-1000, -1000);
        go.transform.localScale = Vector3.one * pelletSize;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pelletSprite;
        sr.color = Color.white;
        sr.sortingOrder = 3;
        VectorShapes.ApplySpriteGlow(sr);

        ProjClass p = new ProjClass(go);
        p.SetMaxDist(pelletRange);
        p.SetHitHalf(pelletSize / 2f);
        p.SetActive(false);
        pelletArray.Add(p);
        return p;
    }

    //laser - pool of long thin bolts
    void BuildLaserPool()
    {
        laserArray = new List<ProjClass>();
        for (int i = 0; i < laserPoolSize; i++)
            CreateLaser();
    }

    ProjClass CreateLaser()
    {
        GameObject go = new GameObject("Laser");
        go.transform.position = new Vector2(-1000, -1000);
        go.transform.localScale = new Vector3(laserWidth, laserLength, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pelletSprite;
        sr.color = laserColor;
        sr.sortingOrder = 3;
        VectorShapes.ApplySpriteGlow(sr);

        ProjClass l = new ProjClass(go);
        l.SetMaxDist(laserRange);
        l.SetHitHalf(laserHitHalf);
        l.SetSpeed(laserSpeed);
        l.SetActive(false);
        laserArray.Add(l);
        return l;
    }

    void Update()
    {   
        UpdateLaserBurst();
        Fly();
        UpdateAoeRings();
    }

    public ProjClass GetFirstActive()
    {
        foreach (ProjClass bul in bulletArray)
        {
            //find first bullet not being used
            if (!bul.IsActive())
                return bul;
        }
        return CreateBullet();
    }

    public void Launch(ProjClass bul, Vector2 direction)
    {
        bul.SetSpeed(bulletSpeed);
        bul.SetStartPos(bul.GetProj().transform.position);
        bul.SetDir(direction.normalized);

        //rotate bullet to face its travel direction
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        bul.GetProj().transform.rotation = Quaternion.Euler(0, 0, angle);

        bul.SetActive(true);
    }

    public void FirePrimary(Vector2 origin, Vector2 facing)
    {
        int count = Mathf.Max(1, bulletsPerShot);
        if (count == 1)
        {
            ProjClass bul = GetFirstActive();
            bul.GetProj().transform.position = origin;
            Launch(bul, facing);
            return;
        }

        float totalSpread = Mathf.Min(60f, multiShotSpread * (count - 1));
        float step = totalSpread / (count - 1);
        float startAngle = -totalSpread * 0.5f;

        for (int i = 0; i < count; i++)
        {
            ProjClass bul = GetFirstActive();
            Vector2 dir = Quaternion.Euler(0f, 0f, startAngle + step * i) * facing;
            bul.GetProj().transform.position = origin;
            Launch(bul, dir);
        }
    }

    public void IncreaseProjectileCount()
    {
        primaryAoeRadius += bonusPrimaryAoePerUpgrade;
        pelletsPerShot += bonusPelletsPerUpgrade;
        lasersPerShot++;
    }

    public void IncreaseProjectileSpeed()
    {
        bulletSpeed *= primarySpeedUpgradeMultiplier;
        primaryCooldown = Mathf.Max(minPrimaryCooldown, primaryCooldown * primaryCooldownUpgradeMultiplier);
        pelletSpeed *= speedUpgradeMultiplier;
        laserSpeed *= speedUpgradeMultiplier;
        shotgunCooldown = Mathf.Max(minShotgunCooldown, shotgunCooldown * cooldownUpgradeMultiplier);
        laserCooldown = Mathf.Max(minLaserCooldown, laserCooldown * cooldownUpgradeMultiplier);
    }

    public bool TryFirePrimary(Vector2 origin, Vector2 facing)
    {
        if (Time.time < nextPrimaryTime)
            return false;

        nextPrimaryTime = Time.time + primaryCooldown;
        FirePrimary(origin, facing);
        return true;
    }

    public bool TryFireShotgun(Vector2 origin, Vector2 facing)
    {
        if (Time.time < nextShotgunTime)
            return false;

        nextShotgunTime = Time.time + shotgunCooldown;
        FireShotgun(origin, facing);
        return true;
    }

    public bool TryFireLaser(Vector2 origin, Vector2 facing)
    {
        if (Time.time < nextLaserTime)
            return false;

        nextLaserTime = Time.time + laserCooldown;
        FireLaser(origin, facing);

        int count = Mathf.Max(1, lasersPerShot);
        if (count > 1)
        {
            pendingLaserBurst = count - 1;
            activeBurstStep = Mathf.Min(laserBurstInterval, laserCooldown / count);
            nextBurstLaserTime = Time.time + activeBurstStep;
            lastLaserOrigin = origin;
            lastLaserFacing = facing;
        }
        return true;
    }

    void UpdateLaserBurst()
    {
        if (pendingLaserBurst <= 0) return;

        if (playerMovement != null && !playerMovement.gameObject.activeInHierarchy)
        {
            pendingLaserBurst = 0;
            return;
        }

        while (pendingLaserBurst > 0 && Time.time >= nextBurstLaserTime)
        {
            Vector2 origin = (playerMovement != null) ? (Vector2)playerMovement.transform.position : lastLaserOrigin;
            Vector2 facing = (playerMovement != null) ? playerMovement.GetAimDirection() : lastLaserFacing;
            FireLaser(origin, facing);

            pendingLaserBurst--;
            nextBurstLaserTime += activeBurstStep;
        }
    }

    //shotgun - fires a cone of small pellets around the facing direction
    public void FireShotgun(Vector2 origin, Vector2 facing)
    {
        float baseAngle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;

        for (int i = 0; i < pelletsPerShot; i++)
        {
            ProjClass p = null;
            foreach (ProjClass pel in pelletArray)
            {
                //find first pellet not being used
                if (!pel.IsActive())
                {
                    p = pel;
                    break;
                }
            }
            if (p == null) p = CreatePellet();

            float spread = Random.Range(-coneAngle / 2f, coneAngle / 2f);
            Vector2 dir = Quaternion.Euler(0, 0, spread) * facing;

            p.SetSpeed(pelletSpeed * Random.Range(0.8f, 1.2f));   
            p.GetProj().transform.position = origin;
            p.SetStartPos(origin);
            p.SetDir(dir);
            p.SetActive(true);
        }
    }

    //laser - fires one fast, thin bolt with a tiny random spread
    public void FireLaser(Vector2 origin, Vector2 facing)
    {
        ProjClass l = null;
        foreach (ProjClass las in laserArray)
        {
            //find first bolt not being used
            if (!las.IsActive())
            {
                l = las;
                break;
            }
        }
        if (l == null) l = CreateLaser();

        float spread = Random.Range(-laserSpread, laserSpread);
        Vector2 dir = ((Vector2)(Quaternion.Euler(0, 0, spread) * facing)).normalized;

        //rotate bolt so its long side points along travel direction
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;

        l.GetProj().transform.position = origin;
        l.GetProj().transform.rotation = Quaternion.Euler(0, 0, angle);
        l.SetSpeed(laserSpeed);
        l.SetStartPos(origin);
        l.SetDir(dir);
        l.SetActive(true);
    }
    
    private void Fly()
    {
        MoveProjectiles(bulletArray);
        MoveProjectiles(pelletArray);
        MoveProjectiles(laserArray);
    }

    void MoveProjectiles(List<ProjClass> list)
    {
        if (list == null) return;

        foreach (ProjClass bul in list)
        {
            if (!bul.IsActive()) continue;

            Vector2 dir = bul.GetDir();

            //move projectile based on speed and elapsed time
            bul.GetProj().transform.position += (Vector3)(dir * bul.GetSpeed() * Time.deltaTime);

            if (Vector2.Distance(bul.GetStartPos(), bul.GetProj().transform.position) > bul.GetMaxDist())
            {
                bul.SetActive(false);
            }
        }
    }
    
    public bool TryHit(Vector2 center, float halfSize)
    {
        return TryHit(center, halfSize, halfSize, null);
    }

    public bool TryHit(Vector2 center, float halfW, float halfH)
    {
        return TryHit(center, halfW, halfH, null);
    }

    public bool TryHit(Vector2 center, float halfW, float halfH, object hitTarget)
    {
        if (TryConsumeProjectile(bulletArray, center, halfW, halfH, out Vector2 hitPos))
        {
            TriggerPrimaryAoE(hitPos, hitTarget);
            return true;
        }

        if (TryConsumeProjectile(pelletArray, center, halfW, halfH, out _))
            return true;

        if (TryConsumeProjectile(laserArray, center, halfW, halfH, out _))
            return true;

        return false;
    }

    static bool TryConsumeProjectile(List<ProjClass> list, Vector2 center, float halfW, float halfH, out Vector2 hitPos)
    {
        if (list != null)
        {
            foreach (ProjClass bul in list)
            {
                if (!bul.IsActive()) continue;

                Vector2 p = bul.GetProj().transform.position;
                float hitHalf = bul.GetHitHalf();
                if (Mathf.Abs(p.x - center.x) < halfW + hitHalf && Mathf.Abs(p.y - center.y) < halfH + hitHalf)
                {
                    hitPos = p;
                    bul.SetActive(false);
                    return true;
                }
            }
        }

        hitPos = Vector2.zero;
        return false;
    }

    public static bool CircleOverlapsRect(Vector2 circleCenter, float radius, Vector2 rectCenter, float halfW, float halfH)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(circleCenter.x - rectCenter.x) - halfW);
        float dy = Mathf.Max(0f, Mathf.Abs(circleCenter.y - rectCenter.y) - halfH);
        return (dx * dx + dy * dy) <= (radius * radius);
    }

    void TriggerPrimaryAoE(Vector2 center, object hitTarget)
    {
        if (primaryAoeRadius <= 0f) return;

        SpawnAoeRing(center);

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        foreach (Enemy e in enemies)
        {
            if (e == null || ReferenceEquals(e, hitTarget)) continue;

            if (CircleOverlapsRect(center, primaryAoeRadius, e.transform.position, e.HalfW, e.HalfH))
                e.TakeHit(1);
        }

        if (enemySpawner != null)
            enemySpawner.ApplyAoE(center, primaryAoeRadius, hitTarget);
    }

    void SpawnAoeRing(Vector2 center)
    {
        GameObject ringGo = new GameObject("PrimaryAoE");
        ringGo.transform.position = center;
        ringGo.transform.localScale = Vector3.one * 0.2f;

        LineRenderer lr = VectorShapes.Loop(ringGo.transform, VectorShapes.Circle(1f, 28), primaryAoeColor, 0.15f, 3);
        activeAoeRings.Add(new AoeRing
        {
            go = ringGo,
            lr = lr,
            elapsed = 0f
        });
    }

    void UpdateAoeRings()
    {
        for (int i = activeAoeRings.Count - 1; i >= 0; i--)
        {
            AoeRing ring = activeAoeRings[i];
            if (ring.go == null)
            {
                activeAoeRings.RemoveAt(i);
                continue;
            }

            ring.elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(ring.elapsed / Mathf.Max(0.01f, primaryAoeDuration));
            float scale = Mathf.Lerp(0.2f, primaryAoeRadius, t);
            ring.go.transform.localScale = Vector3.one * scale;

            Color c = primaryAoeColor;
            c.a = 1f - t;
            ring.lr.startColor = ring.lr.endColor = c;

            if (t >= 1f)
            {
                Destroy(ring.go);
                activeAoeRings.RemoveAt(i);
            }
        }
    }
}