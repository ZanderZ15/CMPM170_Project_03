using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Movement : MonoBehaviour
{
    public enum WeaponType
    {
        Laser,
        Shotgun,
        Primary
    }

    private InputAction moveAction;
    private InputAction attackAction;
    private float acc = 500f;
    private float max_speed = 10f;
    Vector2 moveVal;
    private Rigidbody2D rb;
    private Camera cam;
    WeaponType currentWeapon = WeaponType.Laser;
    bool cursorAim;

    [SerializeField] GameObject manager;
    Projectile prman;
    WeaponSwapBlock swapBlock;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip swapSound;

    public WeaponType CurrentWeapon => currentWeapon;

    void Start()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        attackAction = InputSystem.actions.FindAction("Attack");
        rb = this.gameObject.GetComponent<Rigidbody2D>();
        cam = Camera.main;

        prman = manager.GetComponent<Projectile>();
        swapBlock = FindFirstObjectByType<WeaponSwapBlock>();
    }

    void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.zKey.wasPressedThisFrame)
                cursorAim = !cursorAim;

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                ToggleWeapon();
                if (audioSource != null && swapSound != null)
                audioSource.PlayOneShot(swapSound);
            }
        }

        //Move
        moveVal = moveAction.ReadValue<Vector2>();

        //laser fires continuously while held, the other weapons fire once per click
        bool firing = (currentWeapon == WeaponType.Laser)
            ? attackAction.IsPressed()
            : attackAction.WasPerformedThisFrame();

        if (firing)
            Shoot(GetAimDirection());
    }

    public Vector2 GetAimDirection()
    {
        Vector2 shootDir = transform.up;
        if (cursorAim && TryGetCursorDirection(out Vector2 cursorDir))
            shootDir = cursorDir;
        return shootDir;
    }
    void FixedUpdate()
    {
        
        rb.AddForce(moveVal * acc, ForceMode2D.Force);
        CapSpeed(rb);
        
        if (cursorAim)
        {
            if (TryGetCursorDirection(out Vector2 cursorDir))
            {
                float targetAngle = Mathf.Atan2(cursorDir.y, cursorDir.x) * Mathf.Rad2Deg - 90f;
                rb.MoveRotation(targetAngle);
            }
        }
        else if (moveVal.sqrMagnitude > 0.01f)
        {
            float targetAngle = Mathf.Atan2(moveVal.y, moveVal.x) * Mathf.Rad2Deg - 90f;
            rb.MoveRotation(targetAngle);
        }
        
    }

    bool TryGetCursorDirection(out Vector2 direction)
    {
        if (cam == null) cam = Camera.main;
        Pointer pointer = Pointer.current;
        if (cam == null || pointer == null)
        {
            direction = Vector2.zero;
            return false;
        }

        Vector2 screenPos = pointer.position.ReadValue();
        Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
        Vector2 delta = (Vector2)worldPos - (Vector2)transform.position;
        if (delta.sqrMagnitude <= 0.0001f)
        {
            direction = Vector2.zero;
            return false;
        }

        direction = delta.normalized;
        return true;
    }

    //cycles Laser -> Shotgun -> Primary -> Laser (also used by WeaponSwapBlock)
    public void ToggleWeapon()
    {
        int count = Enum.GetValues(typeof(WeaponType)).Length;
        currentWeapon = (WeaponType)(((int)currentWeapon + 1) % count);
    }

    void CapSpeed(Rigidbody2D rb)
    {
        Vector2 v_current = rb.linearVelocity;
        Vector2 velocity = new Vector2(v_current.x, v_current.y);
        if (velocity.magnitude > max_speed)
        {
            velocity = Vector2.ClampMagnitude(velocity, max_speed);
            rb.linearVelocity = new Vector2(velocity.x, velocity.y);
        }
    }    

    void Shoot(Vector2 direction)
    {
        switch (currentWeapon)
        {
            case WeaponType.Shotgun:
                prman.TryFireShotgun(transform.position, direction);
                break;
            case WeaponType.Laser:
                prman.TryFireLaser(transform.position, direction);
                break;
            default:
                prman.TryFirePrimary(transform.position, direction);
                break;
        }
    }
}