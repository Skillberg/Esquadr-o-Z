// =====================================================================
//  ESQUADRÃO Z - base 3D isométrica (câmera, prédios, toques)
//  Modelos 3D: coloque arquivos em Assets/EsquadraoZ/Resources/EsquadraoZ/<tipo>/
//  (tipos: qg, fazenda, mina, mercado, armazem, quartel, arvore, tanque).
//  Sem modelos, o jogo desenha prédios simples com blocos.
// =====================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EsquadraoZ
{
    public class BuildingRef : MonoBehaviour { public string id; }

    public class BaseWorld : MonoBehaviour
    {
        public static BaseWorld I;
        public Camera cam; public Transform root;
        public Vector3 target = new Vector3(8, 0, 8); public float size = 7f;
        public bool inputEnabled = true;
        public readonly Dictionary<string, GameObject> objs = new Dictionary<string, GameObject>();
        public readonly Dictionary<string, float> heights = new Dictionary<string, float>();
        readonly Dictionary<string, int> shown = new Dictionary<string, int>();
        readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        Material baseMat; Transform rotor;
        Vector2 downPos, lastPos; bool pressing, dragging, downOverUI; float lastPinch;
        const float PITCH = 35f, YAW = 225f;

        public void Init()
        {
            I = this;
            cam = Camera.main;
            if (cam == null) { var c = new GameObject("Main Camera"); cam = c.AddComponent<Camera>(); c.tag = "MainCamera"; }
            if (FindFirstObjectByType<Light>() == null)
            {
                var l = new GameObject("Sol").AddComponent<Light>(); l.type = LightType.Directional;
                l.transform.rotation = Quaternion.Euler(50, -30, 0); l.intensity = 1.1f; l.shadows = LightShadows.Soft;
            }
            root = new GameObject("Base").transform;
            BuildStatic();
            SetupCam();
            Sync();
        }

        public void SetupCam()
        {
            cam.orthographic = true; cam.orthographicSize = size;
            cam.transform.rotation = Quaternion.Euler(PITCH, YAW, 0);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = G.Hex("#a8936b");
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 300;
            PlaceCam();
        }
        void PlaceCam() { cam.transform.position = target - cam.transform.forward * 60f; }

        public void Show(bool v) { root.gameObject.SetActive(v); inputEnabled = v; if (v) SetupCam(); }

        // ---------------- materiais e formas ----------------
        public Material M(Color c)
        {
            if (mats.TryGetValue(c, out var m)) return m;
            if (baseMat == null)
            {
                // shader simples e leve, incluído na compilação pelo BuildSetup
                Shader sh = null;
                foreach (var name in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit",
                                             "Legacy Shaders/Diffuse", "Mobile/Diffuse", "Standard", "Unlit/Color" })
                {
                    var cand = Shader.Find(name);
                    if (cand != null && cand.isSupported) { sh = cand; break; }
                }
                if (sh != null) baseMat = new Material(sh);
                else
                {
                    var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    baseMat = t.GetComponent<Renderer>().sharedMaterial; Destroy(t);
                }
            }
            m = new Material(baseMat); m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            mats[c] = m; return m;
        }
        public GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, string col, float rotY = 0, float rotZ = 0)
        {
            var g = GameObject.CreatePrimitive(t);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            g.transform.localRotation = Quaternion.Euler(0, rotY, rotZ);
            g.GetComponent<Renderer>().sharedMaterial = M(G.Hex(col));
            var cl = g.GetComponent<Collider>(); if (cl) Destroy(cl);
            return g;
        }

        // ---------------- cenário fixo ----------------
        void BuildStatic()
        {
            var s = new GameObject("Cenario").transform; s.SetParent(root, false);
            P(PrimitiveType.Cube, s, new Vector3(8, -0.25f, 8), new Vector3(17, 0.5f, 17), "#d9c59c");
            P(PrimitiveType.Cube, s, new Vector3(8, -0.6f, 8), new Vector3(40, 0.4f, 40), "#b49d72");
            foreach (int k in new[] { 5, 10 })
            {
                P(PrimitiveType.Cube, s, new Vector3(k + .5f, 0.01f, 8), new Vector3(1, 0.02f, 14), "#8b8f96");
                P(PrimitiveType.Cube, s, new Vector3(8, 0.012f, k + .5f), new Vector3(14, 0.02f, 1), "#8b8f96");
                for (int d = 1; d < 15; d += 2)
                {
                    P(PrimitiveType.Cube, s, new Vector3(k + .5f, 0.03f, d + .5f), new Vector3(.08f, .01f, .6f), "#f5f5f5");
                    P(PrimitiveType.Cube, s, new Vector3(d + .5f, 0.03f, k + .5f), new Vector3(.6f, .01f, .08f), "#f5f5f5");
                }
            }
            // cerca
            P(PrimitiveType.Cube, s, new Vector3(8, .2f, 0), new Vector3(16, .4f, .12f), "#7c5a32");
            P(PrimitiveType.Cube, s, new Vector3(8, .2f, 16), new Vector3(16, .4f, .12f), "#7c5a32");
            P(PrimitiveType.Cube, s, new Vector3(0, .2f, 8), new Vector3(.12f, .4f, 16), "#7c5a32");
            P(PrimitiveType.Cube, s, new Vector3(16, .2f, 8), new Vector3(.12f, .4f, 16), "#7c5a32");
            // árvores na borda
            for (int i = 0; i < 16; i++)
            {
                if (i % 2 == 0) Tree(s, .5f, i + .5f);
                else Tree(s, 15.5f, i + .5f);
                if (i % 3 == 0 && i > 0 && i < 15) Tree(s, i + .5f, 15.5f);
            }
            Tree(s, 8.5f, 14.5f); Tree(s, 14.5f, 8.5f); Tree(s, 2.5f, 8.5f); Tree(s, 13.5f, 14.5f);
            Tank(s, 11.5f, 7.5f, 30); Tank(s, 12.5f, 8.6f, 10); Tank(s, 3.5f, 7.5f, -40);
            // heliponto com helicóptero
            P(PrimitiveType.Cylinder, s, new Vector3(8, .02f, 12), new Vector3(1.8f, .02f, 1.8f), "#4b5563");
            P(PrimitiveType.Cylinder, s, new Vector3(8, .03f, 12), new Vector3(1.4f, .02f, 1.4f), "#facc15");
            P(PrimitiveType.Cylinder, s, new Vector3(8, .04f, 12), new Vector3(1.2f, .02f, 1.2f), "#4b5563");
            P(PrimitiveType.Sphere, s, new Vector3(8, .45f, 12), new Vector3(1.0f, .55f, .55f), "#3f6b8a");
            P(PrimitiveType.Cube, s, new Vector3(8.8f, .5f, 12), new Vector3(.9f, .12f, .12f), "#3f6b8a");
            rotor = P(PrimitiveType.Cube, s, new Vector3(8, .78f, 12), new Vector3(2.2f, .03f, .1f), "#1f2937").transform;
            // bandeira
            P(PrimitiveType.Cylinder, s, new Vector3(9.5f, 1f, 4.5f), new Vector3(.06f, 1f, .06f), "#e5e7eb");
            P(PrimitiveType.Cube, s, new Vector3(9.5f, 1.75f, 4.85f), new Vector3(.04f, .4f, .65f), "#16a34a");
            // caixas
            P(PrimitiveType.Cube, s, new Vector3(8.3f, .2f, 2.3f), new Vector3(.4f, .4f, .4f), "#a16207");
            P(PrimitiveType.Cube, s, new Vector3(8.75f, .2f, 2.4f), new Vector3(.4f, .4f, .4f), "#92400e");
            P(PrimitiveType.Cube, s, new Vector3(8.5f, .6f, 2.35f), new Vector3(.4f, .4f, .4f), "#b45309");
        }
        void Tree(Transform p, float x, float z)
        {
            var m = LoadModel("arvore");
            if (m != null) { var t = new GameObject("arvore").transform; t.SetParent(p, false); t.localPosition = new Vector3(x, 0, z); FitModel(m, t, .9f); return; }
            P(PrimitiveType.Cylinder, p, new Vector3(x, .3f, z), new Vector3(.12f, .3f, .12f), "#7c4a1e");
            P(PrimitiveType.Sphere, p, new Vector3(x, .85f, z), new Vector3(.75f, .75f, .75f), "#3f7d2b");
            P(PrimitiveType.Sphere, p, new Vector3(x + .15f, 1.1f, z - .1f), new Vector3(.45f, .45f, .45f), "#5aa83e");
        }
        void Tank(Transform p, float x, float z, float rot)
        {
            var t = new GameObject("tanque").transform; t.SetParent(p, false); t.localPosition = new Vector3(x, 0, z); t.localRotation = Quaternion.Euler(0, rot, 0);
            var m = LoadModel("tanque");
            if (m != null) { FitModel(m, t, .9f); return; }
            P(PrimitiveType.Cube, t, new Vector3(0, .15f, 0), new Vector3(.8f, .25f, .5f), "#4b6b3a");
            P(PrimitiveType.Cube, t, new Vector3(0, .35f, 0), new Vector3(.38f, .18f, .34f), "#5b7f47");
            P(PrimitiveType.Cylinder, t, new Vector3(.38f, .37f, 0), new Vector3(.07f, .25f, .07f), "#2f4424", 0, 90);
        }

        // ---------------- prédios ----------------
        GameObject LoadModel(string type)
        {
            var arr = Resources.LoadAll<GameObject>("EsquadraoZ/" + type);
            return arr != null && arr.Length > 0 ? arr[0] : null;
        }
        float FitModel(GameObject prefab, Transform parent, float s)
        {
            var g = Instantiate(prefab, parent);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return 1f;
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float k = s / Mathf.Max(b.size.x, b.size.z, 0.01f);
            g.transform.localScale = Vector3.one * k;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            g.transform.position += parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            return b.size.y;
        }

        public void Sync()
        {
            foreach (var i in G.INST)
            {
                int key = G.Lv(i.id) * 10 + (G.Unlocked(i.id) ? 1 : 0);
                if (!shown.TryGetValue(i.id, out var k) || k != key)
                {
                    if (objs.TryGetValue(i.id, out var o)) Destroy(o);
                    BuildBuilding(i); shown[i.id] = key;
                }
            }
        }

        void BuildBuilding(Inst i)
        {
            var go = new GameObject(i.id); var t = go.transform; t.SetParent(root, false);
            float s = i.s; t.localPosition = new Vector3(i.tx + s / 2f, 0, i.ty + s / 2f);
            int L = G.Lv(i.id); float h;
            if (L == 0)
            {
                P(PrimitiveType.Cube, t, new Vector3(0, .03f, 0), new Vector3(s * .85f, .06f, s * .85f), G.Unlocked(i.id) ? "#efe2c2" : "#9b8b6c");
                h = .25f;
            }
            else
            {
                var model = LoadModel(i.type);
                h = model != null ? FitModel(model, t, s * .9f) : Proc(i.type, t, s, L);
            }
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, Mathf.Max(h, .3f) / 2, 0); bc.size = new Vector3(s * .92f, Mathf.Max(h, .3f), s * .92f);
            go.AddComponent<BuildingRef>().id = i.id;
            heights[i.id] = h; objs[i.id] = go;
        }

        // prédios desenhados com blocos (usados quando não há modelo 3D)
        float Proc(string type, Transform t, float s, int L)
        {
            float g = 1 + 0.05f * Mathf.Min(L, 15);
            switch (type)
            {
                case "qg":
                {
                    float h1 = .9f * g;
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 / 2, 0), new Vector3(s * .82f, h1, s * .82f), "#9ca3af");
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 + .3f, 0), new Vector3(s * .5f, .6f, s * .5f), "#b91c1c");
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 + .72f, 0), new Vector3(s * .42f, .3f, s * .42f), "#7f1d1d", 45);
                    for (int k = -1; k <= 1; k++)
                    {
                        P(PrimitiveType.Cube, t, new Vector3(s * .411f, h1 * .55f, k * .55f), new Vector3(.02f, .22f, .25f), "#fde68a");
                        P(PrimitiveType.Cube, t, new Vector3(k * .55f, h1 * .55f, s * .411f), new Vector3(.25f, .22f, .02f), "#fcd34d");
                    }
                    P(PrimitiveType.Cylinder, t, new Vector3(0, h1 + 1.3f, 0), new Vector3(.05f, .5f, .05f), "#e5e7eb");
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 + 1.62f, .3f), new Vector3(.03f, .3f, .55f), "#ef4444");
                    return h1 + 1.8f;
                }
                case "fazenda":
                {
                    P(PrimitiveType.Cube, t, new Vector3(0, .05f, 0), new Vector3(s * .9f, .1f, s * .9f), "#8b5a2b");
                    for (int k = 0; k < 4; k++)
                        P(PrimitiveType.Cube, t, new Vector3(-.55f + k * .34f, .14f + .02f * g, .15f), new Vector3(.18f, .1f + .04f * g, s * .6f), k % 2 == 0 ? "#facc15" : "#eab308");
                    P(PrimitiveType.Cube, t, new Vector3(-.45f, .35f, -.5f), new Vector3(.6f, .5f * g, .55f), "#b91c1c");
                    P(PrimitiveType.Cube, t, new Vector3(-.45f, .35f + .25f * g + .1f, -.5f), new Vector3(.45f, .2f, .45f), "#7f1d1d", 45);
                    return .9f * g;
                }
                case "mina":
                {
                    float h1 = .7f * g;
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 / 2, 0), new Vector3(s * .8f, h1, s * .8f), "#64748b");
                    P(PrimitiveType.Cylinder, t, new Vector3(-.4f, h1 + .35f, -.4f), new Vector3(.25f, .35f, .25f), "#475569");
                    P(PrimitiveType.Sphere, t, new Vector3(.4f, h1 + .12f, .4f), new Vector3(.35f, .25f, .35f), "#94a3b8");
                    P(PrimitiveType.Sphere, t, new Vector3(.15f, h1 + .1f, .5f), new Vector3(.25f, .2f, .25f), "#cbd5e1");
                    return h1 + .8f;
                }
                case "mercado":
                {
                    float h1 = .7f * g;
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 / 2, 0), new Vector3(s * .8f, h1, s * .8f), "#fbbf24");
                    for (int k = 0; k < 6; k++)
                    {
                        P(PrimitiveType.Cube, t, new Vector3(-.7f + k * .28f, h1 * .75f, s * .45f), new Vector3(.14f, .06f, .3f), k % 2 == 0 ? "#dc2626" : "#ffffff");
                        P(PrimitiveType.Cube, t, new Vector3(s * .45f, h1 * .75f, -.7f + k * .28f), new Vector3(.3f, .06f, .14f), k % 2 == 0 ? "#dc2626" : "#ffffff");
                    }
                    for (int k = 0; k < 3; k++) P(PrimitiveType.Cylinder, t, new Vector3(0, h1 + .04f + k * .07f, 0), new Vector3(.3f, .03f, .3f), "#facc15");
                    return h1 + .3f;
                }
                case "armazem":
                {
                    float h1 = .8f * g;
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 / 2, 0), new Vector3(s * .8f, h1, s * .8f), "#b45309");
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 + .15f, 0), new Vector3(s * .58f, .3f, s * .58f), "#78350f", 45);
                    P(PrimitiveType.Cube, t, new Vector3(s * .401f, .3f, 0), new Vector3(.02f, .5f, .5f), "#422006");
                    return h1 + .4f;
                }
                default: // quartel
                {
                    float h1 = .6f * g;
                    P(PrimitiveType.Cube, t, new Vector3(0, h1 / 2, 0), new Vector3(s * .85f, h1, s * .85f), "#2563eb");
                    P(PrimitiveType.Cube, t, new Vector3(-.35f, h1, 0), new Vector3(.5f, .5f, s * .7f), "#e5e7eb", 0, 45);
                    P(PrimitiveType.Cube, t, new Vector3(.35f, h1, 0), new Vector3(.5f, .5f, s * .7f), "#d1d5db", 0, 45);
                    return h1 + .4f;
                }
            }
        }

        // ---------------- entrada (arrastar, zoom, tocar) ----------------
        void Update()
        {
            Sync();
            if (rotor != null) rotor.Rotate(0, 900 * Time.deltaTime, 0);
            if (!inputEnabled || !root.gameObject.activeSelf) return;
            if (MainUI.I != null && MainUI.I.ModalOpen) { pressing = false; return; }
            HandleInput();
            PlaceCam();
        }

        void HandleInput()
        {
            int tc = Input.touchCount;
            if (tc >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float d = Vector2.Distance(a.position, b.position);
                if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began) lastPinch = d;
                else { size = Mathf.Clamp(size - (d - lastPinch) * 0.012f, 4f, 11f); cam.orthographicSize = size; lastPinch = d; }
                dragging = true; return;
            }
            bool down, held, up; Vector2 pos; int fid = -1;
            if (tc == 1)
            {
                var t = Input.GetTouch(0); pos = t.position; fid = t.fingerId;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = !down && !up;
            }
            else
            {
                pos = Input.mousePosition;
                down = Input.GetMouseButtonDown(0); up = Input.GetMouseButtonUp(0); held = Input.GetMouseButton(0) && !down;
                float sc = Input.mouseScrollDelta.y;
                if (sc != 0) { size = Mathf.Clamp(size - sc * 0.7f, 4f, 11f); cam.orthographicSize = size; }
            }
            if (down)
            {
                pressing = true; dragging = false; downPos = lastPos = pos;
                downOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fid);
            }
            if (!pressing) return;
            if (held && !downOverUI)
            {
                if ((pos - downPos).magnitude > 18) dragging = true;
                if (dragging) Pan(pos - lastPos);
                lastPos = pos;
            }
            if (up)
            {
                pressing = false;
                if (!dragging && !downOverUI) Tap(pos);
            }
        }

        void Pan(Vector2 d)
        {
            float k = 2f * size / Screen.height;
            Vector3 r = cam.transform.right; r.y = 0; r.Normalize();
            Vector3 f = cam.transform.forward; f.y = 0; f.Normalize();
            target -= (r * d.x + f * d.y / Mathf.Sin(PITCH * Mathf.Deg2Rad)) * k;
            target.x = Mathf.Clamp(target.x, 0, 16); target.z = Mathf.Clamp(target.z, 0, 16);
        }

        void Tap(Vector2 p)
        {
            var ray = cam.ScreenPointToRay(p);
            if (Physics.Raycast(ray, out var hit, 500f))
            {
                var br = hit.collider.GetComponentInParent<BuildingRef>();
                if (br != null && MainUI.I != null) MainUI.I.OnBuildingTap(br.id);
            }
        }

        public void Focus(string id)
        {
            var i = G.I(id); target = new Vector3(i.tx + i.s / 2f, 0, i.ty + i.s / 2f); PlaceCam();
        }

        public Vector3 ScreenOf(string id, float yOff)
        {
            if (!objs.TryGetValue(id, out var o)) return new Vector3(-9999, -9999, -1);
            return cam.WorldToScreenPoint(o.transform.position + Vector3.up * yOff);
        }
    }
}
