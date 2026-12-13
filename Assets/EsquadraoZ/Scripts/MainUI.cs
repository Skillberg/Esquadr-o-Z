// =====================================================================
//  ESQUADRÃO Z - interface: topo, botões da base, abas, janelas
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EsquadraoZ
{
    public class MainUI : MonoBehaviour
    {
        public static MainUI I;
        public RectTransform canvasRT, battleLayer;
        RectTransform worldLayer, screenLayer, topBar, baseHud, nav, modalLayer, toastLayer;
        CanvasScaler scaler;
        public string tab = "base";

        static readonly Color GREEN = G.Hex("#16a34a"), RED = G.Hex("#dc2626"), CYAN = G.Hex("#0891b2"), BLUE = G.Hex("#1d4ed8"),
            PURPLE = G.Hex("#7c3aed"), ORANGE = G.Hex("#c2410c"), DARK = G.Hex("#374151"), YELLOW = G.Hex("#fde047"),
            GRAYT = G.Hex("#9ca3af"), LIGHT = G.Hex("#e5e7eb"), PINK = G.Hex("#f87171");

        Text[] resTxt = new Text[4]; Text powerTxt, armyTxt, lvlTxt, guideTitle, guideTxt, guideRight, battleSub, obrasLbl, treinoLbl;
        Button guideClaim; RectTransform guideBox;
        readonly Dictionary<string, GameObject> dots = new Dictionary<string, GameObject>();
        readonly Image[] navBg = new Image[3]; readonly Text[] navTxt = new Text[3]; readonly GameObject[] navDot = new GameObject[3];
        static readonly string[] TABS = { "base", "batalha", "loja" };

        class WL { public RectTransform label, bar, fill, bubble, plot; public Text labelTxt, barTxt, bubbleTxt, plotTxt; }
        readonly Dictionary<string, WL> wls = new Dictionary<string, WL>();

        RectTransform modalRoot, modalPanel; Action<Stack> modalBuild; string modalTitle; bool modalLive, modalClosable; float modalTimer;
        public bool ModalOpen => modalRoot != null;
        RectTransform screenPanel;
        class ToastItem { public RectTransform r; public CanvasGroup cg; public float life; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        float hudTimer, adLeft; Action<bool> adCb;

        // ================================================================
        public void Init()
        {
            I = this;
            var go = new GameObject("UI");
            var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 10;
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            go.AddComponent<GraphicRaycaster>();
            canvasRT = (RectTransform)go.transform;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            }
            worldLayer = Layer("world"); screenLayer = Layer("screens");
            topBar = U.R("top", canvasRT); baseHud = Layer("basehud"); nav = U.R("nav", canvasRT);
            battleLayer = Layer("battle"); modalLayer = Layer("modal"); toastLayer = Layer("toasts");
            BuildTopBar(); BuildBaseHud(); BuildNav(); BuildWorldLabels();
            SetTab("base");
            Invoke(nameof(StartupPopups), 0.4f);
        }
        RectTransform Layer(string n) { var r = U.R(n, canvasRT); r.Fill(); return r; }

        // ================================================================
        //  TOPO
        // ================================================================
        void BuildTopBar()
        {
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1); topBar.pivot = new Vector2(.5f, 1);
            topBar.sizeDelta = new Vector2(0, 180); topBar.anchoredPosition = Vector2.zero;
            U.Img(topBar, U.A(G.Hex("#111827"), .88f), false, true).rectTransform.Fill();
            var av = U.Img(topBar, G.Hex("#facc15")); av.rectTransform.TL(14, 14, 152, 152);
            var avIn = U.Img(av.transform, G.Hex("#374151")); avIn.rectTransform.Fill(6);
            var face = U.Dot(avIn.transform, G.Hex("#f1c27d")); face.rectTransform.Center(80, 80); face.rectTransform.anchoredPosition = new Vector2(0, -10);
            var helm = U.Img(avIn.transform, G.Hex("#4d7c0f")); helm.rectTransform.Center(104, 44); helm.rectTransform.anchoredPosition = new Vector2(0, 30);
            var lb = U.Img(topBar, BLUE); lb.rectTransform.TL(10, 120, 70, 50);
            lvlTxt = U.Txt(lb.transform, "1", 32, Color.white); lvlTxt.rectTransform.Fill();
            string[] res = { "food", "iron", "coins", "gems" };
            Color[] cols = { G.Hex("#fdba74"), LIGHT, YELLOW, G.Hex("#67e8f9") };
            for (int i = 0; i < 4; i++)
            {
                float x = 180 + i * 222;
                var pill = U.Img(topBar, U.A(Color.white, .12f)); pill.rectTransform.TL(x, 16, 212, 70);
                U.ResIcon(pill.transform, res[i], 12, 14, 42);
                resTxt[i] = U.Txt(pill.transform, "0", 34, cols[i], TextAnchor.MiddleLeft); resTxt[i].rectTransform.TL(62, 0, 146, 70);
            }
            var plus = U.Btn(topBar, "+", GREEN, () => SetTab("loja"), 40); ((RectTransform)plus.transform).TL(180 + 3 * 222 + 152, 26, 52, 50);
            var pw = U.Img(topBar, U.A(G.Hex("#7f1d1d"), .9f)); pw.rectTransform.TL(180, 98, 400, 66);
            powerTxt = U.Txt(pw.transform, "", 32, Color.white, TextAnchor.MiddleLeft); powerTxt.rectTransform.Fill(); powerTxt.rectTransform.offsetMin = new Vector2(24, 0);
            var ar = U.Img(topBar, U.A(Color.white, .12f)); ar.rectTransform.TL(596, 98, 320, 66);
            armyTxt = U.Txt(ar.transform, "", 30, G.Hex("#bfdbfe")); armyTxt.rectTransform.Fill();
        }

        // ================================================================
        //  BOTÕES DA BASE
        // ================================================================
        Text SideBtn(string key, string label, float x, float y, bool right, Action a, Action<RectTransform> icon)
        {
            var b = U.Img(baseHud, U.A(G.Hex("#111827"), .85f), true, true);
            if (right) b.rectTransform.TR(x, y, 160, 160); else b.rectTransform.TL(x, y, 160, 160);
            var btn = b.gameObject.AddComponent<Button>(); btn.onClick.AddListener(() => { Sfx.Click(); a(); });
            var ic = U.R("icon", b.transform); ic.TL(30, 12, 100, 92); icon(ic);
            var lbl = U.Txt(b.transform, label, 26, Color.white); lbl.rectTransform.TL(0, 108, 160, 48);
            var d = U.Dot(b.transform, G.Hex("#ef4444")); d.rectTransform.TR(2, 2, 36, 36); dots[key] = d.gameObject;
            return lbl;
        }
        static Image Shape(RectTransform p, string col, float w, float h, float x, float y, float rot = 0, bool round = true)
        {
            var i = U.Img(p, G.Hex(col), round); i.rectTransform.Center(w, h); i.rectTransform.anchoredPosition = new Vector2(x, y);
            i.rectTransform.localRotation = Quaternion.Euler(0, 0, rot); return i;
        }
        void BuildBaseHud()
        {
            float y0 = 200;
            obrasLbl = SideBtn("obras", "Obras", 14, y0, false, ObrasClick, p => { Shape(p, "#a16207", 18, 84, 6, -6, 35, false); Shape(p, "#cbd5e1", 64, 30, -12, 22, 35); });
            treinoLbl = SideBtn("treino", "Treino", 14, y0 + 175, false, () => { BaseWorld.I.Focus("quartel"); OpenBuilding("quartel"); },
                p => { var f = U.Dot(p, G.Hex("#f1c27d")); f.rectTransform.Center(56, 56); f.rectTransform.anchoredPosition = new Vector2(0, -8); Shape(p, "#2563eb", 76, 30, 0, 18); });
            SideBtn("diaria", "Diária", 14, y0 + 350, false, OpenDaily, p => { Shape(p, "#ffffff", 74, 70, 0, -4); Shape(p, "#dc2626", 74, 22, 0, 26, 0, false); var t = U.Txt(p, DateTime.Now.Day.ToString(), 30, Color.black); t.rectTransform.Center(74, 48); t.rectTransform.anchoredPosition = new Vector2(0, -12); });
            SideBtn("missoes", "Missões", 14, y0 + 525, false, OpenMissions, p => { Shape(p, "#facc15", 60, 46, 0, 18); Shape(p, "#facc15", 14, 30, 0, -14, 0, false); Shape(p, "#eab308", 46, 12, 0, -32, 0, false); });
            SideBtn("ofertas", "Ofertas", 14, y0, true, () => SetTab("loja"), p => { Shape(p, "#dc2626", 70, 60, 0, -8); Shape(p, "#facc15", 14, 60, 0, -8, 0, false); Shape(p, "#facc15", 82, 16, 0, 26); });
            SideBtn("alianca", "Aliança", 14, y0 + 175, true, () => Msg("Aliança", new[] { "Alianças, chat, ajuda nas obras e ataques a outros jogadores chegam na versão online do jogo.", "Em breve!" }, ("OK", DARK, (Action)CloseModal)),
                p => { Shape(p, "#60a5fa", 58, 58, 0, 0, 45); var t = U.Txt(p, "*", 50, Color.white); t.rectTransform.Center(60, 60); });
            SideBtn("correio", "Correio", 14, y0 + 350, true, OpenMail, p => { Shape(p, "#e5e7eb", 80, 56, 0, 0); Shape(p, "#64748b", 46, 6, -16, 6, -35, false); Shape(p, "#64748b", 46, 6, 16, 6, 35, false); });
            SideBtn("anuncio", "Anúncio", 14, y0 + 700, true, () => OpenNews(),
                p => { Shape(p, "#f59e0b", 60, 40, -6, 0, 0); Shape(p, "#fde68a", 20, 56, 26, 0, 0); });
            SideBtn("inv", "Inventário", 14, y0 + 525, true, OpenInventory, p => { Shape(p, "#a3a3a3", 66, 62, 0, -8); Shape(p, "#737373", 36, 18, 0, 28); });

            // missão guia
            guideBox = U.R("guia", baseHud); guideBox.BL(14, 190, 780, 156);
            var gbg = U.Img(guideBox, U.A(G.Hex("#111827"), .92f), true, true); gbg.rectTransform.Fill();
            var gb = gbg.gameObject.AddComponent<Button>(); gb.onClick.AddListener(() => { Sfx.Click(); GoGuide(); });
            guideTitle = U.Txt(guideBox, "MISSÃO 1", 26, G.Hex("#fbbf24"), TextAnchor.UpperLeft); guideTitle.rectTransform.TL(26, 16, 500, 36);
            guideTxt = U.Txt(guideBox, "", 32, Color.white, TextAnchor.UpperLeft); guideTxt.rectTransform.TL(26, 56, 540, 90);
            guideRight = U.Txt(guideBox, "Ir >", 32, G.Hex("#93c5fd"), TextAnchor.MiddleRight); guideRight.rectTransform.TR(26, 0, 160, 156);
            guideClaim = U.Btn(guideBox, "+20 gemas", GREEN, ClaimGuide, 30); ((RectTransform)guideClaim.transform).TR(16, 33, 200, 90);

            // botão de batalha
            var outer = U.Dot(baseHud, G.Hex("#7f1d1d")); outer.raycastTarget = true; outer.rectTransform.BR(16, 180, 250, 250);
            var inner = U.Dot(outer.transform, RED); inner.rectTransform.Fill(10);
            var bb = outer.gameObject.AddComponent<Button>(); bb.onClick.AddListener(() => { Sfx.Click(); SetTab("batalha"); });
            var bt = U.Txt(outer.transform, "BATALHA", 36, Color.white).Shadow(); bt.rectTransform.Center(240, 60); bt.rectTransform.anchoredPosition = new Vector2(0, 14);
            battleSub = U.Txt(outer.transform, "Fase 1", 28, G.Hex("#fecaca")); battleSub.rectTransform.Center(240, 44); battleSub.rectTransform.anchoredPosition = new Vector2(0, -34);
        }

        void ObrasClick()
        {
            if (G.S.up.Count < G.Builders)
            {
                foreach (var i in G.INST) if (G.CanAfford(i.id)) { BaseWorld.I.Focus(i.id); OpenBuilding(i.id); return; }
                Toast("Junte recursos para a próxima obra", Color.white);
            }
            else OpenBuilder2();
        }
        void GoGuide()
        {
            if (G.S.guide >= G.GUIDE.Count) return;
            var g = G.GUIDE[G.S.guide]; BaseWorld.I.Focus(g.go); OpenBuilding(g.go);
        }
        void ClaimGuide()
        {
            if (G.S.guide >= G.GUIDE.Count || !G.GUIDE[G.S.guide].ok()) return;
            G.S.guide++; G.S.gems += 20; G.Save(); Toast("+20 gemas", G.Hex("#a5f3fc")); Sfx.Good(); RefreshHud();
        }

        // ================================================================
        //  ABAS
        // ================================================================
        void BuildNav()
        {
            nav.anchorMin = Vector2.zero; nav.anchorMax = new Vector2(1, 0); nav.pivot = new Vector2(.5f, 0);
            nav.sizeDelta = new Vector2(0, 170); nav.anchoredPosition = Vector2.zero;
            U.Img(nav, G.Hex("#111827"), false, true).rectTransform.Fill();
            string[] names = { "Base", "Batalha", "Loja" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var cell = U.R("aba", nav); cell.anchorMin = new Vector2(i / 3f, 0); cell.anchorMax = new Vector2((i + 1) / 3f, 1);
                cell.offsetMin = new Vector2(12, 14); cell.offsetMax = new Vector2(-12, -14);
                navBg[i] = U.Img(cell, G.Hex("#1f2937"), true, true); navBg[i].rectTransform.Fill();
                var b = navBg[i].gameObject.AddComponent<Button>(); b.onClick.AddListener(() => { Sfx.Click(); SetTab(TABS[k]); });
                navTxt[i] = U.Txt(cell, names[i], 38, Color.white); navTxt[i].rectTransform.Fill();
                var d = U.Dot(cell, G.Hex("#ef4444")); d.rectTransform.TR(20, 10, 34, 34); navDot[i] = d.gameObject;
            }
        }

        public void SetTab(string t)
        {
            tab = t; bool b = t == "base";
            baseHud.gameObject.SetActive(b);
            if (BaseWorld.I != null) BaseWorld.I.inputEnabled = b;
            if (screenPanel != null) { Destroy(screenPanel.gameObject); screenPanel = null; }
            if (!b)
            {
                screenPanel = U.R("tela", screenLayer);
                screenPanel.anchorMin = Vector2.zero; screenPanel.anchorMax = Vector2.one;
                screenPanel.offsetMin = new Vector2(0, 170); screenPanel.offsetMax = new Vector2(0, -180);
                BuildScreen();
            }
            for (int i = 0; i < 3; i++)
            {
                bool on = TABS[i] == t;
                navBg[i].color = on ? G.Hex("#374151") : G.Hex("#1f2937");
                navTxt[i].color = on ? Color.white : GRAYT;
            }
            RefreshHud();
        }
        public void BuildScreen()
        {
            if (screenPanel == null) return;
            U.Clear(screenPanel);
            U.Img(screenPanel, G.Hex("#0f172a"), false, true).rectTransform.Fill();
            if (tab == "batalha") BuildBattleScreen(); else if (tab == "loja") BuildShop();
        }

        // ---------------- aba Batalha ----------------
        void BuildBattleScreen()
        {
            var S = G.S;
            var st = new Stack(screenPanel, 60, 30, 960);
            st.Label("BATALHA", 76, Color.white).Shadow();
            st.Label("Fase " + S.level + "   ·   Recorde: fase " + S.best, 32, GRAYT, false);
            st.Space(20);
            st.Label("MELHORIAS DO ESQUADRÃO", 28, GRAYT, true, TextAnchor.MiddleLeft);
            string[] names = { "Dano", "Cadência", "Tropa inicial" };
            string[] desc = { "+40% de dano por tiro", "atira mais rápido", "+3 soldados no início" };
            for (int k = 0; k < 3; k++)
            {
                int kk = k; int lvl = k == 0 ? S.dmg : k == 1 ? S.rate : S.troop; int c = G.UpCost(lvl); bool can = S.coins >= c;
                var box = st.Box(140, U.A(Color.white, .07f));
                U.Txt(box, names[k] + "  Nv " + lvl, 38, Color.white, TextAnchor.UpperLeft).rectTransform.TL(28, 20, 560, 50);
                U.Txt(box, desc[k], 28, GRAYT, TextAnchor.UpperLeft, false).rectTransform.TL(28, 76, 560, 44);
                var b = U.Btn(box, c + " moedas", GREEN, () =>
                {
                    if (G.S.coins < c) return;
                    G.S.coins -= c;
                    if (kk == 0) G.S.dmg++; else if (kk == 1) G.S.rate++; else G.S.troop++;
                    G.Save(); Sfx.Good(); BuildScreen(); RefreshHud();
                }, 32, can);
                ((RectTransform)b.transform).TR(20, 25, 300, 90);
            }
            st.Space(10);
            st.Label("Soldados no início: " + G.StartN + "   (exército da base: +" + G.ArmyBonus + ")", 30, G.Hex("#bfdbfe"));
            st.Space(30);
            st.Button("JOGAR", RED, () => Battle.Begin(), 190, true, 70);
            st.Label("Arraste para mover o esquadrão. Portais azuis somam, vermelhos tiram. Atire nos portais azuis para aumentar o valor.", 28, GRAYT, false);
        }

        // ---------------- aba Loja ----------------
        void BuildShop()
        {
            var S = G.S;
            var st = new Stack(screenPanel, 40, 24, 1000);
            if (!string.IsNullOrEmpty(Live.C.eventBanner) || Live.C.gemBonusPct > 0)
            {
                var ev = st.Box(90, G.Hex("#b45309"));
                string evt = string.IsNullOrEmpty(Live.C.eventBanner) ? "EVENTO: +" + Live.C.gemBonusPct + "% de gemas em todos os pacotes!" : Live.C.eventBanner;
                U.Txt(ev, evt, 32, Color.white).rectTransform.Fill(8);
            }
            var warn = st.Box(70, G.Hex("#7f1d1d"));
            U.Txt(warn, Store.IsReal ? "Loja do Google Play" : "MODO TESTE: compras simuladas, nada é cobrado", 28, G.Hex("#fecaca")).rectTransform.Fill();

            // oferta de iniciante
            var sp = st.Box(230, G.Hex("#c2410c"));
            U.Txt(sp, "OFERTA DE INICIANTE", 38, YELLOW, TextAnchor.UpperLeft).rectTransform.TL(30, 22, 640, 50);
            U.Txt(sp, "300 gemas + 3000 moedas + 5 aceleradores de 1h", 30, Color.white, TextAnchor.UpperLeft).rectTransform.TL(30, 80, 640, 90);
            U.Txt(sp, "Só 1 vez por conta  ·  5x mais valor", 26, G.Hex("#fed7aa"), TextAnchor.UpperLeft, false).rectTransform.TL(30, 176, 640, 40);
            if (S.starter) U.Txt(sp, "Comprado", 34, G.Hex("#bbf7d0")).rectTransform.TR(30, 60, 260, 110);
            else ((RectTransform)U.Btn(sp, G.Brl(G.P("starter_pack").price), GREEN, () => Buy("starter_pack"), 38).transform).TR(24, 62, 270, 110);

            // passe mensal
            var pp = st.Box(200, U.A(G.Hex("#7c3aed"), .45f));
            U.Txt(pp, "PASSE MENSAL", 36, G.Hex("#ddd6fe"), TextAnchor.UpperLeft).rectTransform.TL(30, 22, 640, 50);
            U.Txt(pp, "300 gemas agora + 60 gemas por dia", 30, Color.white, TextAnchor.UpperLeft, false).rectTransform.TL(30, 78, 640, 46);
            if (G.PassActive)
            {
                long days = (S.passUntil - G.Now) / 86400000L + 1;
                U.Txt(pp, "Ativo: faltam " + days + " dias", 26, G.Hex("#a7f3d0"), TextAnchor.UpperLeft, false).rectTransform.TL(30, 134, 640, 40);
                bool can = S.passLast != G.Day();
                ((RectTransform)U.Btn(pp, can ? "Coletar 60" : "Amanhã", PURPLE, () =>
                {
                    if (G.S.passLast == G.Day()) return;
                    G.S.passLast = G.Day(); G.S.gems += 60; G.Save(); Sfx.Good(); BuildScreen(); RefreshHud();
                }, 34, can).transform).TR(24, 50, 270, 100);
            }
            else
            {
                U.Txt(pp, "Total: 2.100 gemas em 30 dias", 26, G.Hex("#ddd6fe"), TextAnchor.UpperLeft, false).rectTransform.TL(30, 134, 640, 40);
                ((RectTransform)U.Btn(pp, G.Brl(G.P("monthly_pass").price), GREEN, () => Buy("monthly_pass"), 38).transform).TR(24, 50, 270, 100);
            }

            // pacotes de gemas
            string[] packs = { "gems_80", "gems_500", "gems_1200", "gems_2600" };
            float cw = (1000 - 20) / 2f, ch = 230, gy = st.y;
            for (int i = 0; i < 4; i++)
            {
                var p = G.P(packs[i]); string pid = p.id;
                var box = U.Img(screenPanel, U.A(G.Hex("#0891b2"), .3f)); box.rectTransform.TL(40 + (i % 2) * (cw + 20), gy + (i / 2) * (ch + 16), cw, ch);
                for (int j = 0; j <= i; j++) U.ResIcon(box.transform, "gems", 24 + j * 34, 22, 46);
                U.Txt(box.transform, (p.gems >= 1000 ? (p.gems / 1000) + "." + (p.gems % 1000).ToString("000") : p.gems.ToString()) + " gemas", 40, Color.white, TextAnchor.MiddleLeft).rectTransform.TL(26, 74, cw - 40, 54);
                if (p.tag != "") { var tg = U.Img(box.transform, RED); tg.rectTransform.TR(12, 12, 200, 44); U.Txt(tg.transform, p.tag, 24, Color.white).rectTransform.Fill(); }
                ((RectTransform)U.Btn(box.transform, G.Brl(p.price), GREEN, () => Buy(pid), 36).transform).TL(20, 140, cw - 40, 76);
            }
            st.y = gy + 2 * (ch + 16);

            // sem anúncios e troca
            var na = st.Box(130, U.A(Color.white, .07f));
            U.Txt(na, "Sem Anúncios", 36, Color.white, TextAnchor.UpperLeft).rectTransform.TL(30, 18, 600, 50);
            U.Txt(na, "Recompensas de anúncio sem assistir", 26, GRAYT, TextAnchor.UpperLeft, false).rectTransform.TL(30, 72, 640, 44);
            if (S.noAds) U.Txt(na, "Ativo", 34, G.Hex("#bbf7d0")).rectTransform.TR(30, 20, 240, 90);
            else ((RectTransform)U.Btn(na, G.Brl(G.P("no_ads").price), GREEN, () => Buy("no_ads"), 36).transform).TR(24, 20, 270, 90);

            var ex = st.Box(130, U.A(Color.white, .07f));
            U.Txt(ex, "Trocar 100 gemas", 36, Color.white, TextAnchor.UpperLeft).rectTransform.TL(30, 18, 600, 50);
            U.Txt(ex, "por 1.500 moedas", 26, GRAYT, TextAnchor.UpperLeft, false).rectTransform.TL(30, 72, 640, 44);
            ((RectTransform)U.Btn(ex, "Trocar", CYAN, () =>
            {
                if (G.S.gems < 100) return;
                G.S.gems -= 100; G.S.coins += 1500; G.Save(); Sfx.Good(); BuildScreen(); RefreshHud();
            }, 36, S.gems >= 100).transform).TR(24, 20, 270, 90);
        }

        void Buy(string id)
        {
            Store.Buy(id, ok =>
            {
                if (!ok) return;
                var msg = G.Grant(id);
                Sfx.Good();
                Msg("Compra concluída!", new[] { msg }, ("OK", GREEN, (Action)CloseModal));
                BuildScreen(); RefreshHud();
            });
        }

        // ================================================================
        //  RÓTULOS SOBRE OS PRÉDIOS
        // ================================================================
        void BuildWorldLabels()
        {
            foreach (var i in G.INST)
            {
                string id = i.id; var w = new WL();
                w.label = Pill(new Vector2(300, 52), U.A(G.Hex("#111827"), .85f), out w.labelTxt, 28);
                w.plot = Pill(new Vector2(240, 52), U.A(G.Hex("#111827"), .8f), out w.plotTxt, 28);
                w.bar = U.R("barra", worldLayer); w.bar.anchorMin = w.bar.anchorMax = w.bar.pivot = new Vector2(.5f, .5f); w.bar.sizeDelta = new Vector2(260, 48);
                U.Img(w.bar, U.A(G.Hex("#111827"), .9f)).rectTransform.Fill();
                var f = U.Img(w.bar, G.Hex("#22c55e")); w.fill = f.rectTransform; w.fill.anchorMin = new Vector2(0, 0); w.fill.anchorMax = new Vector2(.5f, 1); w.fill.offsetMin = new Vector2(4, 4); w.fill.offsetMax = new Vector2(-4, -4);
                w.barTxt = U.Txt(w.bar, "", 26, Color.white).Shadow(); w.barTxt.rectTransform.Fill();
                w.bubble = U.R("bolha", worldLayer); w.bubble.anchorMin = w.bubble.anchorMax = w.bubble.pivot = new Vector2(.5f, .5f); w.bubble.sizeDelta = new Vector2(120, 120);
                var bd = U.Dot(w.bubble, G.Hex("#fef3c7")); bd.raycastTarget = true; bd.rectTransform.Fill();
                var bb = bd.gameObject.AddComponent<Button>(); bb.onClick.AddListener(() => DoCollect(id));
                var icHolder = U.R("ic", w.bubble); icHolder.Center(120, 120);
                if (G.T(id).prod != null) U.ResIcon(icHolder, G.T(id).prod, 34, 18, 52);
                w.bubbleTxt = U.Txt(w.bubble, "", 24, Color.black); w.bubbleTxt.rectTransform.Center(120, 34); w.bubbleTxt.rectTransform.anchoredPosition = new Vector2(0, -28);
                wls[id] = w;
            }
        }
        RectTransform Pill(Vector2 size, Color c, out Text t, int fs)
        {
            var r = U.R("pill", worldLayer); r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.sizeDelta = size;
            U.Img(r, c).rectTransform.Fill(); t = U.Txt(r, "", fs, Color.white); t.rectTransform.Fill(); return r;
        }
        Vector2 ToLocal(Vector3 sp)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(worldLayer, sp, null, out var lp); return lp;
        }

        void LateUpdate()
        {
            bool show = tab == "base" && BaseWorld.I != null && BaseWorld.I.root.gameObject.activeSelf;
            worldLayer.gameObject.SetActive(show);
            if (!show) return;
            var S = G.S;
            foreach (var i in G.INST)
            {
                var w = wls[i.id]; int L = G.Lv(i.id); var up = G.UpOf(i.id); bool training = i.id == "quartel" && S.training;
                float h = BaseWorld.I.heights.TryGetValue(i.id, out var hh) ? hh : 1f;
                Vector2 pb = ToLocal(BaseWorld.I.ScreenOf(i.id, 0)) + new Vector2(0, -40);
                Vector2 pt = ToLocal(BaseWorld.I.ScreenOf(i.id, h + .4f)) + new Vector2(0, 50);

                bool showLabel = L > 0 && up == null && !training;
                w.label.gameObject.SetActive(showLabel);
                if (showLabel) { w.label.anchoredPosition = pb; w.labelTxt.text = (i.type == "qg" ? "QG" : G.T(i.id).name) + "  Nv." + L; }

                bool showPlot = L == 0 && up == null;
                w.plot.gameObject.SetActive(showPlot);
                if (showPlot) { w.plot.anchoredPosition = pb + new Vector2(0, 40); w.plotTxt.text = G.Unlocked(i.id) ? "+" : "Requer QG " + i.req; w.plotTxt.color = G.Unlocked(i.id) ? Color.white : G.Hex("#fde68a"); }

                bool showBar = up != null || training;
                w.bar.gameObject.SetActive(showBar);
                if (showBar)
                {
                    long end = up != null ? up.end : S.train.end, total = up != null ? up.total : S.train.total;
                    long rem = end - G.Now; float prog = Mathf.Clamp(1 - rem / (float)total, .05f, 1);
                    w.bar.anchoredPosition = pb;
                    w.fill.anchorMax = new Vector2(prog, 1);
                    w.fill.GetComponent<Image>().color = up != null ? G.Hex("#22c55e") : G.Hex("#3b82f6");
                    w.barTxt.text = (up != null ? "Obra " : "Treino ") + G.Dur(rem / 1000.0);
                }

                bool showBubble = false;
                if (G.T(i.id).prod != null && L > 0 && up == null)
                {
                    long a = G.Stored(i.id);
                    if (a >= Math.Max(1, G.CapOf(i.id) * 0.05))
                    {
                        showBubble = true;
                        w.bubble.anchoredPosition = pt + new Vector2(0, Mathf.Sin(Time.time * 4 + i.tx) * 6);
                        w.bubbleTxt.text = G.Num(a);
                        w.bubble.GetChild(0).GetComponent<Image>().color = a >= G.CapOf(i.id) ? G.Hex("#facc15") : G.Hex("#fef3c7");
                    }
                }
                w.bubble.gameObject.SetActive(showBubble);
            }
        }

        // ================================================================
        //  ATUALIZAÇÃO
        // ================================================================
        void Update()
        {
            scaler.matchWidthOrHeight = (Screen.height / (float)Mathf.Max(1, Screen.width)) >= 1.7f ? 0f : 1f;
            foreach (var m in G.Process()) { Toast(m, G.Hex("#bbf7d0")); Sfx.Good(); }
            float dt = Time.unscaledDeltaTime;
            hudTimer -= dt; if (hudTimer <= 0) { hudTimer = .25f; RefreshHud(); }
            if (modalRoot != null && modalLive)
            {
                modalTimer -= dt;
                if (modalTimer <= 0 && !Input.GetMouseButton(0) && Input.touchCount == 0) { modalTimer = 1f; RebuildModal(); }
            }
            if (adCb != null)
            {
                adLeft -= dt;
                if (adLeft <= 0) { CloseModal(); var f = adCb; adCb = null; f(true); }
            }
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var t = toasts[i]; t.life -= dt;
                if (t.life <= 0) { Destroy(t.r.gameObject); toasts.RemoveAt(i); continue; }
                t.cg.alpha = Mathf.Clamp01(t.life * 2);
            }
            for (int i = 0; i < toasts.Count; i++) toasts[i].r.anchoredPosition = new Vector2(0, -220 - i * 92);
        }

        void RefreshHud()
        {
            var S = G.S; if (S == null) return;
            resTxt[0].text = G.Num(S.food); resTxt[1].text = G.Num(S.iron); resTxt[2].text = G.Num(S.coins); resTxt[3].text = G.Num(S.gems);
            powerTxt.text = "PODER  " + G.Num(G.Power());
            armyTxt.text = "Exército " + G.Num(S.army);
            lvlTxt.text = G.Lv("qg").ToString();
            int used = S.up.Count, nb = G.Builders;
            obrasLbl.text = "Obras " + used + "/" + nb;
            treinoLbl.text = S.training ? "Treinando" : "Treino";
            dots["obras"].SetActive(used < nb && AnyAfford());
            dots["treino"].SetActive(G.Lv("quartel") > 0 && !S.training);
            dots["diaria"].SetActive(G.CanDaily);
            dots["missoes"].SetActive(G.MissionReady());
            dots["ofertas"].SetActive(!S.starter);
            dots["alianca"].SetActive(false);
            dots["correio"].SetActive(!S.mail);
            dots["inv"].SetActive(false);
            dots["anuncio"].SetActive(Live.NewsPending);
            if (S.guide < G.GUIDE.Count)
            {
                guideBox.gameObject.SetActive(true);
                var g = G.GUIDE[S.guide]; bool ok = g.ok();
                guideTitle.text = "MISSÃO " + (S.guide + 1); guideTxt.text = g.text;
                guideClaim.gameObject.SetActive(ok); guideRight.gameObject.SetActive(!ok);
            }
            else guideBox.gameObject.SetActive(false);
            battleSub.text = "Fase " + S.level;
            navDot[0].SetActive(BaseAlert());
            navDot[1].SetActive(G.MissionReady());
            navDot[2].SetActive(G.PassActive && S.passLast != G.Day());
        }
        bool AnyAfford() { foreach (var i in G.INST) if (G.CanAfford(i.id)) return true; return false; }
        bool BaseAlert()
        {
            if (G.S.up.Count < G.Builders && AnyAfford()) return true;
            if (G.S.guide < G.GUIDE.Count && G.GUIDE[G.S.guide].ok()) return true;
            foreach (var i in G.INST) if (G.T(i.id).prod != null && G.Lv(i.id) > 0 && G.Stored(i.id) >= G.CapOf(i.id) * 0.5) return true;
            return false;
        }

        // ================================================================
        //  JANELAS
        // ================================================================
        public void OpenModal(string title, Action<Stack> build, bool live = false, bool closable = true)
        {
            CloseModal();
            modalTitle = title; modalBuild = build; modalLive = live; modalClosable = closable; modalTimer = 1f;
            modalRoot = U.R("janela", modalLayer); modalRoot.Fill();
            U.Img(modalRoot, new Color(0, 0, 0, .72f), false, true).rectTransform.Fill();
            modalPanel = U.R("painel", modalRoot);
            modalPanel.anchorMin = modalPanel.anchorMax = modalPanel.pivot = new Vector2(.5f, .5f);
            modalPanel.sizeDelta = new Vector2(980, 600);
            RebuildModal();
        }
        public void RebuildModalNow() { modalTimer = 1f; RebuildModal(); }
        void RebuildModal()
        {
            if (modalRoot == null) return;
            U.Clear(modalPanel);
            U.Img(modalPanel, G.Hex("#1f2937"), true, true).rectTransform.Fill();
            var st = new Stack(modalPanel, 50, 36, 880);
            st.Label(modalTitle, 52, Color.white);
            st.Space(10);
            if (modalClosable) ((RectTransform)U.Btn(modalPanel, "X", DARK, CloseModal, 44).transform).TR(22, 22, 96, 88);
            modalBuild?.Invoke(st);
            st.y += 30;
            modalPanel.sizeDelta = new Vector2(980, Mathf.Min(st.y, 1800));
        }
        public void CloseModal()
        {
            if (modalRoot != null) Destroy(modalRoot.gameObject);
            modalRoot = null; modalBuild = null;
        }
        public void Msg(string title, string[] lines, params (string label, Color c, Action a)[] btns)
        {
            OpenModal(title, st =>
            {
                foreach (var l in lines) st.Label(l, 32, LIGHT, false);
                st.Space(10);
                if (btns.Length == 1) st.Button(btns[0].label, btns[0].c, btns[0].a, 110);
                else if (btns.Length > 1)
                {
                    var items = new (string, Color, Action, bool)[btns.Length];
                    for (int k = 0; k < btns.Length; k++) items[k] = (btns[k].label, btns[k].c, btns[k].a, true);
                    st.Row(110, items);
                }
            }, false, btns.Length == 0);
        }
        public void Toast(string s, Color c)
        {
            var r = U.R("aviso", toastLayer);
            r.anchorMin = r.anchorMax = new Vector2(.5f, 1); r.pivot = new Vector2(.5f, 1); r.sizeDelta = new Vector2(820, 80);
            U.Img(r, U.A(G.Hex("#111827"), .94f)).rectTransform.Fill();
            U.Txt(r, s, 32, c).rectTransform.Fill(8);
            var cg = r.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            toasts.Add(new ToastItem { r = r, cg = cg, life = 2.6f });
            if (toasts.Count > 4) { Destroy(toasts[0].r.gameObject); toasts.RemoveAt(0); }
        }
        public void AdTest(Action<bool> done)
        {
            adCb = done; adLeft = 3f;
            OpenModal("Anúncio (teste)", st =>
            {
                st.Label("Aqui aparece o anúncio premiado (AdMob ou LevelPlay).", 32, LIGHT, false);
                st.Label("Recompensa em " + Mathf.CeilToInt(Mathf.Max(0, adLeft)) + "s...", 40, YELLOW);
            }, true, false);
        }
        void NeedGems(string msg, long n)
        {
            Msg("Gemas insuficientes", new[] { msg, "Você precisa de " + n + " gemas e tem " + G.S.gems + "." },
                ("Fechar", DARK, (Action)CloseModal), ("Ir à loja", CYAN, () => { CloseModal(); SetTab("loja"); }));
        }
        void OpenBuilder2()
        {
            bool active = G.Now < G.S.b2Until;
            Msg("2º Construtor", new[] { "Melhore dois prédios ao mesmo tempo durante 7 dias.",
                active ? "Ativo: faltam " + G.Dur((G.S.b2Until - G.Now) / 1000.0) + ". Contratar de novo soma mais 7 dias." : "Preço: 300 gemas." },
                ("Cancelar", DARK, (Action)CloseModal),
                ("Contratar", CYAN, () =>
                {
                    if (G.S.gems < 300) { NeedGems("O 2º construtor custa 300 gemas.", 300); return; }
                    G.S.gems -= 300; G.S.b2Until = Math.Max(G.Now, G.S.b2Until) + 7L * 86400000L; G.Save();
                    CloseModal(); Toast("2º construtor contratado!", G.Hex("#a5f3fc")); Sfx.Good();
                }));
        }
        void StartupPopups()
        {
            if (Live.NewsPending) OpenNews(true);
            else if (G.CanDaily) OpenDaily();
        }
        public void OpenNews(bool thenDaily = false)
        {
            string title = string.IsNullOrEmpty(Live.C.newsTitle) ? "Anúncio" : Live.C.newsTitle;
            string text = string.IsNullOrEmpty(Live.C.newsText) ? "Sem novidades no momento." : Live.C.newsText;
            Msg(title, new[] { text.Replace("\\n", "\n"), "Versão dos recursos " + Live.C.resourceVersion },
                ("OK", GREEN, () => { Live.MarkNewsSeen(); CloseModal(); if (thenDaily && G.CanDaily) OpenDaily(); }));
        }
        public void OpenDaily()
        {
            OpenModal("Recompensa diária", st =>
            {
                bool can = G.CanDaily; int d = G.DailyIndex();
                for (int i = 0; i < 7; i++)
                {
                    string mark = i < d ? "[ok] " : (i == d && can ? ">> " : "     ");
                    st.Label(mark + "Dia " + (i + 1) + ":  " + G.DAILY[i], 34, i == d && can ? YELLOW : (i < d ? G.Hex("#86efac") : LIGHT), i == d && can, TextAnchor.MiddleLeft);
                }
                st.Space(10);
                st.Label(can ? "Volte todo dia para não perder a sequência!" : "Já coletado hoje. Volte amanhã!", 28, GRAYT, false);
                if (can) st.Button("Coletar", GREEN, () => { var r = G.ClaimDaily(); CloseModal(); Toast("+" + r, YELLOW); Sfx.Good(); RefreshHud(); }, 120);
            });
        }
        void OpenMissions()
        {
            OpenModal("Missões diárias", st =>
            {
                G.CheckMissions();
                for (int i = 0; i < 3; i++)
                {
                    int k = i; int v = Math.Min(G.MisVal(i), G.MIS_GOAL[i]); bool done = v >= G.MIS_GOAL[i];
                    st.Label(G.MIS_TXT[i] + "   (+" + G.MIS_GEMS[i] + " gemas)", 34, Color.white, true, TextAnchor.MiddleLeft);
                    st.Bar(v / (float)G.MIS_GOAL[i], G.Hex("#22c55e"), v + "/" + G.MIS_GOAL[i]);
                    if (G.S.misClaimed[i]) st.Label("Coletado", 28, GRAYT);
                    else if (done) st.Button("Coletar " + G.MIS_GEMS[i] + " gemas", CYAN, () => { G.S.misClaimed[k] = true; G.S.gems += G.MIS_GEMS[k]; G.Save(); Sfx.Good(); RebuildModalNow(); RefreshHud(); }, 100);
                    st.Space(16);
                }
            });
        }
        void OpenMail()
        {
            if (G.S.mail) Msg("Correio", new[] { "Bem-vindo, Comandante!", "Seu presente de boas-vindas já foi coletado." }, ("Fechar", DARK, (Action)CloseModal));
            else Msg("Correio", new[] { "Bem-vindo, Comandante!", "Proteja sua base, cresça seu exército e derrote os chefões.", "Presente: 100 gemas e 2 aceleradores de 1h." },
                ("Coletar", GREEN, () => { G.S.mail = true; G.S.gems += 100; G.S.acc60 += 2; G.Save(); CloseModal(); Toast("+100 gemas e 2 aceleradores", G.Hex("#a5f3fc")); Sfx.Good(); }));
        }
        void OpenInventory()
        {
            Msg("Inventário", new[] { "Acelerador 5 min: " + G.S.acc5, "Acelerador 1 hora: " + G.S.acc60, "Soldados no exército: " + G.Num(G.S.army), "Use os aceleradores tocando num prédio em obra." },
                ("OK", DARK, (Action)CloseModal));
        }

        // ---------------- prédio ----------------
        public void OnBuildingTap(string id) { OpenBuilding(id); }
        void DoCollect(string id)
        {
            long g = G.Collect(id);
            if (g > 0) { G.Save(); Toast("+" + G.Num(g) + " " + G.ResName(G.T(id).prod), G.Hex("#fde68a")); Sfx.Play(720, .06f); RefreshHud(); }
        }
        public void OpenBuilding(string id) { OpenModal(G.T(id).name, st => BuildingPanel(st, id), true); }

        void SpeedRow(Stack st, Func<long> getEnd, long total, string label, Color col, Action<long> reduce)
        {
            long rem = getEnd() - G.Now; float prog = 1 - rem / (float)total;
            st.Label(label + "  ·  " + G.Dur(rem / 1000.0), 34, Color.white);
            st.Bar(prog, col, "");
            int gc = G.GemCost(rem);
            st.Row(110,
                (gc > 0 ? gc + " gemas" : "Grátis", gc > 0 ? CYAN : GREEN, () =>
                {
                    long r2 = getEnd() - G.Now; int c2 = G.GemCost(r2);
                    if (G.S.gems < c2) { NeedGems("Acelerar custa " + c2 + " gemas.", c2); return; }
                    G.S.gems -= c2; reduce(r2 + 1); AfterSpeed();
                }, true),
                ("5 min (" + G.S.acc5 + ")", G.Hex("#4f46e5"), () => { if (G.S.acc5 <= 0) return; G.S.acc5--; reduce(300000); AfterSpeed(); }, G.S.acc5 > 0),
                ("1 hora (" + G.S.acc60 + ")", G.Hex("#4f46e5"), () => { if (G.S.acc60 <= 0) return; G.S.acc60--; reduce(3600000); AfterSpeed(); }, G.S.acc60 > 0));
        }
        void AfterSpeed()
        {
            G.Save(); Sfx.Good();
            foreach (var m in G.Process()) Toast(m, G.Hex("#bbf7d0"));
            RebuildModalNow(); RefreshHud();
        }

        void BuildingPanel(Stack st, string id)
        {
            var S = G.S; var d = G.T(id); var inst = G.I(id); int L = G.Lv(id), next = L + 1; var up = G.UpOf(id);
            st.Label(L > 0 ? "Nível " + L : "Ainda não construído", 36, YELLOW);
            st.Label(d.desc, 30, G.Hex("#d1d5db"), false);
            string eff = "";
            if (inst.type == "qg") eff = "Nível máximo dos prédios: " + L + (L < G.BMAX ? " > " + next : "");
            else if (d.prod != null) eff = "Produção: " + G.Num(d.rate * L) + "/h" + (L < G.BMAX ? " > " + G.Num(d.rate * next) + "/h" : "");
            else if (inst.type == "armazem") eff = "Acumula " + (4 + 2 * L) + "h de produção" + (L < G.BMAX ? " > " + (4 + 2 * next) + "h" : "");
            else if (inst.type == "quartel") eff = "Capacidade de treino: +20 soldados por nível";
            st.Label(eff, 32, Color.white);

            if (d.prod != null && L > 0)
            {
                long a = G.Stored(id);
                st.Label("Acumulado: " + G.Num(a) + " / " + G.Num(G.CapOf(id)), 28, GRAYT, false);
                st.Button("Coletar", GREEN, () => { DoCollect(id); RebuildModalNow(); }, 100, a > 0, 36);
            }
            if (inst.type == "quartel" && L > 0)
            {
                st.Label("Exército: " + G.Num(S.army) + "   (+" + G.ArmyBonus + " soldados na batalha)", 30, G.Hex("#bfdbfe"));
                if (S.training) SpeedRow(st, () => G.S.train.end, S.train.total, "Treinando " + S.train.n, G.Hex("#3b82f6"), ms => G.S.train.end -= ms);
                else
                {
                    int cap = G.TrainCap;
                    st.Row(130,
                        ("Treinar 10\n" + (10 * G.FOOD_PER_SOLDIER) + " comida · " + G.Dur(10 * G.TrainSec), BLUE, () => { G.StartTrain(10); Sfx.Good(); RebuildModalNow(); }, S.food >= 10 * G.FOOD_PER_SOLDIER),
                        ("Treinar " + cap + "\n" + (cap * G.FOOD_PER_SOLDIER) + " comida · " + G.Dur(cap * G.TrainSec), BLUE, () => { G.StartTrain(cap); Sfx.Good(); RebuildModalNow(); }, S.food >= cap * G.FOOD_PER_SOLDIER));
                }
            }
            st.Line();
            if (up != null) { var u = up; SpeedRow(st, () => u.end, u.total, L > 0 ? "Melhorando" : "Construindo", G.Hex("#22c55e"), ms => u.end -= ms); return; }
            if (L >= G.BMAX) { st.Label("NÍVEL MÁXIMO", 42, YELLOW); return; }
            if (!G.Unlocked(id)) { st.Label("Terreno liberado com QG nível " + inst.req, 34, PINK); return; }
            var c = G.Cost(id, next); int t = G.BTime(id, next);
            st.Label(L > 0 ? "Melhorar para o nível " + next : "Construir", 34, Color.white);
            st.Label("Comida " + G.Num(c[0]) + "     Ferro " + G.Num(c[1]) + "     Tempo " + G.Dur(t), 30, S.food >= c[0] && S.iron >= c[1] ? LIGHT : PINK);
            if (inst.type != "qg" && next > G.Lv("qg")) { st.Label("Requer QG nível " + next, 34, PINK); return; }
            if (S.up.Count >= G.Builders)
            {
                st.Label("Todos os construtores estão ocupados", 30, PINK, false);
                if (G.Builders < 2) st.Button("Contratar 2º construtor", CYAN, OpenBuilder2, 110);
                return;
            }
            long lack = Math.Max(0, c[0] - S.food) + Math.Max(0, c[1] - S.iron);
            if (lack > 0)
            {
                int gc = (int)Math.Ceiling(lack / 20.0);
                st.Button("Completar recursos e melhorar: " + gc + " gemas", CYAN, () =>
                {
                    long lk = Math.Max(0, c[0] - G.S.food) + Math.Max(0, c[1] - G.S.iron); int g2 = (int)Math.Ceiling(lk / 20.0);
                    if (G.S.gems < g2) { NeedGems("Faltam " + G.Num(lk) + " recursos.", g2); return; }
                    G.S.gems -= g2; G.S.food = Math.Max(G.S.food, c[0]); G.S.iron = Math.Max(G.S.iron, c[1]);
                    G.StartUpgrade(id); Sfx.Good(); RebuildModalNow(); RefreshHud();
                }, 120, true, 34);
                return;
            }
            st.Button(L > 0 ? "MELHORAR" : "CONSTRUIR", GREEN, () => { G.StartUpgrade(id); Sfx.Good(); RebuildModalNow(); RefreshHud(); }, 130, true, 46);
        }

        // ================================================================
        //  ENTRAR / SAIR DA BATALHA
        // ================================================================
        public void EnterBattle()
        {
            CloseModal();
            topBar.gameObject.SetActive(false); nav.gameObject.SetActive(false); baseHud.gameObject.SetActive(false);
            if (screenPanel != null) { Destroy(screenPanel.gameObject); screenPanel = null; }
            worldLayer.gameObject.SetActive(false);
            BaseWorld.I.Show(false);
        }
        public void ExitBattle()
        {
            topBar.gameObject.SetActive(true); nav.gameObject.SetActive(true);
            BaseWorld.I.Show(true);
            SetTab("base");
        }
    }
}
