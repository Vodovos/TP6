using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    private Rigidbody rb;
    private Camera playerCamera;

    [Header("Movimiento")]
    [Tooltip("Velocidad de movimiento regulable en el editor.")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Cámara 1ra / 3ra Persona y FOV")]
    [Tooltip("Objeto vacío hijo del Player ubicado a la altura de los ojos/cabeza.")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Vector3 firstPersonOffset = new Vector3(0f, 0.6f, 0f);
    [SerializeField] private Vector3 thirdPersonOffset = new Vector3(0.6f, 0.8f, -3.2f);
    private bool isThirdPerson = false;

    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minFOV = 50f;
    [SerializeField] private float maxFOV = 120f;
    [SerializeField] private float fovChangeSpeed = 25f;
    private float targetFOV;
    private float cameraPitch = 0f;

    [Header("Vida")]
    [Tooltip("Vida máxima/inicial del personaje (Valor: 100).")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float health = 100f;
    private bool isDead = false;

    // Valores iniciales para reaparecer con F1
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private int initialBullets;

    [Header("Estamina y Salto")]
    [Tooltip("Estamina actual (Valor inicial: 10, Máximo: 10).")]
    [SerializeField] private float stamina = 10f;
    private const float maxStamina = 10f;
    [Tooltip("Fuerza de salto regulable en el editor.")]
    [SerializeField] private float jumpForce = 5f;
    [Tooltip("Estamina que consume cada salto (Valor: 5).")]
    [SerializeField] private float jumpStaminaCost = 5f;
    private bool isGrounded = false;

    [Header("Arma (Raycast / Pistola no automática)")]
    [SerializeField] private float weaponRange = 20f;
    [SerializeField] private float weaponDamage = 25f;
    [SerializeField] private float fireRate = 1.5f;
    private float nextFireTime = 0f;
    [SerializeField] private int bullets = 10;

    [Header("Inventario de Monedas (Array)")]
    [Tooltip("Array donde cada moneda ocupa una posición única.")]
    [SerializeField] private string[] coinInventory = new string[50];
    private int totalCoins = 0;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerCamera = GetComponentInChildren<Camera>();

        // Guardar estado inicial para F1
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        health = maxHealth;
        initialBullets = bullets;

        if (playerCamera != null)
        {
            targetFOV = playerCamera.fieldOfView;
        }

        ApplyCameraPerspective();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Reiniciar escena completa con F2 en cualquier momento
        if (Input.GetKeyDown(KeyCode.F2))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        // Si está pausado, no procesar inputs de gameplay
        if (Time.timeScale == 0f) return;

        // Si el jugador está muerto, solo puede reaparecer con F1
        if (isDead)
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                RespawnPlayer();
            }
            return;
        }

        HandleCameraToggle();
        HandleLook();
        HandleFOV();
        HandleStaminaRegen();
        HandleJump();
        HandleShooting();
        HandleInventoryInput();
    }

    void FixedUpdate()
    {
        if (isDead)
        {
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            return;
        }

        HandleMovement();
    }

    // --- MOVIMIENTO ---
    void HandleMovement()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        Vector3 moveDirection = transform.forward * moveZ + transform.right * moveX;
        moveDirection.Normalize();

        Vector3 targetVelocity = moveDirection * moveSpeed;
        targetVelocity.y = rb.linearVelocity.y;

        rb.linearVelocity = targetVelocity;
    }

    // --- CAMBIO ENTRE 1RA Y 3RA PERSONA (TAB) ---
    void HandleCameraToggle()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            isThirdPerson = !isThirdPerson;
            ApplyCameraPerspective();
        }
    }

    void ApplyCameraPerspective()
    {
        if (playerCamera == null) return;

        if (cameraPivot != null)
        {
            cameraPivot.localPosition = firstPersonOffset;
            playerCamera.transform.SetParent(cameraPivot);
            playerCamera.transform.localPosition = isThirdPerson
                ? new Vector3(thirdPersonOffset.x, thirdPersonOffset.y - firstPersonOffset.y, thirdPersonOffset.z)
                : Vector3.zero;
            playerCamera.transform.localRotation = Quaternion.identity;
        }
        else
        {
            // Fallback si no se asignó un cameraPivot
            playerCamera.transform.localPosition = isThirdPerson ? thirdPersonOffset : firstPersonOffset;
        }
    }

    // --- ROTACIÓN DE CÁMARA Y RATÓN ---
    void HandleLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraPitch -= mouseY;
        cameraPitch = Mathf.Clamp(cameraPitch, -85f, 85f);

        if (cameraPivot != null)
        {
            cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
        else if (playerCamera != null)
        {
            playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    // --- MODIFICACIÓN DE FOV (T e Y) ---
    void HandleFOV()
    {
        if (playerCamera == null) return;

        if (Input.GetKey(KeyCode.T))
        {
            targetFOV -= fovChangeSpeed * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.Y))
        {
            targetFOV += fovChangeSpeed * Time.deltaTime;
        }

        targetFOV = Mathf.Clamp(targetFOV, minFOV, maxFOV);
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, Time.deltaTime * 10f);
    }

    // --- ESTAMINA Y REGENERACIÓN ---
    void HandleStaminaRegen()
    {
        if (stamina < maxStamina)
        {
            stamina += 2f * Time.deltaTime;
            stamina = Mathf.Clamp(stamina, 0f, maxStamina);
        }
    }

    // --- DETECCIÓN DE PISO ---
    private void OnCollisionStay(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                break;
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }

    // --- SALTO ---
    void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            if (stamina >= jumpStaminaCost)
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                isGrounded = false;
                stamina -= jumpStaminaCost;
                stamina = Mathf.Clamp(stamina, 0f, maxStamina);
            }
        }
    }

    // --- ATAQUE (Raycast al centro de la pantalla) ---
    void HandleShooting()
    {
        if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime && bullets > 0)
        {
            nextFireTime = Time.time + fireRate;
            bullets--;

            FireRaycast();
        }
    }

    void FireRaycast()
    {
        if (playerCamera == null) return;

        // Rayo desde el centro exacto de la pantalla (0.5, 0.5)
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // En 3ra persona la cámara está detrás del jugador; avanzamos el origen
        // para que no golpee la propia cápsula del Player y mantenga el alcance real
        float cameraOffsetDistance = isThirdPerson
            ? Vector3.Distance(playerCamera.transform.position, transform.position)
            : 0f;

        ray.origin += ray.direction * cameraOffsetDistance;

        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, weaponRange))
        {
            if (hit.collider.CompareTag("Enemy"))
            {
                EnemyController enemy = hit.collider.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    enemy.TakeDamage(weaponDamage);
                }
            }
        }
    }

    // --- MUNICIÓN ---
    public void AddAmmo(int amount)
    {
        bullets += amount;
        Debug.Log("Balas actuales: " + bullets);
    }

    // --- MONEDAS E INVENTARIO (ARRAY) ---
    public void AddCoin(string coinId)
    {
        // Si el array se llena, lo ampliamos conservando posiciones previas
        if (totalCoins >= coinInventory.Length)
        {
            System.Array.Resize(ref coinInventory, coinInventory.Length + 10);
        }

        // Guardamos cada moneda en una posición única del array
        coinInventory[totalCoins] = coinId;
        totalCoins++;
    }

    void HandleInventoryInput()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            Debug.Log("MONEDAS TOTALES EN INVENTARIO: " + totalCoins);
        }
    }

    // --- VIDA, MUERTE Y RESPAWN (F1) ---
    public void TakeDamage(float amount)
    {
        if (isDead) return;

        health -= amount;
        health = Mathf.Max(health, 0f);

        if (health <= 0f)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        rb.linearVelocity = Vector3.zero;
        Debug.Log("El personaje ha muerto. Presiona F1 para reaparecer o F2 para reiniciar la escena.");
    }

    void RespawnPlayer()
    {
        isDead = false;
        health = maxHealth;
        stamina = maxStamina;
        bullets = initialBullets;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = initialPosition;
        transform.rotation = initialRotation;

        Debug.Log("Personaje reaparecido con valores iniciales.");
    }
}