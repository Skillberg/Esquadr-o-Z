// =====================================================================
//  ESQUADRÃO Z - dados, economia e salvamento
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace EsquadraoZ
{
    [Serializable] public class BState { public string id; public int lvl; public long last; }
    [Serializable] public class UpEntry { public string id; public long end; public long total; }
    [Serializable] public class TrainEntry { public int n; public long end; public long total; }

    [Serializable]
    public class SaveData
    {
        public int level = 1, best = 1;
        public long coins = 0, gems = 50, food = 500, iron = 500;
        public int dmg, rate, troop;
        public List<BState> b = new List<BState>();
        public List<UpEntry> up = new List<UpEntry>();
        public bool training; public TrainEntry train = new TrainEntry();
        public int army; public long b2Until;
        public int acc5 = 2, acc60 = 1;
        public int dailyDay; public string dailyLast = "";
        public string misDate = ""; public int misKills, misWins, misBuilds; public bool[] misClaimed = new bool[3];
        public long passUntil; public string passLast = "";
        public bool starter, noAds, mail; public int guide;
    }

    public class BType
    {
        public string name, prod, desc; public Color col; public int c0, c1, t0, rate;
        public BType(string name, string col, int c0, int c1, int t0, string prod, int rate, string desc)
        { this.name = name; this.col = G.Hex(col); this.c0 = c0; this.c1 = c1; this.t0 = t0; this.prod = prod; this.rate = rate; this.desc = desc; }
    }

    public class Inst
    {
        public string id, type; public int tx, ty, s, req;
        public Inst(string id, string type, int tx, int ty, int s, int req = 0)
        { this.id = id; this.type = type; this.tx = tx; this.ty = ty; this.s = s; this.req = req; }
    }

    public class GuideStep { public string text, go; public Func<bool> ok; }

    public class ShopItem { public string id, name, tag; public float price; public int gems; public bool consumable = true; }

    public static class G
    {
        public static SaveData S;
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        public static string Day(int off = 0) => DateTime.Now.AddDays(off).ToString("yyyy-M-d", CultureInfo.InvariantCulture);
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static float Rnd(float a, float b) => UnityEngine.Random.Range(a, b);
        public static int RndI(int a, int b) => UnityEngine.Random.Range(a, b + 1);

        // ---------------- prédios ----------------
        public static readonly Dictionary<string, BType> BLD = new Dictionary<string, BType>
        {
            { "qg",      new BType("QG",            "#9ca3af", 150, 150, 60, null,    0,   "Centro da base. O nível do QG é o limite dos outros prédios e libera novos terrenos.") },
            { "fazenda", new BType("Fazenda",       "#a3e635", 40,  60,  30, "food",  120, "Produz comida, usada para construir e treinar.") },
            { "mina",    new BType("Mina de Ferro", "#64748b", 60,  40,  30, "iron",  90,  "Produz ferro, usado para construir.") },
            { "mercado", new BType("Mercado",       "#f59e0b", 80,  80,  40, "coins", 50,  "Gera moedas para as melhorias da batalha.") },
            { "armazem", new BType("Armazém",       "#b45309", 100, 100, 40, null,    0,   "Aumenta quanto os produtores acumulam enquanto você está fora.") },
            { "quartel", new BType("Quartel",       "#3b82f6", 120, 80,  45, null,    0,   "Treina soldados. A cada 10 soldados, +1 no esquadrão da batalha.") },
        };

        public static readonly Inst[] INST =
        {
            new Inst("qg",       "qg",      6,  6,  3),
            new Inst("fazenda",  "fazenda", 1,  1,  2),
            new Inst("fazenda2", "fazenda", 3,  1,  2, 3),
            new Inst("fazenda3", "fazenda", 1,  3,  2, 6),
            new Inst("mina",     "mina",    11, 1,  2),
            new Inst("mina2",    "mina",    13, 1,  2, 3),
            new Inst("mina3",    "mina",    11, 3,  2, 6),
            new Inst("armazem",  "armazem", 6,  1,  2),
            new Inst("mercado",  "mercado", 1,  11, 2),
            new Inst("mercado2", "mercado", 3,  11, 2, 5),
            new Inst("quartel",  "quartel", 11, 11, 2),
            new Inst("quartel2", "quartel", 13, 11, 2, 7),
        };

        static Dictionary<string, Inst> iby;
        public static Inst I(string id)
        {
            if (iby == null) { iby = new Dictionary<string, Inst>(); foreach (var i in INST) iby[i.id] = i; }
            return iby[id];
        }
        public static BType T(string id) => BLD[I(id).type];
        public static BState B(string id)
        {
            foreach (var b in S.b) if (b.id == id) return b;
            var n = new BState { id = id }; S.b.Add(n); return n;
        }
        public static int Lv(string id) => B(id).lvl;

        // ---------------- salvar ----------------
        static string SavePath => System.IO.Path.Combine(Application.persistentDataPath, "esquadraoz_save.json");
        public static void Load()
        {
            try { if (File.Exists(SavePath)) S = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)); }
            catch (Exception e) { Debug.LogWarning(e); }
            if (S == null) S = new SaveData();
            if (S.misClaimed == null || S.misClaimed.Length < 3) S.misClaimed = new bool[3];
            if (S.train == null) S.train = new TrainEntry();
            if (S.b.Count == 0)
            {
                B("qg").lvl = 1; B("fazenda").lvl = 1; B("mina").lvl = 1;
                B("fazenda").last = Now - 2 * 3600000L; B("mina").last = Now - 2 * 3600000L;
            }
            foreach (var i in INST) B(i.id);
            CheckMissions();
        }
        public static void Save()
        {
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(S)); }
            catch (Exception e) { Debug.LogWarning(e); }
        }

        // ---------------- recursos ----------------
        public static long Get(string r)
        {
            switch (r) { case "food": return S.food; case "iron": return S.iron; case "coins": return S.coins; case "gems": return S.gems; }
            return 0;
        }
        public static void Add(string r, long v)
        {
            switch (r) { case "food": S.food += v; break; case "iron": S.iron += v; break; case "coins": S.coins += v; break; case "gems": S.gems += v; break; }
        }
        public static string ResName(string r) => r == "food" ? "comida" : r == "iron" ? "ferro" : r == "coins" ? "moedas" : "gemas";

        // ---------------- economia da base ----------------
        public const int BMAX = 15, FOOD_PER_SOLDIER = 8;
        public static int[] Cost(string id, int L)
        {
            var t = T(id); double m = Math.Pow(1.7, L - 1) * (id == "qg" ? 1.3 : 1) * Math.Max(.1, Live.C.costMult);
            return new[] { (int)Math.Round(t.c0 * m), (int)Math.Round(t.c1 * m) };
        }
        public static int BTime(string id, int L) => Math.Max(1, (int)Math.Round(T(id).t0 * Math.Pow(1.75, L - 1) * Math.Max(.05, Live.C.timeMult)));
        public static double RateOf(string id) => T(id).rate * Lv(id) * Math.Max(.1, Live.C.prodMult);
        public static int CapHours => 4 + 2 * Lv("armazem");
        public static long CapOf(string id) => (long)Math.Round(RateOf(id) * CapHours);
        public static long Stored(string id)
        {
            var b = B(id); if (b.lvl == 0 || T(id).prod == null) return 0;
            long a = (long)Math.Floor(RateOf(id) * (Now - b.last) / 3600000.0);
            return Math.Max(0, Math.Min(CapOf(id), a));
        }
        public static long Collect(string id)
        {
            long a = Stored(id); if (a <= 0) return 0;
            var b = B(id);
            if (a >= CapOf(id)) b.last = Now; else b.last += (long)(a / RateOf(id) * 3600000.0);
            Add(T(id).prod, a); return a;
        }
        public static int Builders => 1 + (Now < S.b2Until ? 1 : 0);
        public static UpEntry UpOf(string id) { foreach (var u in S.up) if (u.id == id) return u; return null; }
        public static int GemCost(long rem) => rem <= 60000 ? 0 : (int)Math.Ceiling(rem / 60000.0);
        public static int QuartelLv => Lv("quartel") + Lv("quartel2");
        public static int TrainCap => 20 * Math.Max(1, QuartelLv);
        public static double TrainSec => 6.0 / (1 + 0.2 * (Math.Max(1, Lv("quartel")) - 1));
        public static bool Unlocked(string id) => I(id).req <= Lv("qg") || Lv(id) > 0;
        public static int ArmyBonus => Math.Min(60, S.army / 10);
        public static long Power()
        {
            long p = 0;
            foreach (var i in INST) { int l = Lv(i.id); p += l * l * 120; }
            p += S.army * 8 + (S.dmg + S.rate + S.troop) * 180 + S.level * 100;
            return p;
        }
        public static bool CanAfford(string id)
        {
            int L = Lv(id), n = L + 1;
            if (L >= BMAX || UpOf(id) != null || !Unlocked(id)) return false;
            if (id != "qg" && n > Lv("qg")) return false;
            var c = Cost(id, n); return S.food >= c[0] && S.iron >= c[1];
        }
        public static void StartUpgrade(string id)
        {
            int n = Lv(id) + 1; var c = Cost(id, n); long t = BTime(id, n) * 1000L;
            if (T(id).prod != null && Lv(id) > 0) Collect(id);
            S.food -= c[0]; S.iron -= c[1];
            S.up.Add(new UpEntry { id = id, end = Now + t, total = t });
            Save();
        }
        public static void StartTrain(int n)
        {
            long f = n * FOOD_PER_SOLDIER; if (S.food < f || S.training) return;
            S.food -= f; long t = (long)(n * TrainSec * 1000);
            S.training = true; S.train = new TrainEntry { n = n, end = Now + t, total = t };
            Save();
        }
        // Conclui obras/treinos que terminaram. Devolve mensagens para avisos.
        public static List<string> Process()
        {
            var msgs = new List<string>(); long now = Now; bool ch = false;
            for (int k = S.up.Count - 1; k >= 0; k--)
            {
                var u = S.up[k];
                if (now >= u.end)
                {
                    var b = B(u.id); b.lvl++;
                    if (T(u.id).prod != null && b.lvl == 1) b.last = now;
                    CheckMissions(); S.misBuilds++;
                    msgs.Add(T(u.id).name + " nível " + b.lvl + " concluído!");
                    S.up.RemoveAt(k); ch = true;
                }
            }
            if (S.training && now >= S.train.end)
            {
                S.army += S.train.n; S.training = false;
                msgs.Add("+" + S.train.n + " soldados treinados!"); ch = true;
            }
            if (ch) Save();
            return msgs;
        }

        // ---------------- missão guia ----------------
        static List<GuideStep> guide;
        public static List<GuideStep> GUIDE
        {
            get
            {
                if (guide != null) return guide;
                guide = new List<GuideStep>
                {
                    new GuideStep { text = "Construa o Mercado", go = "mercado", ok = () => Lv("mercado") >= 1 },
                    new GuideStep { text = "Construa o Armazém", go = "armazem", ok = () => Lv("armazem") >= 1 },
                    new GuideStep { text = "Melhore o QG para o nível 2", go = "qg", ok = () => Lv("qg") >= 2 },
                    new GuideStep { text = "Construa o Quartel", go = "quartel", ok = () => Lv("quartel") >= 1 },
                    new GuideStep { text = "Treine 10 soldados", go = "quartel", ok = () => S.army >= 10 },
                    new GuideStep { text = "Melhore a Fazenda para o nível 2", go = "fazenda", ok = () => Lv("fazenda") >= 2 },
                    new GuideStep { text = "Melhore a Mina de Ferro para o nível 2", go = "mina", ok = () => Lv("mina") >= 2 },
                    new GuideStep { text = "Melhore o QG para o nível 3", go = "qg", ok = () => Lv("qg") >= 3 },
                    new GuideStep { text = "Construa a 2ª Fazenda", go = "fazenda2", ok = () => Lv("fazenda2") >= 1 },
                    new GuideStep { text = "Construa a 2ª Mina de Ferro", go = "mina2", ok = () => Lv("mina2") >= 1 },
                };
                for (int n = 4; n <= 15; n++) { int k = n; guide.Add(new GuideStep { text = "Melhore o QG para o nível " + k, go = "qg", ok = () => Lv("qg") >= k }); }
                return guide;
            }
        }

        // ---------------- missões diárias ----------------
        public static readonly string[] MIS_TXT = { "Elimine 100 zumbis", "Vença 2 fases", "Melhore 2 prédios" };
        public static readonly int[] MIS_GOAL = { 100, 2, 2 };
        public static readonly int[] MIS_GEMS = { 15, 15, 15 };
        public static int MisVal(int i) => i == 0 ? S.misKills : i == 1 ? S.misWins : S.misBuilds;
        public static void CheckMissions()
        {
            if (S.misDate != Day()) { S.misDate = Day(); S.misKills = S.misWins = S.misBuilds = 0; S.misClaimed = new bool[3]; }
        }
        public static bool MissionReady()
        {
            CheckMissions();
            for (int i = 0; i < 3; i++) if (!S.misClaimed[i] && MisVal(i) >= MIS_GOAL[i]) return true;
            return false;
        }

        // ---------------- recompensa diária ----------------
        public static readonly string[] DAILY = { "150 moedas", "20 gemas", "2 aceleradores de 1h", "300 comida e 300 ferro", "40 gemas", "1000 moedas", "100 gemas" };
        public static bool CanDaily => S.dailyLast != Day();
        public static int DailyIndex()
        {
            int d = S.dailyDay;
            if (CanDaily && S.dailyLast != Day(-1)) d = 0;
            return d;
        }
        public static string ClaimDaily()
        {
            int d = DailyIndex();
            switch (d)
            {
                case 0: S.coins += 150; break;
                case 1: S.gems += 20; break;
                case 2: S.acc60 += 2; break;
                case 3: S.food += 300; S.iron += 300; break;
                case 4: S.gems += 40; break;
                case 5: S.coins += 1000; break;
                default: S.gems += 100; break;
            }
            S.dailyDay = (d + 1) % 7; S.dailyLast = Day(); Save();
            return DAILY[d];
        }

        // ---------------- batalha ----------------
        public static double BaseDmg => 1 + 0.4 * S.dmg;
        public static double FireInterval => 0.42 / (1 + 0.18 * S.rate);
        public static int StartN => 5 + 3 * S.troop + ArmyBonus;
        public static int UpCost(int l) => (int)Math.Floor(40 * Math.Pow(1.55, l));

        // ---------------- loja (IDs iguais aos da Play Console) ----------------
        public static readonly ShopItem[] PRODUCTS =
        {
            new ShopItem { id = "gems_80",      name = "80 gemas",            price = 4.90f,  gems = 80,   tag = "" },
            new ShopItem { id = "gems_500",     name = "500 gemas",           price = 24.90f, gems = 500,  tag = "+20%" },
            new ShopItem { id = "gems_1200",    name = "1.200 gemas",         price = 49.90f, gems = 1200, tag = "+45%" },
            new ShopItem { id = "gems_2600",    name = "2.600 gemas",         price = 99.90f, gems = 2600, tag = "MELHOR VALOR" },
            new ShopItem { id = "starter_pack", name = "Oferta de Iniciante", price = 9.90f,  consumable = false },
            new ShopItem { id = "monthly_pass", name = "Passe Mensal",        price = 19.90f },
            new ShopItem { id = "no_ads",       name = "Sem Anúncios",        price = 14.90f, consumable = false },
        };
        public static ShopItem P(string id) { foreach (var p in PRODUCTS) if (p.id == id) return p; return null; }
        public static bool PassActive => Now < S.passUntil;
        public static string Grant(string id)
        {
            string msg = "";
            var p = P(id);
            if (p != null && p.gems > 0) { int gg = p.gems * (100 + Math.Max(0, Live.C.gemBonusPct)) / 100; S.gems += gg; msg = "+" + gg + " gemas"; }
            else if (id == "starter_pack")
            {
                if (S.starter) return "";
                S.gems += 300; S.coins += 3000; S.acc60 += 5; S.starter = true;
                msg = "+300 gemas, +3000 moedas e 5 aceleradores de 1h";
            }
            else if (id == "monthly_pass")
            {
                S.gems += 300; S.passUntil = Math.Max(Now, S.passUntil) + 30L * 86400000L;
                msg = "+300 gemas agora e 60 gemas por dia durante 30 dias";
            }
            else if (id == "no_ads")
            {
                if (S.noAds) return "";
                S.noAds = true; msg = "Recompensas de anúncio sem precisar assistir";
            }
            Save();
            return msg;
        }

        // ---------------- formatação ----------------
        public static string Brl(float v) => "R$ " + v.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
        public static string Num(long n)
        {
            if (n >= 1000000) return (n / 1e6).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + "M";
            if (n >= 10000) return (n / 1e3).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + "K";
            return n.ToString(CultureInfo.InvariantCulture);
        }
        public static string Dur(double s)
        {
            long x = (long)Math.Ceiling(Math.Max(0, s));
            if (x < 60) return x + "s";
            if (x < 3600) return (x / 60) + "m " + (x % 60) + "s";
            return (x / 3600) + "h " + (x % 3600 / 60) + "m";
        }
    }
}
