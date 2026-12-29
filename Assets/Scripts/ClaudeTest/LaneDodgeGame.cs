using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// One-button launcher, driven by Unity 2D physics (top-down, so no gravity).
// Hold Space to charge, let go to launch the player up through the windows between moving blocks.
// Each row runs one way like a conveyor belt. Blocks carry the player sideways and crush them
// against the side wall if they stay too long. Spikes are deadly too.
// This component builds the whole level when you press Play.
public class LaneDodgeGame : MonoBehaviour
{
    [Header("Launch")]
    [Tooltip("Impulse from a quick tap.")]
    public float minLaunch = 2f;
    [Tooltip("Impulse from a full charge.")]
    public float maxLaunch = 34f;
    [Tooltip("Seconds of holding Space for a full charge.")]
    public float fullChargeTime = 0.9f;
    [Tooltip("1 = power rises evenly. Higher = gentler taps, with most of the power late in the hold.")]
    public float chargeCurve = 1.6f;
    [Tooltip("Rigidbody2D linear damping. A launch travels about Impulse / this.")]
    public float launchDamping = 2.4f;
    public float playerSize = 0.7f;

    [Header("Level")]
    [Tooltip("Distance from the centre to each side wall.")]
    public float halfWidth = 6f;
    [Tooltip("Distance from one row of blocks to the next.")]
    public float rowSpacing = 3f;
    public float blockHeight = 1f;
    public float minBlockWidth = 0.8f;
    public float maxBlockWidth = 1.2f;
    [Tooltip("Rows in a group run the same way in step, so their windows line up for a long shot.")]
    public int minRowsPerGroup = 2;
    public int maxRowsPerGroup = 4;
    [Range(0f, 1f), Tooltip("Chance of each possible spike block appearing behind a row. There are up to two spots per row.")]
    public float spikeChance = 0.6f;
    public float spikeHeight = 0.6f;

    [Header("Difficulty (start -> hardest)")]
    public float startRowSpeed = 2.4f;
    public float endRowSpeed = 4.2f;
    public float startWindow = 2f;
    public float endWindow = 1.5f;
    [Tooltip("How many rows until the hardest settings are reached.")]
    public int rowsToHardest = 40;

    [Header("Colours")]
    public Color backgroundColor = new Color(0.09f, 0.10f, 0.15f);
    public Color playerColor = new Color(1f, 0.82f, 0.25f);
    public Color blockColor = new Color(0.30f, 0.68f, 0.95f);
    public Color spikeColor = new Color(0.93f, 0.27f, 0.30f);
    public Color wallColor = new Color(0.22f, 0.24f, 0.33f);

    public bool IsGameOver { get; private set; }
    public float Distance { get; private set; }
    public LaneDodgePlayer Player { get; private set; }
    public string DeathText { get; private set; }

    const float RestartDelay = 0.5f;   // so a held or mashed Space doesn't skip the game over screen
    const float WallThickness = 8f;    // wide enough to hide the blocks that slide out past the walls
    const float ExitRoom = 2.4f;       // spike-free space beside each wall, so there is always a way out before being crushed
    const float ShotTimePerRow = 0.15f; // about how long a hard launch takes to cross one row

    // Shared by every row in a group.
    struct RowPattern
    {
        public float blockWidth, spacing, shift, velocity;
        public float spikeWidth, spikeX1, spikeX2; // same spots in every row, so clear lanes run through the group
    }

    readonly Dictionary<int, GameObject> sections = new Dictionary<int, GameObject>();
    Transform levelRoot;
    Camera cam;
    Sprite squareSprite, spikeSprite;
    Material spriteMaterial;
    PhysicsMaterial2D slippery;
    int nextSection;
    float gameOverTime;
    RowPattern pattern;
    int rowsLeftInGroup, rowInGroup;
    float direction;

    void Awake()
    {
        cam = Camera.main;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = backgroundColor;

        squareSprite = MakeSquareSprite();
        spikeSprite = MakeSpikeSprite();
        // Unlit, because the scene has no 2D lights.
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        spriteMaterial = new Material(shader);
        // No friction, so blocks push with their sides but don't drag the player when brushed from below.
        slippery = new PhysicsMaterial2D("Slippery") { friction = 0f, bounciness = 0f };

        NewGame();
    }

