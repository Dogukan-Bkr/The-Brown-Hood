using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerMovementController : MonoBehaviour
{
    public static PlayerMovementController instance;
    private bool isDead;
    private DesktopInputController desktop;
    private Vector2 buttonDirection;
    private bool keyboardClimbing;
    private bool unfocused;
    private bool paused;
    private int resetFrame = -1;

    private bool ModalOpen => (blacksmithPanel != null && blacksmithPanel.activeInHierarchy) ||
        (Tent != null && Tent.activeInHierarchy) ||
        (UIController.instance != null && UIController.instance.pausePanel != null &&
            UIController.instance.pausePanel.activeInHierarchy);

    private bool CommandsBlocked => HostLifecycle.Paused || isDead || unfocused || paused || ModalOpen;
    internal static bool AttackBlocked => instance != null && instance.CommandsBlocked;
    internal static bool InputBlocked => HostLifecycle.Paused || (instance != null && instance.isDead);
    public GameObject normalPlayer, swordPlayer, spearPlayer, bowPlayer;
    public WeaponType currentWeapon = WeaponType.None;
    // UI panelleri
    public GameObject moveButtonPanel; // Butonlar için panel
    public GameObject moveJoystickPanel; // Joystick için panel

    // Hareket ayarlarý
    public float speed = 8f;
    private float moveInput = 0f;
    public float firstJumpForce = 9f;
    public float doubleJumpForce = 12f;
    public float fallMultiplier = 3f;
    public float lowJumpMultiplier = 2f;
    private Vector3 originalScale;
    //Joystick 
    public JoystickController joystick;
    // Geri itilme (Back Leash) deðiþkenleri
    public float backLeashTime, backLeashForce, backLeashCounter;

    // Animator ve Sprite Renderer bileþenleri
    public Animator normalAnim, swordAnim, spearAnim, bowAnim;
    public SpriteRenderer normalSpriteRenderer, swordSprite, spearSprite, bowSprite;

    // Zýplama deðiþkenleri
    public int maxJumps = 2;
    private int jumpCount = 0;
    public Transform groundCheck; // Inspector'da karakterin altýna ekle
    public LayerMask groundLayer; // Sadece zemin olan nesneler için bir Layer Mask
    public float groundCheckDistance = 0.2f; // Kontrol edilecek alanýn yarýçapý
    private bool jumpButtonPressed = false; // Butona basýldýðýný kontrol eden deðiþken
    public Button jumpButton;
    // Týrmanma deðiþkenleri
    public float climbspeed = 3f;
    private bool isOnLadder, isClimbing = false;
    private float qCooldownTime = 0.35f;
    private float qTime = 0f;
    private float verticalInput = 0f;
    public float ladderMinX;
    public float ladderMaxX;
    // Fizik bileþeni
    private Rigidbody2D rb;

    // Zemin kontrolü
    private bool isGrounded;
    private bool direction; // Oyuncunun baktýðý yön (true: sað, false: sol)

    // Dash (Atýlma) deðiþkenleri
    public float dashSpeed = 15f; // Dash hýzý
    public float dashDuration = 0.3f; // Dash süresi
    private bool isDashing = false; // Þu an dash yapýlýyor mu?
    private float dashTime = 0f; // Dash zamanlayýcýsý
    private float dashCooldown = 1f; // Dash atmak için gereken süre
    private float lastDashTime; // Son dash zamaný
    private bool dashButtonPressed = false;
    public Button dashButton;
    int swordCounter = 0;
    // Silah deðiþtirme sonrasý bekleme süresi
    private float weaponSwitchCooldown = 0.3f;
    private float weaponSwitchTime = 0f;
    public Button swordButton;
    public Button spearButton;
    public Button bowButton;
    // Ölüm efekti
    public GameObject deathEffect;
    //NPC
    private bool isNearBlackSmith = false;
    private bool isNearTent = false;
    public GameObject blacksmithPanel,Tent;
    private bool canOpenPanel = true; // Panel açýlýp açýlamayacaðýný kontrol eder
    private float panelCooldownTime = 3f; // 3 saniye bekleme süresi
    private float lastPanelOpenTime = 0f; // Son panel açma zamaný

    private void OnEnable()
    {
        desktop ??= new DesktopInputController();
        desktop.Enable();
        if (HostLifecycle.Paused) OnPauseBoundary();
    }

    private void OnDisable()
    {
        ClearInput();
        desktop?.Disable();
    }

    private void OnDestroy() => desktop?.Dispose();

    private void OnApplicationFocus(bool focused)
    {
        if (focused && unfocused) desktop?.Reset();
        unfocused = !focused;
        if (unfocused) ClearInput();
    }

    private void OnApplicationPause(bool suspended)
    {
        if (!suspended && paused) desktop?.Reset();
        paused = suspended;
        if (paused) ClearInput();
    }

    internal void OnPauseBoundary() => ClearInput();

    private void ClearInput()
    {
        resetFrame = Time.frameCount;
        if (rb != null && !isDead && backLeashCounter <= 0 && !(HostLifecycle.Active && isDashing))
            rb.linearVelocity = new Vector2(0f, isClimbing ? 0f : rb.linearVelocity.y);
        desktop?.Reset();
        buttonDirection = Vector2.zero;
        moveInput = verticalInput = 0;
        jumpButtonPressed = dashButtonPressed = false;
        if (joystick != null) joystick.Release();
        if (keyboardClimbing || (HostLifecycle.Paused && isClimbing)) SetClimbButtonState(false);
        keyboardClimbing = false;
        if (instance != this) return;
        if (SwordController.instance != null) SwordController.instance.ClearPress();
        if (SpearController.instance != null) SpearController.instance.ClearPress();
    }

    private void ReadDirection()
    {
        bool buttons = moveButtonPanel.activeInHierarchy;
        if (!buttons) buttonDirection = Vector2.zero;
        bool stick = moveJoystickPanel.activeInHierarchy && joystick != null;
        Vector2 mobile = stick ? joystick.Direction : buttonDirection;
        Vector2 keys = desktop != null ? desktop.DirectionInput() : Vector2.zero;
        // Presentation may hide both touch panels. Only shot mode locks directional input here.
        if (ShotModeController.instance != null && ShotModeController.instance.isShotMode) keys = Vector2.zero;
        Vector2 directionInput = mobile != Vector2.zero ? mobile : keys;
        moveInput = directionInput.x;
        verticalInput = directionInput.y;

        if (keys.y != 0 && isOnLadder && !isClimbing)
        {
            SetClimbButtonState(true);
            keyboardClimbing = isClimbing;
        }
        else if (keyboardClimbing && (keys.y == 0 || !isOnLadder))
        {
            keyboardClimbing = false;
            SetClimbButtonState(false);
        }
    }

    private void ClosePanel()
    {
        var ui = UIController.instance;
        if (ui == null) return;
        if (ui.pausePanel != null && ui.pausePanel.activeInHierarchy) ui.ClosePausePanel();
        else if (blacksmithPanel != null && blacksmithPanel.activeInHierarchy) ui.CloseBlacksmithPanel();
        else if (Tent != null && Tent.activeInHierarchy) ui.CloseTentPanel();
    }

    internal bool TryInteract()
    {
        if (HostLifecycle.Paused || !canOpenPanel || (!isNearBlackSmith && !isNearTent)) return false;
        if (isNearBlackSmith) OpenBlacksmithPanel();
        else OpenTentPanel();
        if (UIController.instance != null) UIController.instance.RefreshTouchControls();
        lastPanelOpenTime = Time.time;
        canOpenPanel = false;
        return true;
    }


    private void Start()
    {
        if (swordButton != null)
        {
            swordButton.onClick.AddListener(OnSwordButtonClick);
        }if (spearButton != null)
        {
            spearButton.onClick.AddListener(OnSpearButtonClick);
        }
        if (bowButton != null)
        {
            bowButton.onClick.AddListener(OnBowButtonClick);
        }
        
    }
    private void Awake()
    {
        instance = this;
        rb = GetComponent<Rigidbody2D>();
        isDead = false;
       

        // Sprite Renderer bileþeni atanmýþ mý kontrol et, eðer yoksa al
        if (normalSpriteRenderer == null && normalPlayer != null)
        {
            normalSpriteRenderer = normalPlayer.GetComponent<SpriteRenderer>();
        }
        if (swordSprite == null && swordPlayer != null)
        {
            swordSprite = swordPlayer.GetComponent<SpriteRenderer>();
        }
        if (spearSprite == null && spearPlayer != null)
        {
            spearSprite = spearPlayer.GetComponent<SpriteRenderer>();
        }
        if (bowSprite == null && bowPlayer != null)
        {
            bowSprite = bowPlayer.GetComponent<SpriteRenderer>();
        }
    }

    void Update()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (WebGLInputVisibility.ConsumeHidden() != 0)
        {
            ClearInput();
            return;
        }
#endif
        if (isDead || unfocused || paused || HostLifecycle.ExternalPause) return;
        if (HostLifecycle.Active && Time.frameCount == resetFrame) return;
        if (ModalOpen)
        {
            ClearInput();
            if (desktop != null && desktop.ClosePressed) ClosePanel();
            return;
        }

        if (backLeashCounter <= 0)
        {
            if (Time.time - lastPanelOpenTime >= panelCooldownTime) canOpenPanel = true;
            if (Time.frameCount != resetFrame) desktop?.Dispatch(this);
            if (ModalOpen)
            {
                ClearInput();
                return;
            }
            ReadDirection();

            isGrounded = Physics2D.Raycast(groundCheck.position, Vector2.down, groundCheckDistance, groundLayer);

            // Butonlara olaylarý baðlayalým
            // Kýlýç butonu 
            if (swordButton != null)
            {
                bool hasSword = swordCounter >= 1;
                swordButton.interactable = hasSword;
            }

            // Mýzrak butonu 
            if (spearButton != null)
            {
                bool hasSpear = GameManager.instance.spearCount > 0;
                spearButton.interactable = hasSpear;
            }

            // Yay butonu 
            if (bowButton != null)
            {
                bool hasBow = GameManager.instance.arrowCount > 0;
                bowButton.interactable = hasBow;
            }
            Jump();
            Move();
            CheckMoveDirection();
            Dash();
            Climb();
            HandleWeaponAttack();

            if (normalPlayer.activeSelf)
            {
                normalSpriteRenderer.color = new Color(normalSpriteRenderer.color.r, normalSpriteRenderer.color.g, normalSpriteRenderer.color.b, 1f);
            }
            else if (swordPlayer.activeSelf)
            {
                swordSprite.color = new Color(swordSprite.color.r, swordSprite.color.g, swordSprite.color.b, 1f);
                swordCounter++;
            }
            else if (spearPlayer.activeSelf)
            {
                spearSprite.color = new Color(spearSprite.color.r, spearSprite.color.g, spearSprite.color.b, 1f);
            }
            else if (bowPlayer.activeSelf)
            {
                bowSprite.color = new Color(bowSprite.color.r, bowSprite.color.g, bowSprite.color.b, 1f);
            }
        }
        else
        {
            // Geri itilme süresi devam ederken karakterin geriye gitmesini saðla
            backLeashCounter -= Time.deltaTime;
            if (direction)
                rb.linearVelocity = new Vector2(-backLeashForce, rb.linearVelocity.y);
            else
                rb.linearVelocity = new Vector2(backLeashForce, rb.linearVelocity.y);
        }

        if (qTime > 0)
        {
            qTime -= Time.deltaTime;
        }

        // Silah deðiþtirme cooldown kontrolü
        if (weaponSwitchTime > 0)
        {
            weaponSwitchTime -= Time.deltaTime;
        }

        // Mýzrak sayýsý sýfýra düþtüðünde silah deðiþtirme iþlemini kontrol et
        if (currentWeapon == WeaponType.Spear && GameManager.instance.spearCount <= 0)
        {
            SetActiveWeapon(WeaponType.None);
        }
    }




    public void OnSwordButtonClick()
    {
        if (CommandsBlocked) return;
        if (GameManager.instance != null && !isClimbing && !isDashing && weaponSwitchTime <= 0 && qTime <= 0)
        {
            // Saldýrý sýrasýnda silah deðiþtirmeyi engelle
            if ((SwordController.instance != null && SwordController.instance.isAttacking) ||
                (SpearController.instance != null && (SpearController.instance.isAttacking || SpearController.instance.isAiming)) ||
                (BowController.instance != null && BowController.instance.isShooting))
            {
                return;
            }

            // Kýlýç geçiþi
            if (swordCounter > 1)
            {
                SetActiveWeapon(WeaponType.Sword);
                qTime = qCooldownTime;
            }
        }
    }

    // Mýzrak butonuna basýldýðýnda
    public void OnSpearButtonClick()
    {
        if (CommandsBlocked) return;
        if (GameManager.instance != null && !isClimbing && !isDashing && weaponSwitchTime <= 0 && qTime <= 0)
        {
            // Saldýrý sýrasýnda silah deðiþtirmeyi engelle
            if ((SwordController.instance != null && SwordController.instance.isAttacking) ||
                (SpearController.instance != null && (SpearController.instance.isAttacking || SpearController.instance.isAiming)) ||
                (BowController.instance != null && BowController.instance.isShooting))
            {
                return;
            }

            // Mýzrak geçiþi
            if (GameManager.instance.spearCount > 0)
            {
                SetActiveWeapon(WeaponType.Spear);
                qTime = qCooldownTime;
            }
        }
    }

    // Yay butonuna basýldýðýnda
    public void OnBowButtonClick()
    {
        if (CommandsBlocked) return;
        if (GameManager.instance != null && !isClimbing && !isDashing && weaponSwitchTime <= 0 && qTime <= 0)
        {
            // Saldýrý sýrasýnda silah deðiþtirmeyi engelle
            if ((SwordController.instance != null && SwordController.instance.isAttacking) ||
                (SpearController.instance != null && (SpearController.instance.isAttacking || SpearController.instance.isAiming)) ||
                (BowController.instance != null && BowController.instance.isShooting))
            {
                return;
            }

            // Yay geçiþi
            if (GameManager.instance.arrowCount > 0)
            {
                SetActiveWeapon(WeaponType.Bow);
                qTime = qCooldownTime;
            }
        }
    }

    

    // Silah deðiþtirme iþlemi
    void SetActiveWeapon(WeaponType weaponType)
    {
        currentWeapon = weaponType;
        normalPlayer.SetActive(weaponType == WeaponType.None);
        swordPlayer.SetActive(weaponType == WeaponType.Sword);
        spearPlayer.SetActive(weaponType == WeaponType.Spear);
        bowPlayer.SetActive(weaponType == WeaponType.Bow);

        // Eðer None durumundan baþka bir silaha geçiliyorsa, hareketi devam ettir
        if (weaponType != WeaponType.None)
        {
            ResumeMovement();
        }

        // Silah geçiþi yapýlýrken, ok ve mýzrak sayýsýný kontrol et
        if (weaponType == WeaponType.Spear && GameManager.instance.spearCount <= 0)
        {
            currentWeapon = WeaponType.Sword;  // Tekrar SetActiveWeapon çaðýrmadan direkt deðiþtir
        }
        else if (weaponType == WeaponType.Bow && GameManager.instance.arrowCount <= 0)
        {
            currentWeapon = WeaponType.None;
        }
    }

    // Silah saldýrýsý
    void HandleWeaponAttack()
    {
        if (isDead) return;
        if (SwordController.instance != null && currentWeapon == WeaponType.Sword)
        {
            SwordController.instance.SwordAttack();
        }
        if (SpearController.instance != null && currentWeapon == WeaponType.Spear)
        {
            SpearController.instance.SpearAttack();
        }
    }

    // Varsayýlan silah ayarlarý (Kýlýç)
    public void DefaultWeapon()
    {
        if (isDead) return;
        SetActiveWeapon(WeaponType.Sword);
    }


    // Oyuncunun yatay hareketini yönetir
    void Move()
    {
        if (!isDashing) // Dash sýrasýnda hareket etme
        {
            rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);

            // Animator’a hýz bilgisini göndererek animasyonlarý tetikle
            float speedValue = Mathf.Abs(rb.linearVelocity.x);

            if (normalPlayer.activeSelf)
                normalAnim.SetFloat("speed", speedValue);
            else if (swordPlayer.activeSelf)
                swordAnim.SetFloat("speed", speedValue);
            else if (spearPlayer.activeSelf)
                spearAnim.SetFloat("speed", speedValue);
            else if (bowPlayer.activeSelf)
                bowAnim.SetFloat("speed", speedValue);
        }
    }
    public void MoveLeft() { if (!CommandsBlocked) moveInput = buttonDirection.x = -1f; }
    public void MoveRight() { if (!CommandsBlocked) moveInput = buttonDirection.x = 1f; }
    public void StopMoving() { moveInput = buttonDirection.x = 0f; }
    // Karakterin yönünü deðiþtirir
    void CheckMoveDirection()
    {
        if (rb.linearVelocity.x < 0) // Sol tarafa bakýyor
        {
            transform.localScale = new Vector3(-1, 1, 1);
            direction = false;
        }
        else if (rb.linearVelocity.x > 0) // Sað tarafa bakýyor
        {
            transform.localScale = Vector3.one;
            direction = true;
        }
    }

    // uGUI onClick delivers a pulse. The next movement update consumes it once.
    public void SetJumpButtonState(bool state)
    {
        if (state && !CommandsBlocked && backLeashCounter <= 0f && jumpCount < maxJumps)
            jumpButtonPressed = true;
    }

    private void OnCollisionEnter2D(Collision2D collision) => RefreshJumpAllowance(collision);
    private void OnCollisionStay2D(Collision2D collision) => RefreshJumpAllowance(collision);

    private void RefreshJumpAllowance(Collision2D collision)
    {
        if (jumpCount == 0 || isDead || (groundLayer.value & (1 << collision.gameObject.layer)) == 0)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            var contact = collision.GetContact(i);
            if (contact.normal.y <= 0f) continue;
            var velocity = rb.GetPointVelocity(contact.point);
            if (collision.rigidbody != null)
                velocity -= collision.rigidbody.GetPointVelocity(contact.point);
            if (Vector2.Dot(velocity, contact.normal) <= 0.01f)
            {
                jumpCount = 0;
                return;
            }
        }
    }

    public void Jump()
    {
        if (isDead) return;
        bool requested = jumpButtonPressed;
        jumpButtonPressed = false;
        if (requested && jumpCount < maxJumps) // Zýplama sayýsý maxJumps'dan küçükse zýpla
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0); // Önceki düþüþ hýzýný sýfýrla

            float jumpPower = (jumpCount == 0) ? firstJumpForce : doubleJumpForce; // Ýlk zýplama ve double jump kuvveti
            rb.AddForce(Vector2.up * jumpPower, ForceMode2D.Impulse); // Zýplama kuvveti uygula
            AudioManager.instance.PlayAudio(0); // Zýplama sesi
            jumpCount++; // Zýplama sayýsýný artýr
        }

        // Daha gerçekçi bir zýplama eðrisi için ekstra fiziksel kuvvet uygula
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.deltaTime;
        }
        else if (rb.linearVelocity.y > 0)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.deltaTime;
        }

        if (isGrounded && jumpButton != null)
            jumpButton.interactable = true;

        // Animator’a zemin durumu ve zýplama kuvveti bilgisini gönder
        if (normalPlayer.activeSelf)
        {
            normalAnim.SetBool("isGrounded", isGrounded);
            normalAnim.SetFloat("firstJumpForce", rb.linearVelocity.y);
        }
        else if (swordPlayer.activeSelf)
        {
            swordAnim.SetBool("isGrounded", isGrounded);
            swordAnim.SetFloat("firstJumpForce", rb.linearVelocity.y);
        }
        else if (spearPlayer.activeSelf)
        {
            spearAnim.SetBool("isGrounded", isGrounded);
            spearAnim.SetFloat("firstJumpForce", rb.linearVelocity.y);
        }
        else if (bowPlayer.activeSelf)
        {
            bowAnim.SetBool("isGrounded", isGrounded);
            bowAnim.SetFloat("firstJumpForce", rb.linearVelocity.y);
        }
    }


    // Dash (Atýlma) fonksiyonu
    public void SetDashButtonState(bool state)
    {
        if (CommandsBlocked) return;
        // Butona týklanýnca çaðrýlacak, cooldown kontrolü yapýlýyor
        if (Time.time >= lastDashTime + dashCooldown)
        {
            dashButtonPressed = state;
        }
        
    }

    public void DashButtonPressed()
    {
        if (isDead) return;
        if (dashButtonPressed && !isDashing && Time.time >= lastDashTime + dashCooldown)
        {
            DashCheck();
            lastDashTime = Time.time; // Son dash zamaný güncellenir
            dashButtonPressed = false; // Butonu devre dýþý býrak
        }
    }
    void Dash()
    {
        if (dashButtonPressed && !isDashing && Time.time >= lastDashTime + dashCooldown)
        {
            DashCheck();
            lastDashTime = Time.time; // Son dash zamaný güncellenir
            dashButtonPressed = false; // Butonu devre dýþý býrak
        }

        if (isDashing)
        {
            dashTime -= Time.deltaTime;
            if (dashTime <= 0)
            {
                isDashing = false;
                weaponSwitchTime = weaponSwitchCooldown;
            }
        }
    }
    // Dash kontrolü ve uygulanmasý
    void DashCheck()
    {
        isDashing = true; // Dash aktif hale getirildi
        dashTime = dashDuration; // Dash süresi baþlatýldý

        // Dash animasyonunu tetikle
        if (normalPlayer.activeSelf)
        {
            normalAnim.SetTrigger("dash");
        }
        else if (swordPlayer.activeSelf)
        {
            swordAnim.SetTrigger("dash");
        }
        else if (spearPlayer.activeSelf)
        {
            spearAnim.SetTrigger("dash");
        }
        else if (bowPlayer.activeSelf)
        {
            bowAnim.SetTrigger("dash");
        }

        // Dash yönünü belirle (karakterin baktýðý yöne göre)
        if (direction)
        {
            rb.linearVelocity = new Vector2(dashSpeed, rb.linearVelocity.y); // Saða Dash
        }
        else
        {
            rb.linearVelocity = new Vector2(-dashSpeed, rb.linearVelocity.y); // Sola Dash
        }
    }
    // Karakter geri itilme durumuna geçtiðinde çalýþýr
    public void BackLeash()
    {
        if (isDead) return;
        jumpButtonPressed = false;
        backLeashCounter = backLeashTime; // Geri itilme zamanýný baþlat
        if (normalPlayer.activeSelf)
        {
            normalSpriteRenderer.color = new Color(normalSpriteRenderer.color.r, normalSpriteRenderer.color.g, normalSpriteRenderer.color.b, 0.5f); // Karakteri yarý saydam yap
        }
        else if (swordPlayer.activeSelf)
        {
            swordSprite.color = new Color(swordSprite.color.r, swordSprite.color.g, swordSprite.color.b, 0.5f); // Karakteri yarý saydam yap
        }
        else if (spearPlayer.activeSelf)
        {
            spearSprite.color = new Color(spearSprite.color.r, spearSprite.color.g, spearSprite.color.b, 0.5f); // Karakteri yarý saydam yap
        }
        else if (bowPlayer.activeSelf)
        {
            bowSprite.color = new Color(bowSprite.color.r, bowSprite.color.g, bowSprite.color.b, 0.5f); // Karakteri yarý saydam yap
        }
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y); // Karakterin hýzýný sýfýrla

        // Eðer karakter merdivendeyse düþmesini saðla
        if (isClimbing)
        {
            isClimbing = false;
            rb.gravityScale = 3; // Yerçekimini hemen devreye sok
            if (normalPlayer.activeSelf)
            {
                normalAnim.SetBool("isClimbing", false);
            }
            else if (swordPlayer.activeSelf)
            {
                swordAnim.SetBool("isClimbing", false);
            }
            else if (spearPlayer.activeSelf)
            {
                spearAnim.SetBool("isClimbing", false);
            }
            else if (bowPlayer.activeSelf)
            {
                bowAnim.SetBool("isClimbing", false);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Ladder"))
        {
            isOnLadder = true;

            // Merdivenin sýnýrlarýný alýyoruz
            ladderMinX = collision.bounds.min.x; // Merdivenin sol sýnýrý
            ladderMaxX = collision.bounds.max.x; // Merdivenin sað sýnýrý
        }
        if (collision.CompareTag("BlackSmith")) { isNearBlackSmith = true; }
        if (collision.CompareTag("Tent")) { isNearTent = true; }
    }


    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Ladder")) isOnLadder = false;
        if (collision.CompareTag("BlackSmith")) { isNearBlackSmith = false; }
        if (collision.CompareTag("Tent")) { isNearTent = false; }
    }

    public void SetClimbButtonState(bool state)
    {
        if (isDead) return;
        // Butona basýldýðýnda climb iþlemine baþla
        if (state && !CommandsBlocked && isOnLadder && qTime <= 0)
        {
            isClimbing = true;
        }
        else if (!state) // Buton býrakýldýðýnda climb iþlemini durdur
        {
            isClimbing = false;
            qTime = qCooldownTime; // Q tuþu için bekleme süresi
        }
    }

    // Dikey hareket için
    public void MoveUp() { if (!CommandsBlocked) verticalInput = buttonDirection.y = 1f; }  // Yukarý hareket
    public void MoveDown() { if (!CommandsBlocked) verticalInput = buttonDirection.y = -1f; }  // Aþaðý hareket
    public void StopClimbing() { verticalInput = buttonDirection.y = 0f; }  // Dikey hareketi durdur

    void Climb()
    {
        
        if (normalPlayer.activeSelf)
        {
            if ((isOnLadder && qTime <= 0)) 
            {
                if (isClimbing)
                {
                    // Yatay hareketi sýnýrlamak için moveInput kullanýyoruz
                    float horizontalInput = moveInput; // Yatay input
                    float newX = Mathf.Clamp(rb.position.x + horizontalInput * climbspeed * Time.deltaTime, ladderMinX, ladderMaxX);
                    rb.position = new Vector2(newX, rb.position.y);  // Yatay hareketi sýnýrlýyoruz, dikey hareketi ayný býrakýyoruz

                    rb.linearVelocity = new Vector2(0, verticalInput * climbspeed); // Yalnýzca dikey hareketi uygula
                    rb.gravityScale = 0; // Yerçekimi devre dýþý býrakýlýyor
                    normalAnim.SetBool("isClimbing", true);
                    normalAnim.SetFloat("climbSpeed", Mathf.Abs(rb.linearVelocity.y));
                }
                else
                {
                    normalAnim.SetBool("isClimbing", false);
                    rb.gravityScale = 3; // Yerçekimini devreye sok
                }
            }
            else
            {
                // Merdiven dýþýnda veya týrmanmýyorsa
                rb.gravityScale = 3; // Yerçekimi devreye girer
                normalAnim.SetBool("isClimbing", false);
            }
        }
        else if (swordPlayer.activeSelf)
        {
            if (isOnLadder && qTime <= 0)
            {
                if (isClimbing)
                {
                    // Yatay hareketi sýnýrlamak için moveInput kullanýyoruz
                    float horizontalInput = moveInput; // Yatay input
                    float newX = Mathf.Clamp(rb.position.x + horizontalInput * climbspeed * Time.deltaTime, ladderMinX, ladderMaxX);
                    rb.position = new Vector2(newX, rb.position.y);  // Yatay hareketi sýnýrlýyoruz, dikey hareketi ayný býrakýyoruz

                    rb.linearVelocity = new Vector2(0, verticalInput * climbspeed); // Yalnýzca dikey hareketi uygula
                    rb.gravityScale = 0; // Yerçekimi devre dýþý býrakýlýyor
                    swordAnim.SetBool("isClimbing", true);
                    swordAnim.SetFloat("climbSpeed", Mathf.Abs(rb.linearVelocity.y));
                }
                else
                {
                    swordAnim.SetBool("isClimbing", false);
                    rb.gravityScale = 3; // Yerçekimini devreye sok
                }
            }
            else
            {
                // Merdiven dýþýnda veya týrmanmýyorsa
                rb.gravityScale = 3; // Yerçekimi devreye girer
                swordAnim.SetBool("isClimbing", false);
            }
        }
        else if (spearPlayer.activeSelf)
        {
            if (isOnLadder && qTime <= 0)
            {
                if (isClimbing)
                {
                    // Yatay hareketi sýnýrlamak için moveInput kullanýyoruz
                    float horizontalInput = moveInput; // Yatay input
                    float newX = Mathf.Clamp(rb.position.x + horizontalInput * climbspeed * Time.deltaTime, ladderMinX, ladderMaxX);
                    rb.position = new Vector2(newX, rb.position.y);  // Yatay hareketi sýnýrlýyoruz, dikey hareketi ayný býrakýyoruz

                    rb.linearVelocity = new Vector2(0, verticalInput * climbspeed); // Yalnýzca dikey hareketi uygula
                    rb.gravityScale = 0; // Yerçekimi devre dýþý býrakýlýyor
                    spearAnim.SetBool("isClimbing", true);
                    spearAnim.SetFloat("climbSpeed", Mathf.Abs(rb.linearVelocity.y));
                }
                else
                {
                    spearAnim.SetBool("isClimbing", false);
                    rb.gravityScale = 3; // Yerçekimini devreye sok
                }
            }
            else
            {
                // Merdiven dýþýnda veya týrmanmýyorsa
                rb.gravityScale = 3; // Yerçekimi devreye girer
                spearAnim.SetBool("isClimbing", false);
            }
        }
        else if (bowPlayer.activeSelf)
        {
            if (isOnLadder && qTime <= 0)
            {
                if (isClimbing)
                {
                    // Yatay hareketi sýnýrlamak için moveInput kullanýyoruz
                    float horizontalInput = moveInput; // Yatay input
                    float newX = Mathf.Clamp(rb.position.x + horizontalInput * climbspeed * Time.deltaTime, ladderMinX, ladderMaxX);
                    rb.position = new Vector2(newX, rb.position.y);  // Yatay hareketi sýnýrlýyoruz, dikey hareketi ayný býrakýyoruz

                    rb.linearVelocity = new Vector2(0, verticalInput * climbspeed); // Yalnýzca dikey hareketi uygula
                    rb.gravityScale = 0; // Yerçekimi devre dýþý býrakýlýyor
                    bowAnim.SetBool("isClimbing", true);
                    bowAnim.SetFloat("climbSpeed", Mathf.Abs(rb.linearVelocity.y));
                }
                else
                {
                    bowAnim.SetBool("isClimbing", false);
                    rb.gravityScale = 3; // Yerçekimini devreye sok
                }
            }
            else
            {
                // Merdiven dýþýnda veya týrmanmýyorsa
                rb.gravityScale = 3; // Yerçekimi devreye girer
                bowAnim.SetBool("isClimbing", false);
            }
        }
    }
    public void PlayerDead()
    {
        var health = GetComponent<PlayerHealthController>();
        if (health != null) health.Die();
    }

    internal void BeginDeath(Vector3 hitPosition)
    {
        isDead = true;
        ClearInput();
        var sword = GetComponentInChildren<SwordController>(true);
        var spear = GetComponentInChildren<SpearController>(true);
        var bow = GetComponentInChildren<BowController>(true);
        bool weaponLocked = (sword != null && sword.isAttacking) ||
            (spear != null && (spear.isAttacking || spear.isAiming)) || (bow != null && bow.isShooting);
        if (sword != null) sword.CancelAttack();
        if (spear != null)
        {
            spear.CancelAttack();
            spear.isAiming = false;
        }
        if (bow != null) bow.CancelPendingShot();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            if (weaponLocked) rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (weaponLocked || isClimbing || isOnLadder) rb.gravityScale = 3f;
        }
        moveInput = verticalInput = backLeashCounter = dashTime = 0f;
        jumpCount = 0;
        jumpButtonPressed = dashButtonPressed = isGrounded = false;
        isDashing = isClimbing = isOnLadder = false;
        isNearBlackSmith = isNearTent = false;
        var animator = normalPlayer != null && normalPlayer.activeSelf ? normalAnim :
            swordPlayer != null && swordPlayer.activeSelf ? swordAnim :
            spearPlayer != null && spearPlayer.activeSelf ? spearAnim :
            bowPlayer != null && bowPlayer.activeSelf ? bowAnim : null;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("isClimbing", false);
            animator.SetTrigger("isDead");
        }
        if (deathEffect != null) StartCoroutine(CreateDeathEffect(hitPosition));
    }

    internal void EndDeath() => isDead = false;

    private IEnumerator CreateDeathEffect(Vector3 hitPosition)
    {
        yield return new WaitForSeconds(0.5f);
        if (deathEffect != null) Instantiate(deathEffect, hitPosition, Quaternion.identity);
    }

    public void StopPlayer()
    {
        Debug.Log("StopPlayer called");
        rb.linearVelocity = Vector2.zero; // Karakterin hýzýný sýfýrla
        rb.gravityScale = 0; // Yerçekimini devre dýþý býrak
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation; // Karakterin pozisyonunu ve rotasyonunu dondur
        if (normalPlayer.activeSelf)
        {
            normalAnim.SetFloat("speed", 0);
        }
        else if (swordPlayer.activeSelf)
        {
            swordAnim.SetFloat("speed", 0);
        }
        else if (spearPlayer.activeSelf)
        {
            spearAnim.SetFloat("speed", 0);
        }
        else if (bowPlayer.activeSelf)
        {
            bowAnim.SetFloat("speed", 0);
        }
    }

    public void ResumeMovement()
    {
        Debug.Log("ResumeMovement called");
        rb.gravityScale = 3; // Yerçekimini yeniden etkinleþtir
        rb.constraints = RigidbodyConstraints2D.FreezeRotation; // Sadece rotasyonu dondur
        if (normalPlayer.activeSelf)
        {
            normalAnim.SetFloat("speed", rb.linearVelocity.x);
        }
        else if (swordPlayer.activeSelf)
        {
            swordAnim.SetFloat("speed", rb.linearVelocity.x);
        }
        else if (spearPlayer.activeSelf)
        {
            spearAnim.SetFloat("speed", rb.linearVelocity.x);
        }
        else if (bowPlayer.activeSelf)
        {
            bowAnim.SetFloat("speed", rb.linearVelocity.x);
        }
    }
    void OpenBlacksmithPanel()
    {
        blacksmithPanel.SetActive(true);
        StopPlayer();
    }
    void OpenTentPanel()
    {
        Tent.SetActive(true);
        StopPlayer();
    }
    void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * groundCheckDistance);
        }
    }
    public enum WeaponType
    {
        None,
        Sword,
        Spear,
        Bow
    }
}

