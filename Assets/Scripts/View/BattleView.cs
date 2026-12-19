// Battle screen controller: builds both teams (the player's team from the arena run and the
// next ranked arena opponent), runs the round loop, lets the player pick a skill in the menu and
// click a monster as the target, then plays the results and hands the outcome to the lobby.
// All drawing is done by BattleHud and TurnOrderBar (uGUI, built at runtime).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class BattleView : MonoBehaviour
{
    public UnitSpriteAnimator[] playerUnits = new UnitSpriteAnimator[3];
    public UnitSpriteAnimator[] enemyUnits = new UnitSpriteAnimator[3];
    public SpriteRenderer background;
    public Sprite[] backgrounds = new Sprite[0];   // one is picked at random each battle (when no map)

    Battle battle;
    TurnManager turn;                // the turn loop's state machine for this battle
    readonly Dictionary<Monster, UnitSpriteAnimator> views = new Dictionary<Monster, UnitSpriteAnimator>();
    readonly Dictionary<Monster, Sprite> portraits = new Dictionary<Monster, Sprite>();
    readonly HashSet<Monster> rangedUnits = new HashSet<Monster>();   // attack from where they stand
    TurnOrderBar turnBar;
    BattleHud hud;

    SkillDef pickedSkill;
    Monster pickedTarget;
    List<Monster> targetChoices;     // not null while a skill icon is being dragged
    Monster hoverTarget;             // the valid target under the dragged icon
    List<Monster> shielded = new List<Monster>();   // back-row enemies a dragged weapon hit can't reach
    static readonly Color ShieldedTint = new Color(0.45f, 0.45f, 0.5f);
    readonly List<Recruit> enemyRecruits = new List<Recruit>();   // opponent's monsters, for the outcome
    ArenaMatch opponent;
    DungeonRun dungeon;                                  // set when this is a dungeon fight
    readonly List<Monster> partyMonsters = new List<Monster>();   // one per dungeon party member, null if fainted
    bool finished;
    BattleMap map;                                       // the built scenery, null when the picture is used

    void Start()
    {
        if (background != null && backgrounds != null && backgrounds.Length > 0)
            background.sprite = backgrounds[Random.Range(0, backgrounds.Length)];

        GameSession.EnsureStarted();
        var d = GameSession.Ready ? GameSession.Run.Dungeon : null;
        if (GameSession.Mode == GameSession.BattleMode.Dungeon && d != null && d.InFight)
            SetupFromDungeon(d);
        else if (GameSession.Ready) SetupFromRun();
        else
        {
            // no game data (Tools > Build Game Data and Lobby not run): the menu explains it
            GameSession.GoToMenu();
            return;
        }
        GameSession.Mode = GameSession.BattleMode.Arena;
        var saved = GameSession.Run.SavedBattle;
        if (saved != null && saved.dungeon == (dungeon != null)) battle.Restore(saved);   // the game was closed in this fight
        turn = new TurnManager(battle);
        UseScenery(dungeon != null);

        foreach (var kv in views)
        {
            var idle = kv.Value.clips.Find(c => c.name == "idle");
            portraits[kv.Key] = UnitArt.Portrait(idle != null && idle.frames.Length > 0 ? idle.frames[0] : null);
        }
        PlaceTeams();
        var shadow = ShadowSprite();
        foreach (var unit in views.Values) AddShadow(unit, shadow);

        turnBar = new GameObject("TurnOrderBar", typeof(RectTransform)).AddComponent<TurnOrderBar>();
        hud = new GameObject("BattleHud", typeof(RectTransform)).AddComponent<BattleHud>();
        hud.Init(views, portraits, battle.Teams[0]);
        hud.ShowSurrender(Surrender);
        GameAudio.PlayMusic("music_battle");
        StartCoroutine(Begin());
    }

    static string AiName(string id)
    {
        switch (id)
        {
            case BattleAIs.AggressiveId: return "Hung hăng";
            case BattleAIs.TacticalId: return "Chiến thuật";
            default: return "Ngẫu hứng";
        }
    }

    IEnumerator Begin()
    {
        yield return Summon();
        foreach (var kv in views)
            if (!kv.Key.Alive) { kv.Value.Play("death"); hud.SetHp(kv.Key, 0); }   // fell before the game was closed
        hud.RefreshStatus();
        if (opponent != null)
            hud.SetLog($"{Ranks.Name(GameSession.Run.RankPoints)}: {opponent.Name} · Lối đánh: {AiName(opponent.Ai)}");
        if (dungeon != null)
            hud.SetLog($"Hầm ngục tầng {dungeon.Current.Floor + 1}: {DungeonText.KindName(dungeon.Current.Kind)} · Lối đánh: {AiName(dungeon.Current.Ai)}");
        yield return Loop();
    }

    // ---------- Summoning: each monster rises out of a magic circle ----------

    IEnumerator Summon()
    {
        hud.SetLog("Triệu hồi!");
        var circle = SummonCircleSprite();
        var units = views.Values.ToList();                 // player team first, then the enemies
        foreach (var unit in units) SetAlpha(unit, 0f);
        foreach (var unit in units)
        {
            StartCoroutine(SummonOne(unit, circle, enemyUnits.Contains(unit)));
            yield return new WaitForSeconds(0.18f);
        }
        yield return new WaitForSeconds(1.1f);
    }

    IEnumerator SummonOne(UnitSpriteAnimator unit, Sprite circle, bool enemy)
    {
        GameAudio.Play("summon", 0.6f);
        var ring = new GameObject("SummonCircle").AddComponent<SpriteRenderer>();
        ring.transform.position = unit.transform.position;
        ring.sprite = circle;
        ring.sortingOrder = -450;                          // over the shadow, under every unit
        Color glow = enemy ? new Color(1f, 0.4f, 0.4f) : new Color(0.4f, 0.9f, 1f);
        ring.color = glow;

        Vector3 full = unit.transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            ring.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(t * 2.5f));
            float appear = Mathf.Clamp01((t - 0.3f) / 0.6f);
            SetAlpha(unit, appear);
            unit.transform.localScale = new Vector3(full.x, full.y * Mathf.Lerp(0.15f, 1f, EaseOutBack(appear)), full.z);
            yield return null;
        }
        SetAlpha(unit, 1f);
        unit.transform.localScale = full;

        for (float a = 1f; a > 0f; a -= Time.deltaTime / 0.5f)
        {
            ring.color = new Color(glow.r, glow.g, glow.b, a);
            yield return null;
        }
        Destroy(ring.gameObject);
    }

    // Fades a unit and its shadow, keeping their colours.
    static void SetAlpha(UnitSpriteAnimator unit, float alpha)
    {
        var body = unit.GetComponent<SpriteRenderer>();
        var c = body.color;
        body.color = new Color(c.r, c.g, c.b, alpha);
        var shadow = unit.transform.Find("Shadow");
        if (shadow != null) shadow.GetComponent<SpriteRenderer>().color = new Color(0f, 0f, 0f, 0.35f * alpha);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    // Pixel-art magic circle: two rings and eight rune dots, drawn white and tinted per team.
    static Sprite SummonCircleSprite()
    {
        const int w = 96, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        var pixels = new Color32[w * h];
        float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = (x - cx) / (cx + 0.5f), dy = (y - cy) / (cy + 0.5f);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 180f;
            bool outer = d > 0.88f && d <= 1f;
            bool inner = d > 0.5f && d <= 0.58f;
            bool rune = d > 0.66f && d <= 0.8f && Mathf.Repeat(angle, 45f) < 9f;
            byte a = outer || inner ? (byte)255 : rune ? (byte)200 : (d <= 0.88f ? (byte)40 : (byte)0);
            pixels[y * w + x] = new Color32(255, 255, 255, a);
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f / 3f);
    }

    // The player's team against the next ranked opponent (random, stronger at higher ranks). Each scene slot
    // takes the monster's animations; slots without a monster are hidden.
    readonly List<(OwnedMonster owned, Monster unit)> arenaTeam = new List<(OwnedMonster, Monster)>();

    void SetupFromRun()
    {
        var run = GameSession.Run;
        opponent = GameSession.CurrentMatch();

        var players = new List<Monster>();
        int slot = 0;
        foreach (var owned in run.Team)
        {
            var data = GameSession.Db.Find(owned.Id);
            if (data == null || slot >= playerUnits.Length) continue;
            var bound = Bind(playerUnits[slot++], data, owned.Level);
            players.Add(bound);
            arenaTeam.Add((owned, bound));
        }
        for (int i = slot; i < playerUnits.Length; i++) playerUnits[i].gameObject.SetActive(false);

        var enemies = new List<Monster>();
        slot = 0;
        foreach (var member in opponent.Team)
        {
            var data = GameSession.Db.Find(member.Id);
            if (data == null || slot >= enemyUnits.Length) continue;
            enemies.Add(Bind(enemyUnits[slot++], data, member.Level, null, opponent.StatPercent));
            enemyRecruits.Add(new Recruit { Id = member.Id, Level = member.Level });
        }
        for (int i = slot; i < enemyUnits.Length; i++) enemyUnits[i].gameObject.SetActive(false);

        battle = new Battle(players, enemies) { EnemyAI = BattleAIs.Create(opponent.Ai) };
    }

    // A dungeon fight: the party that is still standing (with the HP it has left and the relic
    // bonus) against the node's wild monsters, in front of the crystal-cave picture.
    void SetupFromDungeon(DungeonRun d)
    {
        dungeon = d;
        var bonus = d.TeamBonus();

        var players = new List<Monster>();
        int slot = 0;
        foreach (var member in d.Party)
        {
            var data = GameSession.Db.Find(member.Monster.Id);
            if (member.Fainted || data == null || slot >= playerUnits.Length) { partyMonsters.Add(null); continue; }
            var m = Bind(playerUnits[slot++], data, member.Monster.Level, bonus);
            partyMonsters.Add(m);
            players.Add(m);
        }
        for (int i = slot; i < playerUnits.Length; i++) playerUnits[i].gameObject.SetActive(false);

        var enemies = new List<Monster>();
        slot = 0;
        foreach (var e in d.Current.Enemies)
        {
            var data = GameSession.Db.Find(e.Id);
            if (data == null || slot >= enemyUnits.Length) continue;
            enemies.Add(Bind(enemyUnits[slot++], data, e.Level, null, e.StatPercent));
        }
        for (int i = slot; i < enemyUnits.Length; i++) enemyUnits[i].gameObject.SetActive(false);

        battle = new Battle(players, enemies) { EnemyAI = BattleAIs.Create(d.Current.Ai) };
        // Battle starts everyone at full HP; put back what the party has left.
        for (int i = 0; i < d.Party.Count; i++)
            if (partyMonsters[i] != null)
                partyMonsters[i].SetHpFraction(d.Party[i].Hp);
    }

    Monster Bind(UnitSpriteAnimator unit, MonsterData data, int level, StatBonus bonus = null, int statPercent = 100)
    {
        unit.gameObject.SetActive(true);
        unit.GetComponent<SpriteRenderer>().color = Color.white;   // true colours (old scenes tinted enemies red)
        unit.SetClips(data.clips);
        var monster = data.CreateMonster(level, bonus, statPercent);
        views[monster] = unit;
        if (MonsterAttackStyle.IsRanged(data.id)) rangedUnits.Add(monster);
        return monster;
    }

    // The fight's scenery: a built map from Resources/BattleMaps/<Arena|Dungeon> when there is one
    // (the picture is then hidden), else the old picture.
    void UseScenery(bool inDungeon)
    {
        var cam = Camera.main;
        if (cam != null) map = BattleMap.Spawn(inDungeon ? "Dungeon" : "Arena", cam.transform.position);
        if (map != null) { if (background != null) background.gameObject.SetActive(false); }
        else if (inDungeon) UseDungeonBackground();
    }

    // Where the monsters stand without a map, as the feet in 1920x1080 screen pixels: two in front
    // (towards the middle) one above the other, one behind, halfway between them. The feet stay on the
    // floor of the picture (arena sand y 690-905, dungeon grass y 650-870), never on the walls behind it.
    static readonly Vector2[] PlayerFeet = { new Vector2(640f, 0f), new Vector2(640f, 1f), new Vector2(380f, 0.5f) };
    const float ArenaTop = 705f, ArenaBottom = 895f, DungeonTop = 680f, DungeonBottom = 860f;

    void PlaceTeams()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var player = new Vector3[PlayerFeet.Length];
        var enemy = new Vector3[PlayerFeet.Length];
        for (int i = 0; i < PlayerFeet.Length; i++)
        {
            if (map != null && i < map.playerSlots.Length && i < map.enemySlots.Length
                && map.playerSlots[i] != null && map.enemySlots[i] != null)
            {
                player[i] = map.playerSlots[i].position;
                enemy[i] = map.enemySlots[i].position;
                continue;
            }
            bool inDungeon = dungeon != null;
            float top = inDungeon ? DungeonTop : ArenaTop, bottom = inDungeon ? DungeonBottom : ArenaBottom;
            float y = Mathf.Lerp(top, bottom, PlayerFeet[i].y);
            player[i] = ScreenPoint(PlayerFeet[i].x, y);
            enemy[i] = ScreenPoint(1920f - PlayerFeet[i].x, y);   // mirrored
        }
        // a little bigger the nearer (lower) it stands, from the farthest slot to the nearest
        float far = Mathf.Max(player.Max(p => p.y), enemy.Max(p => p.y));
        float near = Mathf.Min(player.Min(p => p.y), enemy.Min(p => p.y));
        for (int i = 0; i < PlayerFeet.Length; i++)
        {
            Place(playerUnits[i], player[i]);
            Place(enemyUnits[i], enemy[i]);
        }

        Vector3 ScreenPoint(float x, float y) =>
            cam.ViewportToWorldPoint(new Vector3(x / 1920f, 1f - y / 1080f, -cam.transform.position.z));

        void Place(UnitSpriteAnimator unit, Vector3 feet)
        {
            if (unit == null) return;
            unit.transform.position = new Vector3(feet.x, feet.y, unit.transform.position.z);
            // 3.4x far .. 3.7x near (the scene used 3x)
            float s = Mathf.Lerp(3.4f, 3.7f, Mathf.InverseLerp(far, near, feet.y));
            // round so one art pixel covers a whole number of screen pixels: no uneven, smeared pixels
            var sprite = unit.GetComponent<SpriteRenderer>().sprite;
            if (sprite != null)
            {
                float screenPerUnit = Screen.height / (2f * cam.orthographicSize);
                s = Mathf.Max(1f, Mathf.Round(s * screenPerUnit / sprite.pixelsPerUnit)) * sprite.pixelsPerUnit / screenPerUnit;
            }
            var old = unit.transform.localScale;
            unit.transform.localScale = new Vector3(Mathf.Sign(old.x) * s, s, old.z);
            // nearer (lower) units are drawn over farther ones: the order is the feet's 1080p screen y / 10,
            // which is also how map props are sorted
            float screenY = (1f - cam.WorldToViewportPoint(feet).y) * 1080f;
            unit.GetComponent<SpriteRenderer>().sortingOrder = Mathf.RoundToInt(screenY / 10f);
        }
    }

    static Sprite ShadowSprite()
    {
        const int w = 48, h = 12;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        var pixels = new Color32[w * h];
        float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = (x - cx) / (cx + 0.5f), dy = (y - cy) / (cy + 0.5f);
            pixels[y * w + x] = dx * dx + dy * dy <= 1f ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f / 3f);
    }

    // Dark ellipse under a unit's feet so it stands out from the sand. It is a child of the unit,
    // so it follows the unit when it dashes in to attack.
    static void AddShadow(UnitSpriteAnimator unit, Sprite shadow)
    {
        var go = new GameObject("Shadow");
        go.transform.SetParent(unit.transform, false);
        float parentScale = Mathf.Max(0.0001f, unit.transform.lossyScale.x);
        go.transform.localScale = Vector3.one / parentScale;   // undo the unit's x3 scale
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shadow;
        sr.color = new Color(0f, 0f, 0f, 0.35f);
        sr.sortingOrder = -500;                                // above the background, below every unit
    }

    TurnOrderBar.Entry MakeEntry(Monster m, int priority) => new TurnOrderBar.Entry
    {
        Key = m,
        Portrait = portraits[m],
        Enemy = m.Team == 1,
        Priority = priority,
    };

    // The screen side of the turn loop: TurnManager decides what happens; this asks the player for
    // each monster's skill and target, then plays the round's results.
    IEnumerator Loop()
    {
        while (turn.Phase != TurnPhase.Finished)
        {
            GameSession.SaveBattle(battle, dungeon != null);
            // While picking, nobody knows which skills will be used yet: preview by speed.
            turnBar.SetRound(battle.Round + 1);
            turnBar.Show(battle.SpeedOrder().Select(x => MakeEntry(x, 0)).ToList());

            while (turn.Phase == TurnPhase.Choosing)
            {
                var m = turn.CurrentActor;
                turnBar.SetCurrent(m);
                hud.SetActive(m);
                if (m.Has(StatusType.Stun))
                {
                    // stunned: it will lose this action anyway, so don't make the player pick one
                    hud.SetLog($"{m.Name} đang bị choáng, mất lượt này");
                    turn.Choose(Monster.Rest);
                    yield return new WaitForSeconds(0.8f);
                    continue;
                }
                if (!m.Skills.Any(m.CanUse))
                {
                    // can pay for none of its skills: it guards, which brings energy back faster
                    hud.SetLog($"{m.Name} không đủ năng lượng: {Monster.Rest.Name}");
                    turn.Choose(Monster.Rest);
                    yield return new WaitForSeconds(0.8f);
                    continue;
                }
                // Drag a skill icon onto one of its valid targets (for area and self skills any
                // monster they reach will do). Letting go elsewhere just drops it.
                pickedSkill = null; pickedTarget = null;
                hud.ShowSkills(m,
                    skill =>
                    {
                        targetChoices = battle.ValidTargets(m, skill);
                        // the front row covers the back: dim who it protects, so the rule shows
                        shielded = !Battle.ReachesBackRow(m, skill)
                            ? battle.Alive(1 - m.Team).Where(x => x.BackRow && !targetChoices.Contains(x)).ToList()
                            : new List<Monster>();
                        foreach (var x in shielded) views[x].GetComponent<SpriteRenderer>().color = ShieldedTint;
                        hud.ShowTargets(targetChoices, shielded);
                    },
                    skill =>
                    {
                        if (hoverTarget != null)
                        {
                            pickedTarget = hoverTarget;
                            pickedSkill = skill;
                        }
                        else if (TargetAt(PointerWorld(), shielded) != null)
                            hud.SetLog("Quái cận chiến không với tới hàng sau khi hàng trước còn quái đứng. Dùng chiêu đánh xa, quái đánh xa, hoặc hạ hàng trước trước.");
                        foreach (var x in shielded) views[x].GetComponent<SpriteRenderer>().color = Color.white;
                        shielded.Clear();
                        targetChoices = null;
                        hoverTarget = null;
                        hud.ClearTargets();
                    });
                yield return new WaitUntil(() => pickedSkill != null);
                turn.Choose(pickedSkill, pickedSkill.NeedsTarget ? pickedTarget : null);
            }
            hud.HideCommands();
            hud.SetActive(null);

            List<ActionResult> results;
            try { results = turn.Resolve(); }
            catch (InvalidActionException e)
            {
                // never happens with the menu's own choices; if it does, pick the round again instead of freezing
                Debug.LogWarning($"[BattleView] Round refused: {e.Message}");
                hud.SetLog("Lượt không hợp lệ, chọn lại.");
                continue;
            }
            // The real order, computed once by the turn manager and shared by the bar and the results.
            turnBar.Show(turn.Order.Select(a => MakeEntry(a.Actor, a.Skill.Priority)).ToList());
            foreach (var r in results) yield return Play(r);
            yield return PlayTicks(battle.StatusTicks);
            hud.SetActive(null);
            hud.SetLog("");
            hud.RefreshStatus();   // taunts and stat stages after the round
        }

        if (battle.TimedOut)
        {
            hud.SetLog($"Hết {Battle.MaxRounds} lượt: bên còn nhiều máu hơn thắng.");
            yield return new WaitForSeconds(1.5f);
        }
        ShowEnd(turn.Winner == 0);
    }

    // Giving up mid-fight: stop the round where it is and end the battle as a loss.
    void Surrender()
    {
        if (ended) return;
        StopAllCoroutines();
        targetChoices = null;
        if (turn.Phase != TurnPhase.Finished) turn.Surrender();
        ShowEnd(turn.Winner == 0);
    }

    bool ended;

    void ShowEnd(bool won)
    {
        if (ended) return;
        ended = true;
        turnBar.SetCurrent(null);
        GameAudio.Play(won ? "victory" : "defeat");
        if (dungeon != null)
            hud.ShowResult(won, won ? "Về bản đồ" : "Kết thúc", () => FinishDungeon(won));
        else if (opponent != null)
            hud.ShowResult(won, "Về sảnh", () => Finish(won));
        else
            hud.ShowResult(won, "Chơi lại", () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
    }

    // Records the outcome once (EXP, floor, recruits) and returns to the lobby, which shows it.
    void Finish(bool won)
    {
        if (finished) return;
        finished = true;
        GameSession.LastOutcome = GameSession.Run.FinishRanked(won, battle.Alive(0).Count);
        GameSession.Run.MarkFallen(arenaTeam.Where(p => !p.unit.Alive).Select(p => p.owned));   // hard mode only
        GameSession.Save();
        GameSession.GoToLobby();
    }

    // Hands the party's HP back to the dungeon run, saves, and returns to the dungeon map.
    void FinishDungeon(bool won)
    {
        if (finished) return;
        finished = true;
        var hp = partyMonsters.Select(m => m == null ? 0.0 : m.HpFraction).ToList();
        GameSession.LastDungeonFight = dungeon.FinishFight(won, hp);
        GameSession.Run.KeepBattle(null);
        GameSession.Save();
        GameSession.GoToDungeon();
    }

    // While a skill icon is dragged: the valid target under the pointer is highlighted (the drop
    // in the HUD then uses it).
    void Update()
    {
        if (targetChoices == null) return;
        hoverTarget = TargetAt(PointerWorld(), targetChoices);
        hud.SetHovered(hoverTarget);
    }

    static Vector3 PointerWorld()
    {
        var mouse = Mouse.current;
        var cam = Camera.main;
        if (mouse == null || cam == null) return new Vector3(float.MaxValue, float.MaxValue, 0f);
        Vector2 p = mouse.position.ReadValue();
        return cam.ScreenToWorldPoint(new Vector3(p.x, p.y, -cam.transform.position.z));
    }

    // Swaps the arena picture for Resources/Castle/dungeon_battle_bg and scales it to cover the
    // whole camera view (the arena picture keeps its own scene setup).
    void UseDungeonBackground()
    {
        var cam = Camera.main;
        var tex = Resources.Load<Texture2D>("Castle/dungeon_battle_bg");
        if (background == null || cam == null || tex == null) return;

        tex.filterMode = FilterMode.Point;
        // the picture is 1920 x 1080: one texture pixel = one screen pixel at 1080p (nothing resampled)
        float PixelsPerUnit = tex.height / (cam.orthographicSize * 2f);
        background.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        background.color = Color.white;

        float viewH = cam.orthographicSize * 2f, viewW = viewH * cam.aspect;
        float scale = Mathf.Max(viewW / (tex.width / PixelsPerUnit), viewH / (tex.height / PixelsPerUnit));
        var t = background.transform;
        t.position = new Vector3(cam.transform.position.x, cam.transform.position.y, t.position.z);
        t.localScale = new Vector3(scale, scale, 1f);
    }

    // The monster of `choices` whose body contains the point; the front-most one if several overlap.
    Monster TargetAt(Vector3 world, List<Monster> choices)
    {
        Monster best = null;
        float bestY = float.MaxValue;
        foreach (var m in choices)
        {
            Vector3 feet = views[m].transform.position;
            bool inside = Mathf.Abs(world.x - feet.x) < 1.2f && world.y > feet.y - 0.3f && world.y < feet.y + 3.4f;
            if (inside && feet.y < bestY)
            {
                best = m;
                bestY = feet.y;
            }
        }
        return best;
    }

    IEnumerator Play(ActionResult r)
    {
        var actor = views[r.Actor];
        var sr = actor.GetComponent<SpriteRenderer>();
        Vector3 home = actor.transform.position;
        int homeOrder = sr.sortingOrder;

        hud.SetActive(r.Actor);
        turnBar.SetCurrent(r.Actor);
        if (r.Stunned)
        {
            hud.SetLog($"{r.Actor.Name} bị choáng, mất lượt");
            hud.ShowPopup(r.Actor, BattleHud.StatusName(StatusType.Stun), UiKit.HpMid);
            yield return new WaitForSeconds(0.7f);
            yield break;
        }
        hud.SetLog($"{r.Actor.Name} dùng {r.Skill.Name}");
        if (r.Skill.Kind == SkillKind.Guard)
        {
            hud.ShowPopup(r.Actor, "Phòng thủ", UiKit.Accent);
            GameAudio.Play("guard");
        }
        if (r.Skill.Kind == SkillKind.Taunt)
        {
            hud.ShowPopup(r.Actor, "Khiêu khích", UiKit.Gold);
            GameAudio.Play("taunt");
        }

        // Melee single-target attacks step up to the target first; ranged attackers stay put.
        bool melee = r.Skill.Kind == SkillKind.Damage && r.Skill.Target == TargetType.OneEnemy && !r.Skill.Magic && r.Hits.Count > 0
                     && !rangedUnits.Contains(r.Actor);
        if (melee)
        {
            Vector3 tp = views[r.Hits[0].Target].transform.position;
            sr.sortingOrder = 1000;
            yield return MoveTo(actor.transform, tp + Vector3.right * (home.x < tp.x ? -2.2f : 2.2f));
        }

        // Not every unit has every clip (e.g. no "cast"): fall back to "attack".
        string clip = actor.Duration(r.Skill.Anim) > 0f ? r.Skill.Anim : "attack";
        actor.speed = rangedUnits.Contains(r.Actor) ? RangedAnimSpeed : 1f;   // ranged attacks play quicker
        actor.Play(clip);
        float d = actor.Duration(clip) / actor.speed;
        yield return new WaitForSeconds(d * 0.6f);   // roughly when the blow lands

        // One sound per action (not per target), plus a faint sound if someone goes down.
        if (r.Hits.Count > 0)
        {
            var first = r.Hits[0];
            GameAudio.Play(first.IsStat ? (r.Skill.Stages >= 0 ? "buff" : "debuff") : first.Heal ? "heal" : "hit");
            if (r.Hits.Any(h => h.Fainted)) GameAudio.Play("faint");
        }

        foreach (var h in r.Hits)
        {
            if (h.IsStat)
            {
                string change = h.Stages == 0 ? " không đổi" : h.Stages.ToString("+#;-#");
                hud.ShowPopup(h.Target, BattleHud.StatName(h.Stat) + change, h.Stages >= 0 ? UiKit.Accent : UiKit.HpMid);
                continue;
            }
            hud.SetHp(h.Target, h.HpAfter);
            string matchup = h.Factor > 1.0 ? " KHẮC!" : h.Factor < 1.0 ? " KHÁNG" : "";
            hud.ShowPopup(h.Target, (h.Heal ? "+" : "-") + h.Amount + matchup, h.Factor > 1.0 ? UiKit.Gold : h.Heal ? UiKit.HpHigh : UiKit.HpLow);
            if (!h.Heal) { views[h.Target].Play(h.Fainted ? "death" : "hit"); StartCoroutine(Flash(views[h.Target])); }
            if (h.Fainted) turnBar.SetDead(h.Target);
        }
        yield return new WaitForSeconds(d * 0.4f + 0.3f);
        actor.speed = 1f;
        hud.RefreshStatus();   // states the skill just left on its targets

        if (melee)
        {
            yield return MoveTo(actor.transform, home);
            sr.sortingOrder = homeOrder;
        }
    }

    // End of round: Burn and Poison hurt, Regen heals (all at once, one beat).
    IEnumerator PlayTicks(List<Hit> ticks)
    {
        if (ticks.Count == 0) yield break;
        foreach (var h in ticks)
        {
            hud.SetHp(h.Target, h.HpAfter);
            hud.ShowPopup(h.Target, $"{BattleHud.StatusName(h.Status)} {(h.Heal ? "+" : "-")}{h.Amount}", h.Heal ? UiKit.HpHigh : UiKit.HpLow);
            if (!h.Heal) { views[h.Target].Play(h.Fainted ? "death" : "hit"); StartCoroutine(Flash(views[h.Target])); }
            if (h.Fainted) { turnBar.SetDead(h.Target); GameAudio.Play("faint"); }
        }
        GameAudio.Play(ticks.Any(h => !h.Heal) ? "hit" : "heal");
        yield return new WaitForSeconds(0.9f);
    }

    // Melee run-up and return: quick (MoveSpeed world units a second), the blow itself keeps its pace.
    const float MoveSpeed = 50f;
    const float RangedAnimSpeed = 2f;   // attack/cast animation of ranged attackers, x2

    // Hit flash: a white silhouette of the unit (child "Flash", shader SoulPact/SpriteFlash) drawn over
    // it, fading out in FlashTime. It follows the unit's current frame while it fades.
    const float FlashTime = 0.18f;
    static Material flashMaterial;

    static IEnumerator Flash(UnitSpriteAnimator unit)
    {
        if (flashMaterial == null)
        {
            var shader = Shader.Find("SoulPact/SpriteFlash");
            if (shader == null) yield break;   // shader missing from the build: no flash, nothing breaks
            flashMaterial = new Material(shader);
        }
        var body = unit.GetComponent<SpriteRenderer>();
        var existing = unit.transform.Find("Flash");
        var fx = existing != null ? existing.GetComponent<SpriteRenderer>() : NewFlash(unit.transform);
        fx.enabled = true;
        for (float a = 1f; a > 0f; a -= Time.deltaTime / FlashTime)
        {
            fx.sprite = body.sprite;
            fx.flipX = body.flipX;
            fx.sortingLayerID = body.sortingLayerID;
            fx.sortingOrder = body.sortingOrder + 1;
            fx.color = new Color(1f, 1f, 1f, a * body.color.a);
            yield return null;
        }
        fx.enabled = false;
    }

    static SpriteRenderer NewFlash(Transform unit)
    {
        var fx = new GameObject("Flash").AddComponent<SpriteRenderer>();
        fx.transform.SetParent(unit, false);
        fx.sharedMaterial = flashMaterial;
        return fx;
    }

    static IEnumerator MoveTo(Transform t, Vector3 to)
    {
        while ((t.position - to).sqrMagnitude > 0.0001f)
        {
            t.position = Vector3.MoveTowards(t.position, to, MoveSpeed * Time.deltaTime);
            yield return null;
        }
    }
}