    void NewGame()
    {
        if (levelRoot != null)
        {
            levelRoot.gameObject.SetActive(false); // Destroy only happens at the end of the frame
            Destroy(levelRoot.gameObject);
        }
        levelRoot = new GameObject("Level").transform;
        sections.Clear();
        rowsLeftInGroup = 0;
        direction = Random.value < 0.5f ? -1f : 1f;
        nextSection = -2; // sections below 0 are walls only
        IsGameOver = false;
        Distance = 0f;

        GameObject go = new GameObject("Player");
        go.transform.SetParent(levelRoot, false);
        Transform body = AddSprite(go.transform, squareSprite, playerColor, Vector2.zero, Vector2.one * playerSize, 4);
        Color aimColor = playerColor;
        aimColor.a = 0.35f;
        Transform aim = AddSprite(go.transform, squareSprite, aimColor, Vector2.zero, Vector2.zero, 3);
        AddBox(go, Vector2.zero, Vector2.one * playerSize);
        Player = go.AddComponent<LaneDodgePlayer>();
        Player.Init(this, body, aim, spriteMaterial);

        UpdateCamera(true);
        SpawnSections();
    }

    void Update()
    {
        if (IsGameOver)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame && Time.time - gameOverTime > RestartDelay)
                NewGame();
            return;
        }
        Distance = Mathf.Max(Distance, Player.transform.position.y);
        SpawnSections();
    }

    void LateUpdate()
    {
        UpdateCamera(false);
    }

    public void GameOver(string reason)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        DeathText = reason;
        gameOverTime = Time.time;
        // Freeze everything where it was.
        foreach (Rigidbody2D body in levelRoot.GetComponentsInChildren<Rigidbody2D>())
            body.simulated = false;
    }

    void UpdateCamera(bool snap)
    {
        // Always fit the full lane width, whatever the Game view's shape.
        cam.orthographicSize = Mathf.Max(8f, (halfWidth + 0.5f) / cam.aspect);
        float targetY = Player.transform.position.y + cam.orthographicSize * 0.5f;
        Vector3 p = cam.transform.position;
        float y = snap ? targetY : Mathf.Lerp(p.y, targetY, 1f - Mathf.Exp(-8f * Time.deltaTime));
        cam.transform.position = new Vector3(0f, y, -10f);
    }

    // ---------- Level ----------

    void SpawnSections()
    {
        float reach = cam.orthographicSize * 2f + rowSpacing;
        float playerY = Player.transform.position.y;
        while (SectionBase(nextSection) < playerY + reach)
        {
            sections[nextSection] = BuildSection(nextSection);
            nextSection++;
        }

        // Sections are built in order, so the oldest is always the lowest key.
        int oldest = nextSection - sections.Count;
        while (SectionBase(oldest + 1) < playerY - reach)
        {
            Destroy(sections[oldest]);
            sections.Remove(oldest);
            oldest++;
        }
    }

    float SectionBase(int index)
    {
        return 1f + index * rowSpacing;
    }

    GameObject BuildSection(int index)
    {
        GameObject section = new GameObject("Section " + index);
        section.transform.SetParent(levelRoot, false);
        section.transform.position = new Vector3(0f, SectionBase(index), 0f);

        // Side walls
        Vector2 wallSize = new Vector2(WallThickness, rowSpacing);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject wall = NewChild("Wall", section.transform,
                new Vector2(side * (halfWidth + WallThickness * 0.5f), rowSpacing * 0.5f));
            AddSprite(wall.transform, squareSprite, wallColor, Vector2.zero, wallSize, 5);
            AddBox(wall, Vector2.zero, wallSize);
        }
        if (index < 0) return section;

        float difficulty = Mathf.Clamp01(index / (float)Mathf.Max(1, rowsToHardest));
        if (rowsLeftInGroup <= 0) StartGroup(difficulty);

        // Enough blocks to stretch past both walls. Each one that runs off one end comes back in at the other,
        // hidden behind the wall.
        float blockY = rowSpacing * 0.5f;
        int count = Mathf.CeilToInt((halfWidth + pattern.blockWidth + 0.5f) * 2f / pattern.spacing);
        // Later rows lag a little, so the window is still there when a hard launch reaches them.
        float shift = pattern.shift - pattern.velocity * ShotTimePerRow * rowInGroup;
        Vector2 size = new Vector2(pattern.blockWidth, blockHeight);
        for (int i = 0; i < count; i++)
        {
            GameObject go = NewChild("Moving Block", section.transform, new Vector2(0f, blockY));
            AddSprite(go.transform, squareSprite, blockColor, Vector2.zero, size, 1);
            AddBox(go, Vector2.zero, size);
            go.AddComponent<LaneDodgeBlock>().Init(shift + i * pattern.spacing, pattern.velocity, count * pattern.spacing, size);
        }

        // Spikes sit close behind the row: too close to stop in between and get stranded.
        if (index >= 1)
        {
            float y = blockY + (blockHeight + playerSize + spikeHeight) * 0.5f;
            float half = pattern.spikeWidth * 0.5f;
            if (Random.value < spikeChance) AddSpikes(section.transform, pattern.spikeX1 - half, pattern.spikeX1 + half, y);
            if (Random.value < spikeChance) AddSpikes(section.transform, pattern.spikeX2 - half, pattern.spikeX2 + half, y);
        }

        rowsLeftInGroup--;
        rowInGroup++;
        return section;
    }

    void StartGroup(float difficulty)
    {
        rowsLeftInGroup = Random.Range(minRowsPerGroup, maxRowsPerGroup + 1);
        rowInGroup = 0;
        direction = -direction; // each group runs against the last one
        pattern.velocity = direction * Mathf.Lerp(startRowSpeed, endRowSpeed, difficulty);
        pattern.blockWidth = Random.Range(minBlockWidth, maxBlockWidth);
        pattern.spacing = pattern.blockWidth + Mathf.Lerp(startWindow, endWindow, difficulty);
        pattern.shift = Random.value * pattern.spacing;

        // One spike spot in each half of the row.
        pattern.spikeWidth = Random.Range(2, 4) * spikeHeight;
        float furthest = Mathf.Max(0f, halfWidth - ExitRoom - pattern.spikeWidth * 0.5f);
        float nearest = Mathf.Min(furthest, pattern.spikeWidth * 0.5f);
        pattern.spikeX1 = -Random.Range(nearest, furthest);
        pattern.spikeX2 = Random.Range(nearest, furthest);
    }

    void AddSpikes(Transform parent, float left, float right, float y)
    {
        float width = right - left;
        if (width < 0.1f) return;
        GameObject go = NewChild("Spikes", parent, new Vector2((left + right) * 0.5f, y));
        go.AddComponent<LaneDodgeSpikes>();
        // Slightly smaller than it looks, so near misses count as misses.
        AddBox(go, Vector2.zero, new Vector2(Mathf.Max(0.05f, width - 0.15f), spikeHeight - 0.15f));

        int count = Mathf.Max(1, Mathf.RoundToInt(width / spikeHeight));
        float w = width / count;
        for (int i = 0; i < count; i++)
            AddSprite(go.transform, spikeSprite, spikeColor,
                new Vector2(-width * 0.5f + w * (i + 0.5f), 0f), new Vector2(w, spikeHeight), 2);
    }

    // ---------- Building helpers ----------

    static GameObject NewChild(string name, Transform parent, Vector2 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go;
    }

    Transform AddSprite(Transform parent, Sprite sprite, Color color, Vector2 position, Vector2 size, int order)
    {
        // The picture is a scaled child, so the physics object itself keeps a scale of 1.
        GameObject go = NewChild("Sprite", parent, position);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = spriteMaterial;
        sr.color = color;
        sr.sortingOrder = order;
        return go.transform;
    }

    void AddBox(GameObject go, Vector2 offset, Vector2 size)
    {
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.offset = offset;
        box.size = size;
        box.sharedMaterial = slippery;
    }

    static Sprite MakeSquareSprite()
    {
        Texture2D tex = new Texture2D(4, 4);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4);
    }

    // A solid block with a row of triangles on every side.
    static Sprite MakeSpikeSprite()
    {
        const int size = 96, spike = 18, teeth = 3;
        const int inner = size - spike * 2;
        Texture2D tex = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int outX = Mathf.Max(spike - x, x - (size - 1 - spike), 0);
                int outY = Mathf.Max(spike - y, y - (size - 1 - spike), 0);
                bool solid = false;
                if (outX == 0 && outY == 0) solid = true;
                else if (outX == 0 || outY == 0)
                {
                    float along = ((outX == 0 ? x : y) - spike) / (float)inner * teeth;
                    float height = 1f - Mathf.Abs(2f * Mathf.Repeat(along, 1f) - 1f);
                    solid = Mathf.Max(outX, outY) <= height * spike;
                }
                pixels[y * size + x] = solid ? Color.white : Color.clear;
            }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
    }

    // ---------- Text ----------

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = Mathf.Max(12, Screen.height / 22),
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        int distance = Mathf.FloorToInt(Distance);

        if (!IsGameOver)
        {
            string text = distance < 1 ? "Hold SPACE to charge, let go to launch" : distance + " m";
            GUI.Label(new Rect(0, Screen.height * 0.03f, Screen.width, Screen.height * 0.2f), text, style);
            return;
        }

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        style.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height),
            DeathText + "\n" + distance + " m\n\nPress SPACE to restart", style);
    }
}

