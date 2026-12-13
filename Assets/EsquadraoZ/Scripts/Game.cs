// =====================================================================
//  ESQUADRÃO Z - ponto de partida
//  Este script se inicia sozinho ao apertar Play: não precisa montar cena.
// =====================================================================
using UnityEngine;

namespace EsquadraoZ
{
    public class Game : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Game>() != null) return;
            new GameObject("EsquadraoZ").AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            G.Load();
            gameObject.AddComponent<BaseWorld>().Init();
            gameObject.AddComponent<MainUI>().Init();
            Store.Init();
        }

        void OnApplicationPause(bool p) { if (p) G.Save(); }
        void OnApplicationQuit() { G.Save(); }
    }
}
