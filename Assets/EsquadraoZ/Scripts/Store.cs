// =====================================================================
//  ESQUADRÃO Z - loja (Google Play via Unity IAP) e anúncios
//
//  Sem o pacote "In-App Purchasing" instalado, a loja roda em MODO TESTE.
//  Com o pacote 4.x instalado (o Unity cria o símbolo UNITY_PURCHASING),
//  as compras passam pelo Google Play de verdade.
// =====================================================================
using System;
using UnityEngine;
#if UNITY_PURCHASING
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using Unity.Services.Core;
#endif

namespace EsquadraoZ
{
    public static class Store
    {
        public static bool IsReal
        {
            get
            {
#if UNITY_PURCHASING
                return IAP.Ready;
#else
                return false;
#endif
            }
        }

        public static void Init()
        {
#if UNITY_PURCHASING
            IAP.Init();
#endif
        }

        public static void Buy(string id, Action<bool> done)
        {
#if UNITY_PURCHASING
            if (IAP.Ready) { IAP.Buy(id, done); return; }
#endif
            var p = G.P(id);
            MainUI.I.Msg("Compra de TESTE",
                new[] { p.name, "Preço: " + G.Brl(p.price), "Nada será cobrado. No app publicado, aqui abre o pagamento do Google Play." },
                ("Cancelar", G.Hex("#374151"), () => { MainUI.I.CloseModal(); done(false); }),
                ("Confirmar", G.Hex("#16a34a"), () => { MainUI.I.CloseModal(); done(true); }));
        }

        // Anúncio premiado. Para anúncios reais, ligar aqui o AdMob ou o LevelPlay.
        public static void ShowRewarded(Action<bool> done)
        {
            if (G.S.noAds) { done(true); return; }
            MainUI.I.AdTest(done);
        }
    }

#if UNITY_PURCHASING
    public class IAP : IDetailedStoreListener
    {
        static IAP inst; static IStoreController ctrl; static Action<bool> cb; static string cbId;
        public static bool Ready => ctrl != null;

        public static async void Init()
        {
            try { await UnityServices.InitializeAsync(); } catch (Exception e) { Debug.LogWarning("UGS: " + e.Message); }
            var b = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            foreach (var p in G.PRODUCTS) b.AddProduct(p.id, p.consumable ? ProductType.Consumable : ProductType.NonConsumable);
            inst = new IAP();
            UnityPurchasing.Initialize(inst, b);
        }

        public static void Buy(string id, Action<bool> done) { cb = done; cbId = id; ctrl.InitiatePurchase(id); }

        public void OnInitialized(IStoreController c, IExtensionProvider e)
        {
            ctrl = c;
            foreach (var p in c.products.all)
            {
                if (p.definition.type != ProductType.NonConsumable || !p.hasReceipt) continue;
                if (p.definition.id == "no_ads") G.S.noAds = true;
                if (p.definition.id == "starter_pack") G.S.starter = true;
            }
            G.Save();
        }
        public void OnInitializeFailed(InitializationFailureReason r) { Debug.LogWarning("IAP: " + r); }
        public void OnInitializeFailed(InitializationFailureReason r, string m) { Debug.LogWarning("IAP: " + r + " " + m); }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs a)
        {
            string id = a.purchasedProduct.definition.id;
            if (cb != null && cbId == id) { var f = cb; cb = null; f(true); }
            else
            {
                var msg = G.Grant(id); // compra concluída fora da tela (ex.: pagamento pendente)
                if (MainUI.I != null && msg != "") MainUI.I.Toast(msg, Color.white);
            }
            return PurchaseProcessingResult.Complete;
        }
        public void OnPurchaseFailed(UnityEngine.Purchasing.Product p, PurchaseFailureReason r) { Fail(); }
        public void OnPurchaseFailed(UnityEngine.Purchasing.Product p, PurchaseFailureDescription d) { Fail(); }
        static void Fail() { if (cb != null) { var f = cb; cb = null; f(false); } }
    }
#endif
}
