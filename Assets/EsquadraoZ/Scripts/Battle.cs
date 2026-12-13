// =====================================================================
//  ESQUADRÃO Z - batalha 3D (corrida com portais, zumbis e chefão)
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EsquadraoZ
{
    public class Battle : MonoBehaviour
    {
        public static Battle I;
        public static void Begin()
        {
            if (I == null) I = new GameObject("Batalha").AddComponent<Battle>();
            I.StartLevel();
        }

        class Zom { public Transform tr; public float x, z, hp, max, r, spd, drift; public int dmg; public bool big, dead; }
        class Gate { public Transform tr; public float z; public string[] op = new string[2]; public int[] v = new int[2]; public int[] hits = new int[2]; public TextMesh[] tm = new TextMesh[2]; public Renderer[] rd = new Renderer[2]; public bool used; }
        class Barrel { public Transform tr; public TextMesh tm; public float x, z, hp; public bool troop, dead; }
        class Bullet { public Transform tr; public float x, z, dmg; public bool dead; }
        class Boss { public Transform tr; public float x, z, hp, max, atk, tt; }
        class Floater { public TextMesh tm; public float life; }

        const float SPAWN_Z = 22f, ROAD = 4f, PX = 42.5f, SOLDIER_Y = .25f;
        static readonly Vector2[] FORM = MakeForm();
        static Vector2[] MakeForm()
        {
            var f = new Vector2[60];
            for (int i = 0; i < 60; i++) { float r = 6.2f * Mathf.Sqrt(i) / PX, a = i * 2.39996f; f[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .75f); }
            return f;
        }
        static float ClusterR(int n) => (6.2f * Mathf.Sqrt(Mathf.Clamp(n, 1, 60)) + 7f) / PX;

        Transform root; Camera cam; Vector3 camBase;
        RectTransform hud, nPill, bossBar, bossFill, progFill; Text faseTxt, coinTxt, nTxt, bossTxt;
        bool running, over, paused;
        int L, n, kills, coinsE, reward, gemsR, foodR, ironR; bool win, doubled;
        float t, dur, speed, fireT, rateBoost, shake, x, targetX, dist, lastHitSnd;
        float dragStartX, dragTX; bool dragging;
        List<(float t, string type)> events; int ei;
        readonly List<Zom> zs = new List<Zom>(); readonly List<Gate> gates = new List<Gate>(); readonly List<Barrel> barrels = new List<Barrel>();
        readonly List<Bullet> bullets = new List<Bullet>(); readonly List<Floater> floats = new List<Floater>();
        readonly List<Transform> soldiers = new List<Transform>(), bulletPool = new List<Transform>(), stripes = new List<Transform>();
        Boss boss;

        BaseWorld W => BaseWorld.I;

        // ---------------------------------------------------------------
        void StartLevel()
        {
            Cleanup();
            MainUI.I.EnterBattle();
            L = G.S.level; running = true; over = false; paused = false; doubled = false;
            t = 0; speed = (150 + L * 6) / PX; n = G.StartN; x = targetX = 0; fireT = 0; rateBoost = 0; kills = 0; coinsE = 0; dist = 0; shake = 0;
            events = GenEvents(L); ei = 0; dur = events[events.Count - 1].t + 2;

            root = new GameObject("MundoBatalha").transform; root.position = new Vector3(1000, 0, 0);
            W.P(PrimitiveType.Cube, root, new Vector3(0, -.1f, 25), new Vector3(8.6f, .2f, 70), "#55595e");
            W.P(PrimitiveType.Cube, root, new Vector3(-14, -.15f, 25), new Vector3(20, .2f, 70), "#3b6a34");
            W.P(PrimitiveType.Cube, root, new Vector3(14, -.15f, 25), new Vector3(20, .2f, 70), "#3b6a34");
            W.P(PrimitiveType.Cube, root, new Vector3(-4.4f, .05f, 25), new Vector3(.15f, .1f, 70), "#e5e7eb");
            W.P(PrimitiveType.Cube, root, new Vector3(4.4f, .05f, 25), new Vector3(.15f, .1f, 70), "#e5e7eb");
            for (int i = 0; i < 12; i++) stripes.Add(W.P(PrimitiveType.Cube, root, new Vector3(0, .02f, i * 5f), new Vector3(.12f, .02f, 2.2f), "#d1d5db").transform);
            for (int i = 0; i < 12; i++)
            {
                var tr = W.P(PrimitiveType.Sphere, root, new Vector3(i % 2 == 0 ? -6.5f : 6.5f, .8f, i * 5f), new Vector3(1.6f, 1.6f, 1.6f), "#2f5a2a").transform;
                stripes.Add(tr);
            }
            for (int i = 0; i < 40; i++)
            {
                var s = W.P(PrimitiveType.Capsule, root, Vector3.zero, new Vector3(.24f, .22f, .24f), "#2563eb").transform;
                W.P(PrimitiveType.Sphere, s, new Vector3(0, .9f, 0), new Vector3(1.1f, .5f, 1.1f), "#1e3a8a");
                s.gameObject.SetActive(false); soldiers.Add(s);
            }

            cam = Camera.main;
            cam.orthographic = false; cam.fieldOfView = 55; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = G.Hex("#8cc4ef");
            camBase = root.position + new Vector3(0, 7.5f, -7f);
            cam.transform.position = camBase; cam.transform.rotation = Quaternion.Euler(40, 0, 0);
            BuildHud();
        }

        List<(float, string)> GenEvents(int lv)
        {
            var ev = new List<(float, string)> { (1.2f, "gate") };
            float dur = 36 + lv * 3, tt = 3.6f; string last = "gate";
            while (tt < dur)
            {
                float r = G.Rnd(0, 1); string type;
                if (r < .38f && last != "gate") type = "gate"; else if (r < .86f) type = "wave"; else type = "barrel";
                ev.Add((tt, type)); last = type;
                tt += (type == "wave" ? 2.5f : 2f) + G.Rnd(0, .6f);
            }
            return ev;
        }

        // ---------------------------------------------------------------
        TextMesh MakeText(Transform p, Vector3 lp, string s, int fs, float cs, Color c)
        {
            var go = new GameObject("texto"); go.transform.SetParent(p, false); go.transform.localPosition = lp;
            var tm = go.AddComponent<TextMesh>();
            tm.font = U.Font; tm.fontSize = fs; tm.characterSize = cs; tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.fontStyle = FontStyle.Bold; tm.color = c; tm.text = s;
            go.GetComponent<MeshRenderer>().sharedMaterial = U.Font.material;
            return tm;
        }
        void FloatText(Vector3 local, string s, Color c)
        {
            var tm = MakeText(root, local, s, 80, .045f, c); floats.Add(new Floater { tm = tm, life = 1.1f });
        }

        (string, int) Good() { float r = G.Rnd(0, 1); if (r < .68f) return ("+", G.RndI(4, 8) + L * 2); if (r < .95f) return ("x", 2); return ("x", 3); }
        (string, int) Bad() { return G.Rnd(0, 1) < .7f ? ("+", -(G.RndI(3, 7) + L * 2)) : ("/", 2); }
        static bool IsGood(string op, int v) => op == "x" || (op == "+" && v >= 0);
        static string Label(string op, int v) => op == "+" ? (v >= 0 ? "+" + v : "-" + (-v)) : (op == "x" ? "x" + v : "÷" + v);

        void Spawn(string type)
        {
            if (type == "gate")
            {
                var a = Good(); (string, int) b;
                if (G.Rnd(0, 1) < .75f) b = Bad(); else { do { b = Good(); } while (b.Item1 == a.Item1 && b.Item2 == a.Item2); }
                if (G.Rnd(0, 1) < .5f) { var tmp = a; a = b; b = tmp; }
                var g = new Gate { z = SPAWN_Z };
                g.tr = new GameObject("portal").transform; g.tr.SetParent(root, false);
                g.op[0] = a.Item1; g.v[0] = a.Item2; g.op[1] = b.Item1; g.v[1] = b.Item2;
                for (int s = 0; s < 2; s++)
                {
                    float gx = s == 0 ? -2.05f : 2.05f;
                    var cube = W.P(PrimitiveType.Cube, g.tr, new Vector3(gx, .75f, 0), new Vector3(3.9f, 1.4f, .15f), "#3b82f6");
                    g.rd[s] = cube.GetComponent<Renderer>();
                    g.tm[s] = MakeText(g.tr, new Vector3(gx, .78f, -.12f), "", 100, .06f, Color.white);
                }
                GateVisual(g); g.tr.localPosition = new Vector3(0, 0, g.z);
                gates.Add(g);
            }
            else if (type == "wave")
            {
                int cnt = 5 + L * 2 + G.RndI(0, 4), hp = Mathf.Max(1, Mathf.RoundToInt((2 + L * 1.3f) * Live.C.enemyMult)), cols = Mathf.Min(6, cnt);
                for (int i = 0; i < cnt; i++)
                {
                    int col = i % cols, row = i / cols; bool big = L >= 2 && G.Rnd(0, 1) < .1f;
                    float zx = -ROAD + .7f + (2 * ROAD - 1.4f) * (cols == 1 ? .5f : col / (float)(cols - 1)) + G.Rnd(-.25f, .25f);
                    var z = new Zom { x = zx, z = SPAWN_Z + row * .8f + G.Rnd(0, .3f), hp = big ? hp * 4 : hp, r = big ? .45f : .28f, dmg = big ? 4 : 1, spd = G.Rnd(.47f, 1.06f), drift = G.Rnd(.6f, 1.06f), big = big };
                    z.max = z.hp;
                    float sc = big ? .8f : .5f;
                    z.tr = W.P(PrimitiveType.Capsule, root, new Vector3(z.x, sc, z.z), new Vector3(sc, sc * .9f, sc), big ? "#3f7a3a" : "#5fa35a").transform;
                    W.P(PrimitiveType.Sphere, z.tr, new Vector3(-.2f, .55f, -.42f), new Vector3(.18f, .18f, .1f), "#ef4444");
                    W.P(PrimitiveType.Sphere, z.tr, new Vector3(.2f, .55f, -.42f), new Vector3(.18f, .18f, .1f), "#ef4444");
                    zs.Add(z);
                }
            }
            else
            {
                var br = new Barrel { x = G.Rnd(-ROAD + .9f, ROAD - .9f), z = SPAWN_Z, hp = 14 + L * 9, troop = G.Rnd(0, 1) < .5f };
                br.tr = W.P(PrimitiveType.Cylinder, root, new Vector3(br.x, .5f, br.z), new Vector3(.8f, .5f, .8f), "#92400e").transform;
                br.tm = MakeText(root, Vector3.zero, "", 80, .05f, Color.white);
                barrels.Add(br);
            }
        }
        void GateVisual(Gate g)
        {
            for (int s = 0; s < 2; s++)
            {
                bool good = IsGood(g.op[s], g.v[s]);
                g.rd[s].sharedMaterial = W.M(G.Hex(good ? "#3b82f6" : "#ef4444"));
                g.tm[s].text = Label(g.op[s], g.v[s]);
            }
        }
        void SpawnBoss()
        {
            float hp = Mathf.Round((100 * Mathf.Pow(L, 1.35f) + 60) * Live.C.enemyMult);
            boss = new Boss { x = 0, z = SPAWN_Z, hp = hp, max = hp, atk = 1.4f };
            boss.tr = W.P(PrimitiveType.Capsule, root, new Vector3(0, 1.8f, boss.z), new Vector3(2f, 1.8f, 2f), "#7c3aed").transform;
            W.P(PrimitiveType.Sphere, boss.tr, new Vector3(-.2f, .5f, -.45f), new Vector3(.2f, .2f, .1f), "#fde047");
            W.P(PrimitiveType.Sphere, boss.tr, new Vector3(.2f, .5f, -.45f), new Vector3(.2f, .2f, .1f), "#fde047");
            W.P(PrimitiveType.Cube, boss.tr, new Vector3(-.35f, .95f, 0), new Vector3(.15f, .4f, .15f), "#4c1d95", 0, 25);
            W.P(PrimitiveType.Cube, boss.tr, new Vector3(.35f, .95f, 0), new Vector3(.15f, .4f, .15f), "#4c1d95", 0, -25);
            FloatText(new Vector3(0, 3, 8), "CHEFÃO!", G.Hex("#f87171"));
            Sfx.Play(110, .6f);
        }

        Transform GetBullet()
        {
            foreach (var b in bulletPool) if (!b.gameObject.activeSelf) { b.gameObject.SetActive(true); return b; }
            var nb = W.P(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(.14f, .14f, .3f), "#fde047").transform;
            bulletPool.Add(nb); return nb;
        }
        void Fire()
        {
            int k = Mathf.Min(n, 15); float dmg = (float)G.BaseDmg * Mathf.Max(1, n / 15f);
            for (int i = 0; i < k; i++)
            {
                var b = new Bullet { x = x + FORM[i].x + G.Rnd(-.03f, .03f), z = FORM[i].y + .2f, dmg = dmg, tr = GetBullet() };
                bullets.Add(b);
            }
        }
        void ApplyGate(Gate g, int s)
        {
            int before = n; string op = g.op[s]; int v = g.v[s];
            if (op == "+") n += v; else if (op == "x") n *= v; else n = Mathf.CeilToInt(n / (float)v);
            n = Mathf.Min(n, 250 + L * 50);
            int diff = n - before;
            FloatText(new Vector3(x, 1.6f, .6f), (diff >= 0 ? "+" : "") + diff, diff >= 0 ? G.Hex("#60a5fa") : G.Hex("#f87171"));
            Sfx.Play(diff >= 0 ? 700 : 200, .15f);
        }

        // ---------------------------------------------------------------
        void Update()
        {
            if (!running || paused) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!over) HandleInput(dt);
            Step(dt);
            Render(dt);
            UpdateHud();
        }

        void HandleInput(float dt)
        {
            if (MainUI.I.ModalOpen) { dragging = false; return; }
            if (Input.GetMouseButtonDown(0)) { dragging = true; dragStartX = Input.mousePosition.x; dragTX = targetX; }
            if (Input.GetMouseButtonUp(0)) dragging = false;
            if (dragging && Input.GetMouseButton(0)) targetX = dragTX + (Input.mousePosition.x - dragStartX) / Mathf.Max(1, Screen.width) * 2 * ROAD * 1.3f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) targetX -= 8 * dt;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) targetX += 8 * dt;
        }

        void Step(float dt)
        {
            t += dt;
            float cr = ClusterR(n);
            targetX = Mathf.Clamp(targetX, -ROAD + cr, ROAD - cr);
            x += (targetX - x) * Mathf.Min(1, dt * 12);
            float move = speed * dt; dist += move;
            if (shake > 0) shake -= dt;

            while (ei < events.Count && events[ei].t <= t) { Spawn(events[ei].type); ei++; }
            if (boss == null && ei >= events.Count && t > dur && zs.Count == 0 && barrels.Count == 0) SpawnBoss();

            if (rateBoost > 0) rateBoost -= dt;
            fireT -= dt;
            if (fireT <= 0 && n > 0 && !over) { fireT = (float)G.FireInterval * (rateBoost > 0 ? .5f : 1f); Fire(); }
            foreach (var b in bullets) b.z += 15 * dt;

            // portais
            for (int gi = gates.Count - 1; gi >= 0; gi--)
            {
                var g = gates[gi]; g.z -= move;
                if (!g.used)
                {
                    foreach (var b in bullets)
                    {
                        if (b.dead || b.z < g.z - .55f || b.z > g.z + .55f) continue;
                        int s = b.x < 0 ? 0 : 1; b.dead = true;
                        if (g.op[s] == "+") { g.hits[s]++; if (g.hits[s] % 3 == 0) { g.v[s]++; GateVisual(g); } }
                    }
                    if (g.z <= 0) { g.used = true; ApplyGate(g, x < 0 ? 0 : 1); foreach (var r in g.rd) r.sharedMaterial = W.M(new Color(.5f, .5f, .5f)); }
                }
                if (g.z < -4) { Destroy(g.tr.gameObject); gates.RemoveAt(gi); }
            }

            // zumbis
            foreach (var z in zs)
            {
                z.z -= move + z.spd * dt;
                if (z.z < 10) { float d = x - z.x; z.x += Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), z.drift * dt); }
                foreach (var b in bullets)
                {
                    if (b.dead) continue;
                    float dx = b.x - z.x, dz = b.z - z.z;
                    if (dx * dx + dz * dz < (z.r + .08f) * (z.r + .08f))
                    {
                        b.dead = true; z.hp -= b.dmg;
                        if (z.hp <= 0)
                        {
                            z.dead = true; kills++; coinsE += z.big ? 3 : 1;
                            if (t - lastHitSnd > .06f) { lastHitSnd = t; Sfx.Play(G.Rnd(300, 380), .05f); }
                            break;
                        }
                    }
                }
                if (!z.dead)
                {
                    float dx = z.x - x, dz = z.z;
                    if (Mathf.Sqrt(dx * dx + dz * dz) < cr + z.r - .1f)
                    {
                        z.dead = true; n -= z.dmg; shake = .15f;
                        FloatText(new Vector3(x, 1.4f, .5f), "-" + z.dmg, G.Hex("#f87171")); Sfx.Bad();
                    }
                }
                if (z.z < -3) z.dead = true;
            }
            for (int i = zs.Count - 1; i >= 0; i--) if (zs[i].dead) { Destroy(zs[i].tr.gameObject); zs.RemoveAt(i); }

            // barris
            foreach (var br in barrels)
            {
                br.z -= move;
                foreach (var b in bullets)
                {
                    if (b.dead) continue;
                    if (Mathf.Abs(b.x - br.x) < .47f && Mathf.Abs(b.z - br.z) < .52f)
                    {
                        b.dead = true; br.hp -= b.dmg;
                        if (br.hp <= 0)
                        {
                            br.dead = true; Sfx.Play(500, .2f);
                            if (br.troop) { int add = 5 + L * 2; n += add; FloatText(new Vector3(br.x, 1.5f, br.z), "+" + add + " soldados", G.Hex("#60a5fa")); }
                            else { rateBoost = 6; FloatText(new Vector3(br.x, 1.5f, br.z), "TIRO RÁPIDO!", G.Hex("#fbbf24")); }
                            break;
                        }
                    }
                }
                if (!br.dead && Mathf.Abs(br.x - x) < cr + .38f && Mathf.Abs(br.z) < cr + .38f)
                {
                    br.dead = true; n -= 5; shake = .2f; FloatText(new Vector3(x, 1.4f, .5f), "-5", G.Hex("#f87171")); Sfx.Bad();
                }
                if (br.z < -3) br.dead = true;
            }
            for (int i = barrels.Count - 1; i >= 0; i--) if (barrels[i].dead) { Destroy(barrels[i].tr.gameObject); Destroy(barrels[i].tm.gameObject); barrels.RemoveAt(i); }

            // chefão
            if (boss != null && boss.hp > 0)
            {
                boss.tt += dt;
                if (boss.z > 5.2f) boss.z -= 1.18f * dt;
                else
                {
                    boss.atk -= dt;
                    if (boss.atk <= 0 && !over)
                    {
                        boss.atk = 1.1f; int k = Mathf.CeilToInt(1 + L * .6f);
                        n -= k; shake = .25f; FloatText(new Vector3(x, 1.4f, .5f), "-" + k, G.Hex("#f87171")); Sfx.Play(90, .25f);
                    }
                }
                boss.x = Mathf.Sin(boss.tt * .9f) * 2.2f;
                foreach (var b in bullets)
                {
                    if (b.dead) continue;
                    float dx = b.x - boss.x, dz = b.z - boss.z;
                    if (dx * dx + dz * dz < 1.06f) { b.dead = true; boss.hp -= b.dmg; }
                }
                if (boss.hp <= 0) { boss.hp = 0; boss.tr.gameObject.SetActive(false); FloatText(new Vector3(boss.x, 2.5f, boss.z), "VITÓRIA!", G.Hex("#fde047")); End(true); }
            }

            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i];
                if (b.dead || b.z > SPAWN_Z + 2) { b.tr.gameObject.SetActive(false); bullets.RemoveAt(i); }
            }
            if (n <= 0 && !over) { n = 0; End(false); }
        }

        void Render(float dt)
        {
            int k = Mathf.Min(Mathf.Max(n, 0), soldiers.Count);
            float bob = Mathf.Sin(t * 14) * .03f;
            for (int i = 0; i < soldiers.Count; i++)
            {
                bool on = i < k; if (soldiers[i].gameObject.activeSelf != on) soldiers[i].gameObject.SetActive(on);
                if (on) soldiers[i].localPosition = new Vector3(x + FORM[i].x, SOLDIER_Y + (i % 2 == 0 ? bob : -bob), FORM[i].y);
            }
            foreach (var b in bullets) b.tr.localPosition = new Vector3(b.x, .35f, b.z);
            foreach (var g in gates) g.tr.localPosition = new Vector3(0, 0, g.z);
            foreach (var z in zs) { float sc = z.big ? .8f : .5f; z.tr.localPosition = new Vector3(z.x, sc * .9f + Mathf.Abs(Mathf.Sin(t * 8 + z.x)) * .06f, z.z); }
            foreach (var br in barrels) { br.tr.localPosition = new Vector3(br.x, .5f, br.z); br.tm.transform.localPosition = new Vector3(br.x, 1.4f, br.z); br.tm.text = Mathf.CeilToInt(br.hp) + (br.troop ? "\n+TROPA" : "\nTIRO+"); }
            if (boss != null && boss.hp > 0) boss.tr.localPosition = new Vector3(boss.x, 1.8f, boss.z);
            for (int i = 0; i < stripes.Count; i++)
            {
                var p = stripes[i].localPosition;
                p.z = Mathf.Repeat((i % 12) * 5f - dist, 60f) - 5f;
                stripes[i].localPosition = p;
            }
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i]; f.life -= dt;
                f.tm.transform.localPosition += Vector3.up * dt * 1.2f;
                var c = f.tm.color; c.a = Mathf.Clamp01(f.life * 1.5f); f.tm.color = c;
                if (f.life <= 0) { Destroy(f.tm.gameObject); floats.RemoveAt(i); }
            }
            cam.transform.position = camBase + (shake > 0 ? (Vector3)UnityEngine.Random.insideUnitCircle * .1f : Vector3.zero);
        }

        // ---------------------------------------------------------------
        void BuildHud()
        {
            hud = U.R("hudBatalha", MainUI.I.battleLayer); hud.Fill();
            var top = U.Img(hud, U.A(G.Hex("#111827"), .8f)); top.rectTransform.TL(20, 30, 1040, 110);
            top.rectTransform.anchorMin = new Vector2(0, 1); top.rectTransform.anchorMax = new Vector2(1, 1);
            top.rectTransform.offsetMin = new Vector2(20, -140); top.rectTransform.offsetMax = new Vector2(-20, -30);
            faseTxt = U.Txt(top.transform, "Fase 1", 40, Color.white, TextAnchor.MiddleLeft); faseTxt.rectTransform.TL(30, 0, 220, 110);
            var pbg = U.Img(top.transform, G.Hex("#374151")); pbg.rectTransform.TL(250, 38, 470, 34);
            var pf = U.Img(pbg.transform, G.Hex("#22c55e")); progFill = pf.rectTransform; progFill.anchorMin = Vector2.zero; progFill.anchorMax = new Vector2(.05f, 1); progFill.offsetMin = progFill.offsetMax = Vector2.zero;
            U.ResIcon(top.transform, "coins", 750, 32, 46);
            coinTxt = U.Txt(top.transform, "0", 38, G.Hex("#fde047"), TextAnchor.MiddleLeft); coinTxt.rectTransform.TL(806, 0, 200, 110);
            var pause = U.Btn(hud, "II", G.Hex("#374151"), Pause, 44);
            ((RectTransform)pause.transform).TR(24, 160, 110, 100);
            bossBar = U.R("barraChefe", hud); bossBar.TL(160, 160, 760, 60);
            U.Img(bossBar, G.Hex("#1f2937")).rectTransform.Fill();
            var bf = U.Img(bossBar, G.Hex("#8b5cf6")); bossFill = bf.rectTransform; bossFill.anchorMin = Vector2.zero; bossFill.anchorMax = Vector2.one; bossFill.offsetMin = bossFill.offsetMax = Vector2.zero;
            bossTxt = U.Txt(bossBar, "CHEFÃO", 30, Color.white).Shadow(); bossTxt.rectTransform.Fill();
            bossBar.gameObject.SetActive(false);
            nPill = U.R("contador", hud); nPill.anchorMin = nPill.anchorMax = nPill.pivot = new Vector2(.5f, .5f); nPill.sizeDelta = new Vector2(150, 70);
            U.Img(nPill, G.Hex("#1d4ed8")).rectTransform.Fill();
            nTxt = U.Txt(nPill, "5", 44, Color.white); nTxt.rectTransform.Fill();
        }
        void UpdateHud()
        {
            if (hud == null) return;
            faseTxt.text = "Fase " + L;
            progFill.anchorMax = new Vector2(boss != null ? 1 : Mathf.Clamp(t / dur, .05f, 1), 1);
            coinTxt.text = G.Num(G.S.coins + coinsE);
            bool showBoss = boss != null && boss.hp > 0;
            bossBar.gameObject.SetActive(showBoss);
            if (showBoss) { bossFill.anchorMax = new Vector2(Mathf.Clamp01(boss.hp / boss.max), 1); bossTxt.text = "CHEFÃO  " + Mathf.CeilToInt(boss.hp); }
            nPill.gameObject.SetActive(n > 0);
            if (n > 0)
            {
                var sp = cam.WorldToScreenPoint(root.TransformPoint(new Vector3(x, 1.2f + ClusterR(n), 0)));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, sp, null, out var lp);
                nPill.anchoredPosition = lp;
                nTxt.text = n.ToString();
                nPill.GetChild(0).GetComponent<Image>().color = rateBoost > 0 ? G.Hex("#b45309") : G.Hex("#1d4ed8");
            }
        }

        void Pause()
        {
            if (over) return;
            paused = true;
            MainUI.I.OpenModal("Pausado", st =>
            {
                st.Button("Continuar", G.Hex("#16a34a"), () => { MainUI.I.CloseModal(); paused = false; }, 120);
                st.Button("Sair da fase (sem recompensa)", G.Hex("#374151"), () => { MainUI.I.CloseModal(); Exit(); }, 110, true, 36);
            }, false, false);
        }

        // ---------------------------------------------------------------
        void End(bool w)
        {
            if (over) return; over = true; win = w;
            var S = G.S;
            reward = coinsE; gemsR = 0; foodR = (w ? 120 : 50) * L; ironR = (w ? 90 : 40) * L;
            G.CheckMissions(); S.misKills += kills;
            if (w)
            {
                reward += 40 + L * 25 + Mathf.Max(0, n) * 2; gemsR = 5;
                S.level++; S.best = Mathf.Max(S.best, S.level); S.misWins++;
                Sfx.Play(660, .15f); Sfx.Play(880, .3f);
            }
            else Sfx.Play(140, .6f);
            S.coins += reward; S.gems += gemsR; S.food += foodR; S.iron += ironR;
            G.Save();
            Invoke(nameof(ShowResult), .9f);
        }
        void ShowResult()
        {
            MainUI.I.OpenModal(win ? "VITÓRIA!" : "DERROTA", st =>
            {
                st.Label("Fase " + L, 38, Color.white);
                st.Label("Zumbis eliminados: " + kills, 32, G.Hex("#e5e7eb"), false);
                st.Label("Soldados restantes: " + Mathf.Max(0, n), 32, G.Hex("#e5e7eb"), false);
                st.Label("Moedas: +" + G.Num(reward) + "     Gemas: +" + gemsR, 34, G.Hex("#fde047"));
                st.Label("Comida: +" + G.Num(foodR) + "     Ferro: +" + G.Num(ironR), 32, G.Hex("#fdba74"));
                st.Space(10);
                if (!doubled && reward > 0)
                    st.Button(G.S.noAds ? "Dobrar moedas (grátis)" : "Dobrar moedas (assistir anúncio)", G.Hex("#b45309"), () =>
                        Store.ShowRewarded(ok =>
                        {
                            if (ok && !doubled) { G.S.coins += reward; reward *= 2; doubled = true; G.Save(); Sfx.Good(); }
                            ShowResult();
                        }), 110, true, 36);
                st.Button(win ? "PRÓXIMA FASE" : "TENTAR DE NOVO", win ? G.Hex("#16a34a") : G.Hex("#dc2626"), () => { MainUI.I.CloseModal(); StartLevel(); }, 130, true, 46);
                st.Button("Voltar à base", G.Hex("#374151"), () => { MainUI.I.CloseModal(); Exit(); }, 110);
                if (!win) st.Label("Dica: melhore a base, treine soldados e compre melhorias.", 26, G.Hex("#9ca3af"), false);
            }, false, false);
        }

        void Exit() { Cleanup(); MainUI.I.ExitBattle(); }

        void Cleanup()
        {
            CancelInvoke();
            running = false; paused = false;
            if (root != null) Destroy(root.gameObject);
            if (hud != null) Destroy(hud.gameObject);
            root = null; hud = null; boss = null;
            zs.Clear(); gates.Clear(); barrels.Clear(); bullets.Clear(); floats.Clear(); soldiers.Clear(); bulletPool.Clear(); stripes.Clear();
        }
    }
}
