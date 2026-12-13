// =====================================================================
//  ESQUADRÃO Z - ponto de partida
//  Abre a tela de carregamento, baixa o pacote de recursos e monta o jogo.
// =====================================================================
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EsquadraoZ
{
    public class Game : MonoBehaviour
    {
        static bool hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Create();
            if (!hooked) { hooked = true; SceneManager.sceneLoaded += (s, m) => Create(); }
        }
        static void Create()
        {
            if (FindFirstObjectByType<Game>() != null) return;
            new GameObject("EsquadraoZ").AddComponent<Game>();
        }

        // reinicia o jogo depois de baixar um pacote novo (como no Last War)
        public static void Restart()
        {
            G.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Live.LoadCached();
            var ls = new LoadingScreen();
            ls.Set(.05f, "Verificando atualizações...");
            bool ok = false, changed = false;
            yield return Live.Fetch(p => ls.Set(.05f + p * .75f, "Baixando pacote de recursos... " + Mathf.RoundToInt(p * 100) + "%"),
                                    (o, c) => { ok = o; changed = c; });
            ls.SetVersion();
            ls.Set(.85f, ok ? (changed ? "Aplicando atualização..." : "Recursos atualizados") : "Sem conexão: usando recursos salvos");
            yield return new WaitForSeconds(changed ? 1.2f : .5f);
            ls.Set(.95f, "Carregando a base...");
            yield return null;
            G.Load();
            gameObject.AddComponent<BaseWorld>().Init();
            gameObject.AddComponent<MainUI>().Init();
            Store.Init();
            ls.Set(1f, "Pronto!");
            yield return new WaitForSeconds(.2f);
            ls.Close();
            StartCoroutine(CheckLoop());
        }

        // a cada 10 minutos procura um pacote novo enquanto o jogo está aberto
        IEnumerator CheckLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(600);
                bool changed = false;
                yield return Live.Fetch(null, (o, c) => changed = c);
                if (changed && MainUI.I != null)
                    MainUI.I.Msg("Atualização disponível", new[] { "Um novo pacote de recursos foi baixado. O jogo vai reiniciar para aplicar." },
                        ("Reiniciar agora", G.Hex("#16a34a"), (System.Action)Restart));
            }
        }

        void OnApplicationPause(bool p) { if (p) G.Save(); }
        void OnApplicationQuit() { G.Save(); }
    }
}