// Added to the player at runtime. Turns holding Space into a launch.
public class LaneDodgePlayer : MonoBehaviour
{
    LaneDodgeGame game;
    Rigidbody2D rb;
    Transform body, aim;
    SliderJoint2D rideJoint;   // holds the player against a block's side, but lets them slide forward freely
    LaneDodgeBlock ridden;
    float chargeTime, pendingImpulse;

    public bool IsRiding { get { return ridden != null; } }
    public bool IsCharging { get; private set; }

    public void Init(LaneDodgeGame owner, Transform bodySprite, Transform aimSprite, Material trailMaterial)
    {
        game = owner;
        body = bodySprite;
        aim = aimSprite;
        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = game.launchDamping;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.time = 0.25f;
        trail.startWidth = game.playerSize * 0.8f;
        trail.endWidth = 0f;
        trail.startColor = new Color(game.playerColor.r, game.playerColor.g, game.playerColor.b, 0.5f);
        trail.endColor = new Color(game.playerColor.r, game.playerColor.g, game.playerColor.b, 0f);
        trail.sortingOrder = 3;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || game.IsGameOver) return;

        if (kb.spaceKey.wasPressedThisFrame) { IsCharging = true; chargeTime = 0f; }
        if (IsCharging)
        {
            if (kb.spaceKey.isPressed) chargeTime += Time.deltaTime;
            else
            {
                IsCharging = false;
                pendingImpulse = LaunchImpulse();
            }
        }
        ShowCharge();
    }

    // Longer hold = harder launch. Chained launches add up, but never beyond a full one.
    float LaunchImpulse()
    {
        float charge = Mathf.Clamp01(chargeTime / Mathf.Max(0.01f, game.fullChargeTime));
        float impulse = Mathf.Lerp(game.minLaunch, game.maxLaunch, Mathf.Pow(charge, game.chargeCurve));
        return Mathf.Clamp(impulse, 0f, game.maxLaunch - rb.linearVelocity.y * rb.mass);
    }

    // Squash the player and draw a line to where this launch would stop.
    void ShowCharge()
    {
        float charge = IsCharging ? Mathf.Clamp01(chargeTime / Mathf.Max(0.01f, game.fullChargeTime)) : 0f;
        body.localScale = new Vector3(1f + charge * 0.15f, 1f - charge * 0.35f, 1f) * game.playerSize;
        float reach = IsCharging ? (rb.linearVelocity.y + LaunchImpulse() / rb.mass) / Mathf.Max(0.01f, game.launchDamping) : 0f;
        aim.localScale = new Vector3(0.12f, reach, 1f);
        aim.localPosition = new Vector3(0f, reach * 0.5f, 0f);
    }

    void FixedUpdate()
    {
        if (game.IsGameOver) return;

        if (pendingImpulse > 0f)
        {
            rb.AddForce(Vector2.up * pendingImpulse, ForceMode2D.Impulse);
            pendingImpulse = 0f;
        }

        if (ridden != null && !IsBeside(ridden)) LetGo();
        // Only a block may move the player sideways, so launches always fly straight.
        if (ridden == null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    void OnCollisionEnter2D(Collision2D collision) { HandleCollision(collision); }
    void OnCollisionStay2D(Collision2D collision) { HandleCollision(collision); }

    void HandleCollision(Collision2D collision)
    {
        if (game.IsGameOver) return;
        if (collision.collider.TryGetComponent(out LaneDodgeSpikes _)) { game.GameOver("SPIKED!"); return; }

        float push = collision.GetContact(0).normal.x; // which way this contact pushes the player
        if (Mathf.Abs(push) < 0.7f) return;

        if (ridden != null)
        {
            // Pushed back towards a block that is still coming: nowhere left to go.
            float side = RideSide(ridden);
            if (push * side < 0f && ridden.Body.linearVelocity.x * side > 0f) Crush();
        }
        else if (collision.collider.TryGetComponent(out LaneDodgeBlock block)) Grab(block);
    }

    void Crush()
    {
        body.localScale = new Vector3(0.25f, 1.5f, 1f) * game.playerSize;
        aim.localScale = Vector3.zero;
        game.GameOver("CRUSHED!");
    }

    // +1 when the player is on the block's right side, -1 on its left.
    float RideSide(LaneDodgeBlock block)
    {
        return Mathf.Sign(rb.position.x - block.Body.position.x);
    }

    // True while part of the player is level with the block, rather than fully in front of or behind it.
    bool IsBeside(LaneDodgeBlock block)
    {
        float apart = Mathf.Abs(rb.position.y - block.Body.position.y);
        return apart < (block.Size.y + game.playerSize) * 0.5f + 0.03f;
    }

    void Grab(LaneDodgeBlock block)
    {
        ridden = block;
        rideJoint = gameObject.AddComponent<SliderJoint2D>();
        rideJoint.autoConfigureConnectedAnchor = false;
        rideJoint.autoConfigureAngle = false;
        rideJoint.enableCollision = false; // the joint keeps them apart; colliding too makes the corners snag
        rideJoint.connectedBody = block.Body;
        rideJoint.anchor = Vector2.zero;
        rideJoint.connectedAnchor = new Vector2(RideSide(block) * ((block.Size.x + game.playerSize) * 0.5f + 0.02f), 0f);
        rideJoint.angle = 90f; // slide along the vertical axis only
    }

    void LetGo()
    {
        rideJoint.enabled = false; // Destroy only happens at the end of the frame, and physics may step before then
        Destroy(rideJoint);
        rideJoint = null;
        ridden = null;
    }
}

// Added to each moving block at runtime: a kinematic body that runs one way for ever, looping round behind the walls.
// Its position depends only on the clock, so rows built at different times still move in step.
public class LaneDodgeBlock : MonoBehaviour
{
    public Rigidbody2D Body { get; private set; }
    public Vector2 Size { get; private set; }
    float startX, velocity, loopLength;

    public void Init(float firstX, float speedAndDirection, float loop, Vector2 size)
    {
        startX = firstX;
        velocity = speedAndDirection;
        loopLength = loop;
        Size = size;
        transform.position = new Vector3(XAt(Time.fixedTime), transform.position.y, 0f);
        Body = gameObject.AddComponent<Rigidbody2D>();
        Body.bodyType = RigidbodyType2D.Kinematic;
        Body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    public float XAt(float time)
    {
        return Mathf.Repeat(startX + velocity * time + loopLength * 0.5f, loopLength) - loopLength * 0.5f;
    }

    void FixedUpdate()
    {
        float x = Body.position.x;
        float now = XAt(Time.fixedTime);
        if (Mathf.Abs(now - x) > loopLength * 0.5f)
        {
            // Reached the end: jump to the other side. Moving the transform skips interpolation,
            // which would otherwise draw the block streaking across the screen.
            transform.position = new Vector3(now, transform.position.y, 0f);
            x = now;
        }
        // Steer with velocity rather than setting the position, so physics knows how hard to push.
        Body.linearVelocity = new Vector2((now - x) / Time.fixedDeltaTime + velocity, 0f);
    }
}

// Marks a collider as deadly.
public class LaneDodgeSpikes : MonoBehaviour { }
