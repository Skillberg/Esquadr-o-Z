// =====================================================================
//  ESQUADRÃO Z - pacote de recursos baixado ao abrir o jogo
//  O arquivo live/config.json do GitHub controla balanceamento, eventos,
//  anúncios e bônus da loja, sem precisar instalar um APK novo.
// =====================================================================
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace EsquadraoZ
{
    [Serializable]
    public class LiveConfig
    {
        public int resourceVersion = 0;
        public string newsTitle = "";
        public string newsText = "";
        public float costMult = 1f;      // custo das construções
        public float timeMult = 1f;      // tempo das construções
        public float prodMult = 1f;      // produção de recursos
        public float enemyMult = 1f;     // vida dos zumbis e do chefão
        public int gemBonusPct = 0;      // bônus de gemas nas compras (evento)
        public string eventBanner = "";  // faixa de evento na loja
    }

    public static class Live
    {
        public const string APP_VERSION = "0.1.0";
        const string URL = "https://raw.githubusercontent.com/Skillberg/esquadr-o-z/main/live/config.json";
        const string KEY = "ez_live_cfg";
        public static LiveConfig C = new LiveConfig();

        public static void LoadCached()
        {
            try
            {
                var s = PlayerPrefs.GetString(KEY, "");
                if (!string.IsNullOrEmpty(s)) C = JsonUtility.FromJson<LiveConfig>(s) ?? new LiveConfig();
            }
            catch { C = new LiveConfig(); }
        }

        // baixa o pacote; done(true) quando a versão mudou
        public static IEnumerator Fetch(Action<float> progress, Action<bool, bool> done)
        {
            using (var req = UnityWebRequest.Get(URL + "?t=" + DateTime.UtcNow.Ticks))
            {
                req.timeout = 10;
                var op = req.SendWebRequest();
                while (!op.isDone) { progress?.Invoke(req.downloadProgress); yield return null; }
                if (req.result != UnityWebRequest.Result.Success) { done?.Invoke(false, false); yield break; }
                LiveConfig n = null;
                try { n = JsonUtility.FromJson<LiveConfig>(req.downloadHandler.text); } catch { }
                if (n == null) { done?.Invoke(false, false); yield break; }
                bool changed = n.resourceVersion != C.resourceVersion;
                C = n;
                PlayerPrefs.SetString(KEY, req.downloadHandler.text); PlayerPrefs.Save();
                done?.Invoke(true, changed);
            }
        }

        public static bool NewsPending => !string.IsNullOrEmpty(C.newsText) && PlayerPrefs.GetInt("ez_news_seen", -1) != C.resourceVersion;
        public static void MarkNewsSeen() { PlayerPrefs.SetInt("ez_news_seen", C.resourceVersion); PlayerPrefs.Save(); }
    }

    // Tela de carregamento com barra de "baixando atualização"
    public class LoadingScreen
    {
        GameObject root; RectTransform fill; Text status, ver;

        public LoadingScreen()
        {
            root = new GameObject("Carregando");
            var cv = root.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 100;
            var sc = root.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 1920); sc.matchWidthOrHeight = Screen.height >= Screen.width * 1.7f ? 0 : 1;
            var rt = (RectTransform)root.transform;
            var bg = U.Img(rt, G.Hex("#0f172a"), false); bg.rectTransform.Fill();
            var title = U.Txt(rt, "ESQUADRÃO Z", 110, Color.white).Shadow(); title.rectTransform.Center(1000, 160); title.rectTransform.anchoredPosition = new Vector2(0, 260);
            var sub = U.Txt(rt, "Sobreviva. Construa. Domine.", 40, G.Hex("#93c5fd"), TextAnchor.MiddleCenter, false); sub.rectTransform.Center(1000, 70); sub.rectTransform.anchoredPosition = new Vector2(0, 160);
            var barBg = U.Img(rt, G.Hex("#1f2937")); barBg.rectTransform.anchorMin = barBg.rectTransform.anchorMax = new Vector2(.5f, 0); barBg.rectTransform.pivot = new Vector2(.5f, 0);
            barBg.rectTransform.sizeDelta = new Vector2(940, 56); barBg.rectTransform.anchoredPosition = new Vector2(0, 260);
            var f = U.Img(barBg.transform, G.Hex("#22c55e")); fill = f.rectTransform; fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(.02f, 1); fill.offsetMin = new Vector2(4, 4); fill.offsetMax = new Vector2(-4, -4);
            status = U.Txt(rt, "Verificando atualizações...", 36, Color.white); status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(.5f, 0);
            status.rectTransform.pivot = new Vector2(.5f, 0); status.rectTransform.sizeDelta = new Vector2(1000, 60); status.rectTransform.anchoredPosition = new Vector2(0, 330);
            ver = U.Txt(rt, "", 26, G.Hex("#9ca3af"), TextAnchor.MiddleCenter, false); ver.rectTransform.anchorMin = ver.rectTransform.anchorMax = new Vector2(.5f, 0);
            ver.rectTransform.pivot = new Vector2(.5f, 0); ver.rectTransform.sizeDelta = new Vector2(1000, 50); ver.rectTransform.anchoredPosition = new Vector2(0, 190);
            var tip = U.Txt(rt, TIPS[UnityEngine.Random.Range(0, TIPS.Length)], 30, G.Hex("#fde68a")); tip.rectTransform.anchorMin = tip.rectTransform.anchorMax = new Vector2(.5f, 0);
            tip.rectTransform.pivot = new Vector2(.5f, 0); tip.rectTransform.sizeDelta = new Vector2(1000, 90); tip.rectTransform.anchoredPosition = new Vector2(0, 70);
            SetVersion();
        }
        static readonly string[] TIPS = {
            "Dica: melhore o QG para liberar novos terrenos.",
            "Dica: colete a recompensa diária todo dia para não perder a sequência.",
            "Dica: atire nos portais azuis para aumentar o valor deles.",
            "Dica: treine soldados no Quartel para começar a batalha mais forte.",
            "Dica: o Armazém guarda mais recursos enquanto você está fora.",
        };
        public void SetVersion() { ver.text = "Versão do app " + Live.APP_VERSION + "   ·   Versão dos recursos " + Live.C.resourceVersion; }
        public void Set(float p, string s) { fill.anchorMax = new Vector2(Mathf.Clamp(p, .02f, 1), 1); if (s != null) status.text = s; }
        public void Close() { if (root != null) UnityEngine.Object.Destroy(root); }
    }
}
