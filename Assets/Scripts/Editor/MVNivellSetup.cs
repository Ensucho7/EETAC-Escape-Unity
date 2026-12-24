using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using EETAC;

// Eina d'editor: crea l'aula de Mecànica de vol i connecta MVVolPuzzle automàticament.
// Només actua sobre Assets/Scenes/Nivel1_MV.unity; no toca cap altra escena.
public static class MVNivellSetup
{
    const string Escena = "Assets/Scenes/Nivel1_MV.unity";
    const string Materials = "Assets/Edifici/Materials/";

    static Font font;

    [MenuItem("EETAC/Crear Nivell 1 MV")]
    public static void CrearNivell()
    {
        Scene escena = EditorSceneManager.GetActiveScene();
        if (escena.path != Escena)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            escena = EditorSceneManager.OpenScene(Escena, OpenSceneMode.Single);
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Esborra objectes generats en execucions anteriors per poder repetir el menú.
        foreach (GameObject arrel in escena.GetRootGameObjects())
            if (arrel.name.StartsWith("MV_")) Object.DestroyImmediate(arrel);

        GameObject aula = new GameObject("MV_Aula");
        Cub(aula.transform, "Terra", new Vector3(0, -0.1f, 0), new Vector3(8.2f, 0.2f, 7.2f), "TerraPolit");
        Cub(aula.transform, "Sostre", new Vector3(0, 3.3f, 0), new Vector3(8.2f, 0.2f, 7.2f), "Sostre");
        Cub(aula.transform, "ParetNord", new Vector3(0, 1.6f, 3.5f), new Vector3(8.2f, 3.2f, 0.2f), "Guix");
        Cub(aula.transform, "ParetSud", new Vector3(0, 1.6f, -3.5f), new Vector3(8.2f, 3.2f, 0.2f), "Guix");
        Cub(aula.transform, "ParetOest", new Vector3(-4f, 1.6f, 0), new Vector3(0.2f, 3.2f, 7.2f), "Guix");
        Cub(aula.transform, "ParetEst", new Vector3(4f, 1.6f, 0), new Vector3(0.2f, 3.2f, 7.2f), "Guix");

        // Pissarra i taula del professor.
        Cub(aula.transform, "Pissarra", new Vector3(-0.6f, 1.85f, 3.37f), new Vector3(4.2f, 1.5f, 0.08f), "GuixVerd");
        Cub(aula.transform, "Taula_Tapa", new Vector3(0f, 0.78f, 2.2f), new Vector3(2.4f, 0.08f, 0.9f), "Roure");
        Cub(aula.transform, "Taula_PotaEsq", new Vector3(-1.05f, 0.38f, 2.2f), new Vector3(0.1f, 0.76f, 0.75f), "Acer");
        Cub(aula.transform, "Taula_PotaDreta", new Vector3(1.05f, 0.38f, 2.2f), new Vector3(0.1f, 0.76f, 0.75f), "Acer");

        // Porta de l'aula i fragment de recompensa.
        GameObject porta = Cub(aula.transform, "MV_Porta", new Vector3(3.86f, 1.1f, 1.0f), new Vector3(0.12f, 2.2f, 1.1f), "Roure");
        GameObject fragment = Cub(aula.transform, "MV_FragmentMV", new Vector3(0f, 1.02f, 2.2f), new Vector3(0.35f, 0.35f, 0.35f), "Verd");

        // Pistes a la paret (Canvas World Space).
        Pissarra(aula.transform);
        PosterStall(aula.transform);

        // Panell de control a pantalla (Canvas Screen Space Overlay).
        Transform panell = CreaCanvasPantalla();
        Slider sliderV = CreaSlider(panell, "SliderVelocitat", 80f);
        Slider sliderA = CreaSlider(panell, "SliderAngle", -25f);
        Button boto = CreaBoto(panell, "BotoProva", "Prova de vol", -95f);
        Text estat = CreaText(panell, "TextEstat",
            "Ajusta V i α i prem «Prova de vol»", 22, Color.white,
            new Vector2(0, -160f), new Vector2(300, 70), TextAnchor.MiddleCenter);

        // Input System UI (el projecte només fa servir New Input System).
        new GameObject("MV_EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // Càmera i llum per poder fer Play directament.
        GameObject cam = new GameObject("MV_Camera", typeof(Camera));
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(0f, 1.65f, -2.3f);
        cam.transform.LookAt(new Vector3(0f, 1.55f, 3.4f));
        GameObject llum = new GameObject("MV_Llum", typeof(Light));
        llum.GetComponent<Light>().type = LightType.Directional;
        llum.GetComponent<Light>().intensity = 1.3f;
        llum.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Connecta tots els camps de MVVolPuzzle mitjançant SerializedObject.
        GameObject control = new GameObject("MV_PanellVol");
        MVVolPuzzle puzzle = control.AddComponent<MVVolPuzzle>();
        SerializedObject so = new SerializedObject(puzzle);
        so.FindProperty("sliderVelocitat").objectReferenceValue = sliderV;
        so.FindProperty("sliderAngle").objectReferenceValue = sliderA;
        so.FindProperty("textEstat").objectReferenceValue = estat;
        so.FindProperty("botoProva").objectReferenceValue = boto;
        so.FindProperty("porta").objectReferenceValue = porta;
        so.FindProperty("fragmentMV").objectReferenceValue = fragment;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Nivell 1 MV creat a " + Escena + " · porta i fragment connectats a MVVolPuzzle.");
    }

    static GameObject Cub(Transform pare, string nom, Vector3 pos, Vector3 mida, string material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "MV_" + nom;
        go.transform.SetParent(pare, false);
        go.transform.localPosition = pos;
        go.transform.localScale = mida;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(Materials + material + ".mat");
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void Pissarra(Transform pare)
    {
        Canvas c = CreaCanvasMón(pare, "MV_Pissarra", new Vector3(-0.6f, 1.85f, 3.31f),
            new Vector2(392, 140));
        Fons(c.transform, new Color(0.08f, 0.22f, 0.16f));
        CreaText(c.transform, "ClausSustentacio",
            "L = ½·ρ·V²·S·CL     ρ = 1,225 kg/m³     S = 16 m²     W = 4.000 N\n\n" +
            "Per sustainar el pes (L ≥ W):   V ≥ 28 m/s",
            30, Color.white, Vector2.zero, new Vector2(380, 130), TextAnchor.MiddleCenter);
    }

    static void PosterStall(Transform pare)
    {
        Canvas c = CreaCanvasMón(pare, "MV_PosterStall", new Vector3(2.55f, 1.8f, 3.31f),
            new Vector2(180, 180));
        Fons(c.transform, new Color(0.42f, 0.10f, 0.10f));
        CreaText(c.transform, "ClausStall",
            "PÈRDUA (STALL)\n\nα ≥ 15°\n\nMantén α ≈ 5°\n(CL ≈ 2π·α)",
            26, Color.white, Vector2.zero, new Vector2(172, 172), TextAnchor.MiddleCenter);
    }

    static Canvas CreaCanvasMón(Transform pare, string nom, Vector3 pos, Vector2 midaPx)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(pare, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = midaPx;
        rt.localScale = Vector3.one * 0.01f; // 100 px = 1 unitat del món
        return c;
    }

    static Transform CreaCanvasPantalla()
    {
        GameObject go = new GameObject("MV_Panell", typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 10;
        go.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject panel = new GameObject("FonsPanell", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(go.transform, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
        prt.anchoredPosition = new Vector2(-190f, 0f);
        prt.sizeDelta = new Vector2(340f, 440f);
        panel.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.92f);

        CreaText(panel.transform, "Titol", "PROVA D'ENLAIRAMENT · AULA MV",
            22, new Color(0.65f, 0.88f, 1f), new Vector2(0, 185f), new Vector2(320, 40), TextAnchor.MiddleCenter);
        CreaText(panel.transform, "EtiquetaV", "Velocitat V (m/s)",
            20, Color.white, new Vector2(0, 130f), new Vector2(300, 28), TextAnchor.MiddleLeft);
        CreaText(panel.transform, "EtiquetaA", "Angle d'atac α (°)",
            20, Color.white, new Vector2(0, 25f), new Vector2(300, 28), TextAnchor.MiddleLeft);
        CreaText(panel.transform, "Ajuda", "Pistes: a la pissarra i al pòster roig",
            16, new Color(0.75f, 0.78f, 0.82f), new Vector2(0, -200f), new Vector2(310, 30), TextAnchor.MiddleCenter);
        return panel.transform;
    }

    static Slider CreaSlider(Transform pare, string nom, float y)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(pare, false);
        Centra(go.GetComponent<RectTransform>(), new Vector2(0, y), new Vector2(300, 36));

        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        Estira(bg.GetComponent<RectTransform>());
        bg.GetComponent<Image>().color = new Color(0.2f, 0.23f, 0.28f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        RectTransform far = fillArea.GetComponent<RectTransform>();
        far.anchorMin = new Vector2(0, 0.25f);
        far.anchorMax = new Vector2(1, 0.75f);
        far.offsetMin = new Vector2(8, 0);
        far.offsetMax = new Vector2(-8, 0);
        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform ftr = fill.GetComponent<RectTransform>();
        ftr.anchorMin = far.anchorMin;
        ftr.anchorMax = far.anchorMax;
        ftr.offsetMin = Vector2.zero;
        ftr.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(0.25f, 0.65f, 0.95f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        RectTransform har = handleArea.GetComponent<RectTransform>();
        har.anchorMin = new Vector2(0, 0);
        har.anchorMax = new Vector2(1, 1);
        har.offsetMin = new Vector2(10, 0);
        har.offsetMax = new Vector2(-10, 0);
        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform htr = handle.GetComponent<RectTransform>();
        Centra(htr, Vector2.zero, new Vector2(20, 30));
        Image handleImg = handle.GetComponent<Image>();
        handleImg.color = Color.white;

        Slider s = go.AddComponent<Slider>();
        s.targetGraphic = handleImg;
        s.fillRect = ftr;
        s.handleRect = htr;
        s.direction = Slider.Direction.LeftToRight;
        return s;
    }

    static Button CreaBoto(Transform pare, string nom, string text, float y)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(pare, false);
        Centra(go.GetComponent<RectTransform>(), new Vector2(0, y), new Vector2(260, 48));
        go.GetComponent<Image>().color = new Color(0.2f, 0.55f, 0.85f);
        CreaText(go.transform, "Text", text, 22, Color.white, Vector2.zero, new Vector2(250, 44), TextAnchor.MiddleCenter);
        return go.GetComponent<Button>();
    }

    static Text CreaText(Transform pare, string nom, string text, int mida, Color color,
        Vector2 pos, Vector2 midaRect, TextAnchor alineacio)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(pare, false);
        Centra(go.GetComponent<RectTransform>(), pos, midaRect);
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = mida;
        t.color = color;
        t.text = text;
        t.alignment = alineacio;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void Fons(Transform pare, Color color)
    {
        GameObject go = new GameObject("Fons", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(pare, false);
        Estira(go.GetComponent<RectTransform>());
        go.GetComponent<Image>().color = color;
    }

    static void Centra(RectTransform rt, Vector2 pos, Vector2 mida)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = mida;
    }

    static void Estira(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
