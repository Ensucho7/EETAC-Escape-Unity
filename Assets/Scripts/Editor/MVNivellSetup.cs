using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using EETAC;

// Reconstrueix l'Aula MV completa amb un sol clic: EETAC -> Crear Nivell 1 MV.
// Només actua sobre Assets/Scenes/Nivel1_MV.unity; manté intacta la lògica de MVVolPuzzle.
public static class MVNivellSetup
{
    const string Escena = "Assets/Scenes/Nivel1_MV.unity";

    static Font font;
    static Material pizarra, fusta, terrazo, guix, salvia, rodapi, acustic;
    static Material alumini, acer, vidre, ledBlanc, ledVerd, tiza, coral;
    static Material blau, taronja, verd, suro, feltre, pantalla, cautxu, passadis;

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
        CreaMaterials();
        // Es crea després de CreaMaterials perquè aquesta esborra tot Assets/Nivell1MV.
        Sprite esferaManometre = MVTextures.SpriteManometre();

        foreach (GameObject arrel in escena.GetRootGameObjects())
            if (arrel.name.StartsWith("MV_")) Object.DestroyImmediate(arrel);

        // L'escena base inclou una "Main Camera" amb AudioListener i tag MainCamera.
        // La retirem perquè MV_Camera sigui l'única càmera i l'únic AudioListener
        // (evita el warning "There are 2 audio listeners" i ambigüitat de Camera.main).
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!cam.name.StartsWith("MV_")) Object.DestroyImmediate(cam.gameObject);
        foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(listener);

        GameObject aula = new GameObject("MV_Aula");
        ConstrueixAula(aula.transform);
        Pissarra(aula.transform);
        MVPorta porta = Porta(aula.transform);
        DetallsParet(aula.transform);
        GameObject fragment = Mobiliari(aula.transform);

        Transform hud = CreaHUD();
        CreaJugador(hud);
        CreaSo();
        CreaManometre(aula.transform, esferaManometre);

        GameObject eventSystem = new GameObject("MV_EventSystem",
            typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject llum = new GameObject("MV_Sol", typeof(Light));
        llum.GetComponent<Light>().type = LightType.Directional;
        llum.GetComponent<Light>().intensity = 0.9f;
        llum.GetComponent<Light>().color = new Color(1f, 0.97f, 0.92f);
        llum.transform.rotation = Quaternion.Euler(48f, 62f, 0f);
        ConfiguraAmbient();

        // Consola física diegètica sobre la taula del professor.
        MVConsolaVol consola = ConstrueixConsola();

        MVSo so = Object.FindAnyObjectByType<MVSo>();
        // MV_FullaNotes neix inactiva: FindAnyObjectByType la ignoraria i deixaria
        // fulla = null a totes les pistes (Transform.Find sí troba fills inactius).
        MVFullaNotes fulla = hud.Find("MV_FullaNotes").GetComponent<MVFullaNotes>();
        MVManometre manometre = Object.FindAnyObjectByType<MVManometre>();

        // Connecta MVVolPuzzle amb la porta i el fragment (sense HUD flotant).
        GameObject control = new GameObject("MV_PanellVol");
        MVVolPuzzle puzzle = control.AddComponent<MVVolPuzzle>();
        SerializedObject pso = new SerializedObject(puzzle);
        pso.FindProperty("porta").objectReferenceValue = GameObject.Find("MV_Porta");
        pso.FindProperty("fragmentMV").objectReferenceValue = fragment;
        pso.FindProperty("velocitatMinima").floatValue = 28f;
        pso.FindProperty("angleStall").floatValue = 15f;
        pso.FindProperty("angleObjectiu").floatValue = 5f;
        pso.FindProperty("tolerancia").floatValue = 0.05f;
        pso.ApplyModifiedPropertiesWithoutUndo();

        Camp(consola, "puzzle", puzzle);
        Camp(consola, "manometre", manometre);
        Camp(consola, "so", so);
        Camp(consola, "ledPorta", GameObject.Find("MV_PilotPorta").GetComponent<Renderer>());

        // Interruptor de la paret -> alimenta la consola.
        MVInterruptor interruptor = Object.FindAnyObjectByType<MVInterruptor>();
        Camp(interruptor, "consola", consola);
        Camp(interruptor, "tecla", GameObject.Find("MV_Interruptor_Tecla").transform);
        Camp(interruptor, "so", so);

        // Tres pistes + nota del calaix -> fulla de notes i so.
        foreach (MVPistaNota pista in Object.FindObjectsByType<MVPistaNota>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Camp(pista, "fulla", fulla);
            Camp(pista, "so", so);
        }

        // Candado del calaix (codi 028 = V mínima).
        // Transform.Find sí troba fills inactius (GameObject.Find no els troba).
        Transform teclat = hud.Find("MV_Teclat");
        MVCandado candado = Object.FindAnyObjectByType<MVCandado>();
        Camp(candado, "panell", teclat.gameObject);
        Camp(candado, "display", teclat.Find("MV_CodiDisplay").GetComponent<Text>());
        Camp(candado, "calaix", GameObject.Find("MV_Calaix").transform);
        Camp(candado, "notaInterior", GameObject.Find("MV_NotaCalaix").GetComponent<MVInteractable>());
        Camp(candado, "so", so);

        // Fragment MV -> lector al costat de la porta -> obre la fulla.
        MVFragment fragmentScript = Object.FindAnyObjectByType<MVFragment>();
        MVLectorPorta lector = Object.FindAnyObjectByType<MVLectorPorta>();
        Camp(fragmentScript, "lector", lector.GetComponent<MVInteractable>());
        Camp(fragmentScript, "so", so);
        Camp(lector, "porta", porta);
        Camp(lector, "led", GameObject.Find("MV_LectorLED").GetComponent<Renderer>());
        Camp(lector, "so", so);

        // Interacció amb E en primera persona.
        Camp(Object.FindAnyObjectByType<MVInteraccions>(), "prompt",
            hud.Find("MV_Prompt").GetComponent<Text>());

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Aula MV reconstruïda: interruptor, calaix amb codi, manòmetre, 3 pistes, fragment, lector i àudio.");
    }

    static void CreaMaterials()
    {
        // Regenera sempre textures i materials propis per aplicar canvis d'aquest script.
        MVTextures.PreparaCarpetes();
        foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets/Nivell1MV" }))
            AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

        Texture2D tPizarra = MVTextures.Textura("Pizarra", MVTextures.Pizarra, 512);
        Texture2D tTerrazo = MVTextures.Textura("Terrazo", MVTextures.Terrazo, 512);
        Texture2D tFusta = MVTextures.Textura("Fusta", MVTextures.Fusta, 256);
        Texture2D tGuix = MVTextures.Textura("Guix", MVTextures.Guix, 256);
        Texture2D tAcustic = MVTextures.Textura("Acustic", MVTextures.Acustic, 256);
        Texture2D tSuro = MVTextures.Textura("Suro", MVTextures.Suro, 256);

        pizarra = MVTextures.Material("M_Pizarra", Color.white, 0.05f, 0f, tPizarra);
        fusta = MVTextures.Material("M_Fusta", Color.white, 0.25f, 0f, tFusta);
        terrazo = MVTextures.Material("M_Terrazo", Color.white, 0.32f, 0f, tTerrazo);
        guix = MVTextures.Material("M_Guix", Color.white, 0.05f, 0f, tGuix);
        salvia = MVTextures.Material("M_Salvia", new Color(0.79f, 0.83f, 0.79f), 0.06f);
        rodapi = MVTextures.Material("M_Rodapi", new Color(0.22f, 0.23f, 0.24f), 0.30f);
        acustic = MVTextures.Material("M_Acustic", Color.white, 0.05f, 0f, tAcustic);
        alumini = MVTextures.Material("M_Alumini", new Color(0.72f, 0.75f, 0.78f), 0.45f, 0.65f);
        acer = MVTextures.Material("M_Acer", new Color(0.21f, 0.23f, 0.26f), 0.40f, 0.45f);
        vidre = MVTextures.Material("M_Vidre", new Color(0.78f, 0.88f, 0.95f), 0.90f, 0f, null,
            new Color(0.10f, 0.14f, 0.18f));
        ledBlanc = MVTextures.Material("M_LedBlanc", new Color(0.96f, 0.97f, 1f), 0.1f, 0f, null,
            new Color(0.85f, 0.88f, 0.95f));
        ledVerd = MVTextures.Material("M_Sortida", new Color(0.15f, 0.75f, 0.35f), 0.2f, 0f, null,
            new Color(0.10f, 0.65f, 0.28f));
        tiza = MVTextures.Material("M_Tiza", new Color(0.94f, 0.925f, 0.89f), 0.02f);
        coral = MVTextures.Material("M_Coral", new Color(0.97f, 0.62f, 0.52f), 0.02f);
        blau = MVTextures.Material("M_Blau", new Color(0.20f, 0.50f, 0.88f), 0.30f, 0.2f);
        taronja = MVTextures.Material("M_Taronja", new Color(0.95f, 0.52f, 0.15f), 0.30f, 0.2f);
        verd = MVTextures.Material("M_Fragment", new Color(0.25f, 0.85f, 0.45f), 0.25f);
        suro = MVTextures.Material("M_Suro", Color.white, 0.08f, 0f, tSuro);
        feltre = MVTextures.Material("M_Feltre", new Color(0.28f, 0.28f, 0.30f), 0.02f);
        pantalla = MVTextures.Material("M_Pantalla", new Color(0.04f, 0.07f, 0.09f), 0.15f);
        cautxu = MVTextures.Material("M_Cautxu", new Color(0.12f, 0.12f, 0.13f), 0.05f);
        passadis = MVTextures.Material("M_Passadis", new Color(0.30f, 0.33f, 0.36f), 0.08f);
    }

    static void ConfiguraAmbient()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.72f, 0.73f, 0.72f);
    }

    // ---------- Estructura de l'aula ----------
    static void ConstrueixAula(Transform aula)
    {
        Cub(aula, "Terra", new Vector3(0, -0.08f, 0), new Vector3(12.2f, 0.16f, 9.2f), terrazo);
        Cub(aula, "Sostre", new Vector3(0, 3.48f, 0), new Vector3(12.2f, 0.16f, 9.2f), acustic);

        // Parets: guix crema + fris inferior salvia + rodapié.
        // La paret nord es divideix per deixar un buit real a la porta (x 4,03..5,17, y 0..2,22).
        Paret(aula, "ParetNordEsq", new Vector3(-1.035f, 1.7f, 4.5f), new Vector3(10.13f, 3.4f, 0.2f), true);
        Paret(aula, "ParetNordDreta", new Vector3(5.635f, 1.7f, 4.5f), new Vector3(0.93f, 3.4f, 0.2f), true);
        Cub(aula, "ParetNordLintel", new Vector3(4.6f, 2.81f, 4.5f), new Vector3(1.14f, 1.18f, 0.2f), guix);
        Paret(aula, "ParetSud", new Vector3(0, 1.7f, -4.5f), new Vector3(12.2f, 3.4f, 0.2f), true);
        Paret(aula, "ParetEst", new Vector3(6f, 1.7f, 0), new Vector3(0.2f, 3.4f, 9.2f), true);
        Paret(aula, "ParetOest", new Vector3(-6f, 1.7f, 0), new Vector3(0.2f, 3.4f, 9.2f), false);

        // Corredor curt darrere la porta: en obrir-la es veu un pas real, no el mur.
        Cub(aula, "Passadis_Terra", new Vector3(4.6f, -0.08f, 5.4f), new Vector3(1.4f, 0.16f, 1.8f), terrazo);
        Cub(aula, "Passadis_Sostre", new Vector3(4.6f, 2.90f, 5.4f), new Vector3(1.4f, 0.10f, 1.8f), acustic, false);
        Cub(aula, "Passadis_Esq", new Vector3(3.96f, 1.45f, 5.4f), new Vector3(0.12f, 2.9f, 1.8f), passadis);
        Cub(aula, "Passadis_Dret", new Vector3(5.24f, 1.45f, 5.4f), new Vector3(0.12f, 2.9f, 1.8f), passadis);
        Cub(aula, "Passadis_Fons", new Vector3(4.6f, 1.45f, 6.24f), new Vector3(1.4f, 2.9f, 0.12f), passadis);
        Cub(aula, "Passadis_Llum", new Vector3(4.6f, 2.70f, 6.16f), new Vector3(0.6f, 0.10f, 0.03f), ledVerd, false);
        GameObject llumPas = new GameObject("MV_LlumPassadis", typeof(Light));
        llumPas.transform.SetParent(aula, false);
        llumPas.transform.position = new Vector3(4.6f, 2.4f, 5.7f);
        Light lp = llumPas.GetComponent<Light>();
        lp.type = LightType.Point;
        lp.intensity = 0.35f;
        lp.range = 2.8f;
        lp.color = new Color(0.85f, 1f, 0.9f);

        // Fals sostre registrable: retícula d'alumini 60x60 cm + panells LED.
        for (int x = -6; x <= 6; x += 1)
            Cub(aula, "ReixaX_" + x, new Vector3(x, 3.385f, 0), new Vector3(0.025f, 0.025f, 9f), alumini, false);
        for (float z = -4.5f; z <= 4.5f; z += 1f)
            Cub(aula, "ReixaZ_" + z, new Vector3(0, 3.385f, z), new Vector3(12f, 0.025f, 0.025f), alumini, false);

        Vector2[] leds = { new Vector2(-3f, -2f), new Vector2(3f, -2f), new Vector2(-3f, 2f), new Vector2(3f, 2f) };
        for (int i = 0; i < leds.Length; i++)
        {
            Cub(aula, "PanellLED_" + i, new Vector3(leds[i].x, 3.375f, leds[i].y),
                new Vector3(1.2f, 0.02f, 0.6f), ledBlanc, false);
            GameObject llum = new GameObject("MV_LlumLED_" + i, typeof(Light));
            llum.transform.SetParent(aula, false);
            llum.transform.position = new Vector3(leds[i].x, 3.1f, leds[i].y);
            Light l = llum.GetComponent<Light>();
            l.type = LightType.Point;
            l.intensity = 0.55f;
            l.range = 7.5f;
            l.color = new Color(1f, 0.97f, 0.93f); // ~4200K
        }

        // Tres finestres grans a la paret esquerra amb marc d'alumini i vidre.
        float[] zFin = { -2.6f, 0f, 2.6f };
        for (int i = 0; i < zFin.Length; i++)
            Finestre(aula, i, zFin[i]);
    }

    static void Paret(Transform pare, string nom, Vector3 pos, Vector3 mida, bool ambFris)
    {
        Cub(pare, nom, pos, mida, guix);
        bool horitzontal = mida.x > mida.z;
        if (ambFris)
        {
            Vector3 p = pos;
            p.y = 0.55f;
            Vector3 m = horitzontal ? new Vector3(mida.x, 1.1f, 0.03f) : new Vector3(0.03f, 1.1f, mida.z);
            p += horitzontal ? new Vector3(0, 0, pos.z > 0 ? -0.115f : 0.115f)
                             : new Vector3(pos.x > 0 ? -0.115f : 0.115f, 0, 0);
            Cub(pare, nom + "_Fris", p, m, salvia, false);
        }
        Vector3 r = pos;
        r.y = 0.06f;
        Vector3 mr = horitzontal ? new Vector3(mida.x, 0.12f, 0.04f) : new Vector3(0.04f, 0.12f, mida.z);
        r += horitzontal ? new Vector3(0, 0, pos.z > 0 ? -0.12f : 0.12f)
                         : new Vector3(pos.x > 0 ? -0.12f : 0.12f, 0, 0);
        Cub(pare, nom + "_Rodapi", r, mr, rodapi, false);
    }

    static void Finestre(Transform pare, int i, float z)
    {
        Vector3 p = new Vector3(-5.91f, 2.05f, z);
        Cub(pare, "Vidre_" + i, p, new Vector3(0.03f, 1.75f, 2.05f), vidre, false);
        Cub(pare, "MarcSup_" + i, p + new Vector3(-0.02f, 0.9f, 0), new Vector3(0.08f, 0.07f, 2.15f), alumini, false);
        Cub(pare, "MarcInf_" + i, p + new Vector3(-0.02f, -0.9f, 0), new Vector3(0.08f, 0.07f, 2.15f), alumini, false);
        Cub(pare, "MarcEsq_" + i, p + new Vector3(-0.02f, 0, -1.04f), new Vector3(0.08f, 1.85f, 0.07f), alumini, false);
        Cub(pare, "MarcDreta_" + i, p + new Vector3(-0.02f, 0, 1.04f), new Vector3(0.08f, 1.85f, 0.07f), alumini, false);
        Cub(pare, "Muntant_" + i, p + new Vector3(-0.02f, 0, 0), new Vector3(0.06f, 1.75f, 0.05f), alumini, false);
    }

    // ---------- Pissarra panoràmica única amb efecte tiza ----------
    static void Pissarra(Transform aula)
    {
        // Bord inferior a ~1,40 m: ni la mesa ni la consola tapen les fórmules.
        Vector3 centre = new Vector3(-1.0f, 2.30f, 4.35f);
        Cub(aula, "Pissarra_Cos", centre, new Vector3(5.6f, 1.8f, 0.06f), pizarra);
        Cub(aula, "Pissarra_MarcSup", centre + new Vector3(0, 0.94f, -0.02f), new Vector3(5.76f, 0.08f, 0.11f), fusta, false);
        Cub(aula, "Pissarra_MarcInf", centre + new Vector3(0, -0.94f, -0.02f), new Vector3(5.76f, 0.08f, 0.11f), fusta, false);
        Cub(aula, "Pissarra_MarcEsq", centre + new Vector3(-2.84f, 0, -0.02f), new Vector3(0.08f, 1.96f, 0.11f), fusta, false);
        Cub(aula, "Pissarra_MarcDreta", centre + new Vector3(2.84f, 0, -0.02f), new Vector3(0.08f, 1.96f, 0.11f), fusta, false);
        Cub(aula, "Pissarra_Repisa", centre + new Vector3(0, -0.95f, -0.12f), new Vector3(5.72f, 0.04f, 0.18f), fusta, false);

        // Tizes blanca i coral + borrador de fusta i feltre.
        Cilindre(aula, "Tiza_Blanca", centre + new Vector3(-1.9f, -0.91f, -0.14f), 0.016f, 0.14f,
            tiza, false, Quaternion.Euler(0, 0, 90));
        Cilindre(aula, "Tiza_Coral", centre + new Vector3(-1.65f, -0.91f, -0.14f), 0.016f, 0.12f,
            coral, false, Quaternion.Euler(0, 0, 90));
        Cub(aula, "Borrador_Fusta", centre + new Vector3(1.8f, -0.90f, -0.14f), new Vector3(0.22f, 0.05f, 0.09f), fusta, false);
        Cub(aula, "Borrador_Feltre", centre + new Vector3(1.8f, -0.935f, -0.14f), new Vector3(0.21f, 0.03f, 0.08f), feltre, false);

        // Canvas World Space sobre la pissarra: cara frontal cap a -Z (sense mirall).
        Canvas c = CanvasMón(aula, "MV_PissarraText", centre + new Vector3(0, 0, -0.045f),
            new Vector2(540, 172), 0.01f);
        Transform t = c.transform;

        // Línia vertical discontinua de tiza al centre.
        for (int i = 0; i < 11; i++)
            Linea(t, "Divisio_" + i, new Vector2(0, -66 + i * 13f), new Vector2(2, 7),
                new Color(0.94f, 0.925f, 0.89f, 0.55f));

        // Zona esquerra: dades, objectiu i esquema de perfil aerodinàmic.
        TextCanvas(t, "TitolDades", "DADES I OBJECTIU", 22, ColorTiza(),
            new Vector2(-135, 68), new Vector2(240, 26), TextAnchor.MiddleCenter);
        TextCanvas(t, "Formula", "L = ½ · ρ · V² · S · C_L", 25, ColorTiza(),
            new Vector2(-135, 38), new Vector2(248, 30), TextAnchor.MiddleCenter);
        TextCanvas(t, "Dades", "ρ = 1,225 kg/m³   |   S = 16 m²   |   W = 4.000 N", 17, ColorTiza(),
            new Vector2(-135, 10), new Vector2(248, 24), TextAnchor.MiddleCenter);
        TextCanvas(t, "Objectiu", "Per sustentar el pes (L ≥ W):", 20, ColorTiza(),
            new Vector2(-135, -18), new Vector2(248, 26), TextAnchor.MiddleCenter);
        TextCanvas(t, "Incohgnita", "V ≥ ? m/s", 26, ColorCoral(),
            new Vector2(-135, -52), new Vector2(248, 32), TextAnchor.MiddleCenter);
        TextCanvas(t, "EtiquetaAla", "Perfil aerodinàmic (ala)", 14, new Color(0.92f, 0.91f, 0.87f, 0.75f),
            new Vector2(-135, -78), new Vector2(230, 20), TextAnchor.MiddleCenter);

        // Esquema senzill de l'ala: línia de flux, perfil inclinat, fletxes L / W / V / α.
        Linea(t, "Ala_Coss", new Vector2(-155, -73), new Vector2(70, 3), ColorTiza(), 8f);
        Linea(t, "Flux_V", new Vector2(-215, -82), new Vector2(45, 2), new Color(0.92f, 0.91f, 0.87f, 0.7f));
        Linea(t, "Fletxa_L", new Vector2(-135, -62), new Vector2(2, 16), ColorCoral());
        Linea(t, "Fletxa_W", new Vector2(-135, -84), new Vector2(2, 16), ColorTiza());
        TextCanvas(t, "LblL", "L", 16, ColorCoral(), new Vector2(-120, -57), new Vector2(24, 20), TextAnchor.MiddleCenter);
        TextCanvas(t, "LblW", "W", 16, ColorTiza(), new Vector2(-120, -90), new Vector2(24, 20), TextAnchor.MiddleCenter);
        TextCanvas(t, "LblV", "V", 16, ColorTiza(), new Vector2(-198, -78), new Vector2(24, 20), TextAnchor.MiddleCenter);
        TextCanvas(t, "LblA", "α", 17, ColorCoral(), new Vector2(-80, -72), new Vector2(24, 20), TextAnchor.MiddleCenter);

        // Zona dreta: advertència de pèrdua.
        TextCanvas(t, "TitolStall", "PÈRDUA (STALL)", 26, ColorCoral(),
            new Vector2(135, 62), new Vector2(240, 32), TextAnchor.MiddleCenter);
        Linea(t, "RatllaStall", new Vector2(135, 40), new Vector2(210, 2), ColorCoral());
        TextCanvas(t, "StallAlpha", "α ≥ 15°", 32, ColorCoral(),
            new Vector2(135, 10), new Vector2(240, 40), TextAnchor.MiddleCenter);
        TextCanvas(t, "ObjectiuAlpha", "Mantén α ≈ 5°", 26, ColorTiza(),
            new Vector2(135, -28), new Vector2(240, 34), TextAnchor.MiddleCenter);
        TextCanvas(t, "Cl", "(C_L ≈ 2π · α)", 20, ColorTiza(),
            new Vector2(135, -62), new Vector2(240, 28), TextAnchor.MiddleCenter);
    }

    // ---------- Porta de sortida ----------
    static MVPorta Porta(Transform aula)
    {
        Vector3 p = new Vector3(4.6f, 1.1f, 4.37f);
        Cub(aula, "Porta_MarcSup", p + new Vector3(0, 1.12f, -0.04f), new Vector3(1.3f, 0.10f, 0.14f), fusta, false);
        Cub(aula, "Porta_JambaEsq", p + new Vector3(-0.62f, 0, -0.04f), new Vector3(0.10f, 2.28f, 0.14f), fusta, false);
        Cub(aula, "Porta_JambaDreta", p + new Vector3(0.62f, 0, -0.04f), new Vector3(0.10f, 2.28f, 0.14f), fusta, false);

        // Bisagra esquerra (x = 4,03): MVVolPuzzle crida Obra() i la fulla gira cap a dins.
        GameObject bisagra = new GameObject("MV_Porta");
        bisagra.transform.SetParent(aula, false);
        bisagra.transform.position = p + new Vector3(-0.57f, 0f, 0f);
        MVPorta portaScript = bisagra.AddComponent<MVPorta>();
        SerializedObject pso = new SerializedObject(portaScript);
        pso.FindProperty("angleObert").floatValue = 100f;
        pso.FindProperty("duracio").floatValue = 1.2f;
        pso.ApplyModifiedPropertiesWithoutUndo();

        GameObject fulla = Cub(bisagra.transform, "Porta_Fulla", new Vector3(0.57f, 0, 0),
            new Vector3(1.14f, 2.20f, 0.08f), fusta);
        Cub(fulla.transform, "Porta_Vidre", new Vector3(0, 0.55f, -0.05f), new Vector3(0.32f, 0.72f, 0.02f), vidre, false);
        Cub(fulla.transform, "Porta_MarcVidre", new Vector3(0, 0.55f, -0.045f), new Vector3(0.36f, 0.76f, 0.015f), alumini, false);
        Cub(fulla.transform, "Porta_Placa", new Vector3(-0.43f, -0.05f, -0.05f), new Vector3(0.07f, 0.16f, 0.02f), alumini, false);
        Cilindre(fulla.transform, "Porta_Manilla", new Vector3(-0.43f, -0.05f, -0.10f), 0.014f, 0.14f,
            alumini, false, Quaternion.Euler(0, 0, 90));
        Cub(fulla.transform, "Porta_Kickplate", new Vector3(0, -0.94f, -0.05f), new Vector3(1.08f, 0.26f, 0.012f), alumini, false);

        // Cartel luminós SORTIDA + pilot d'estat.
        Cub(aula, "CartellSortida_Base", p + new Vector3(0, 1.30f, -0.04f), new Vector3(0.72f, 0.22f, 0.06f), ledVerd, false);
        Canvas cs = CanvasMón(aula, "MV_CartellSortida", p + new Vector3(0, 1.30f, -0.08f),
            new Vector2(68, 20), 0.01f);
        TextCanvas(cs.transform, "TextSortida", "SORTIDA", 16, Color.white, Vector2.zero, new Vector2(66, 18),
            TextAnchor.MiddleCenter);
        GameObject pilot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pilot.name = "MV_PilotPorta";
        pilot.transform.SetParent(aula, false);
        pilot.transform.position = p + new Vector3(0.48f, 1.30f, -0.08f);
        pilot.transform.localScale = Vector3.one * 0.05f;
        pilot.GetComponent<Renderer>().sharedMaterial = MVTextures.Material("M_Pilot", new Color(0.85f, 0.18f, 0.15f),
            0.2f, 0f, null, new Color(0.7f, 0.1f, 0.08f));

        // Lector del fragment MV, a la dreta del marc de la porta (contenidor sense escala).
        GameObject lector = new GameObject("MV_Lector");
        lector.transform.SetParent(aula, false);
        lector.transform.localPosition = new Vector3(5.50f, 1.25f, 4.36f);
        Cub(lector.transform, "Lector_Caixa", Vector3.zero,
            new Vector3(0.20f, 0.28f, 0.04f), acer, false);
        BoxCollider lc = lector.AddComponent<BoxCollider>();
        lc.size = new Vector3(0.24f, 0.32f, 0.10f); // zona de clic còmoda per a la mirilla
        Cub(lector.transform, "Lector_Ranura", new Vector3(0, 0.04f, -0.022f),
            new Vector3(0.12f, 0.025f, 0.01f), pantalla, false);
        GameObject ledLector = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ledLector.name = "MV_LectorLED";
        ledLector.transform.SetParent(lector.transform, false);
        ledLector.transform.localPosition = new Vector3(0, -0.075f, -0.024f);
        ledLector.transform.localScale = Vector3.one * 0.028f;
        ledLector.GetComponent<Renderer>().sharedMaterial = MVTextures.Material("M_LectorLED",
            new Color(0.85f, 0.18f, 0.15f), 0.2f, 0f, null, new Color(0.7f, 0.1f, 0.08f));
        MVInteractable li = lector.AddComponent<MVInteractable>();
        Camp(li, "missatge", "Inserir fragment MV");
        Camp(li, "actiuInicial", false);
        lector.AddComponent<MVLectorPorta>();

        return portaScript;
    }

    static void DetallsParet(Transform aula)
    {
        // Rellotge analògic sobre la pissarra.
        Vector3 rc = new Vector3(-1.0f, 3.06f, 4.37f);
        Cilindre(aula, "Rellotge_Cos", rc, 0.19f, 0.04f, alumini, false, Quaternion.Euler(90, 0, 0));
        Cilindre(aula, "Rellotge_Esfera", rc + new Vector3(0, 0, -0.025f), 0.17f, 0.01f, ledBlanc, false,
            Quaternion.Euler(90, 0, 0));
        Cub(aula, "Rellotge_Bus", rc + new Vector3(0, 0.05f, -0.035f), new Vector3(0.012f, 0.10f, 0.006f), acer, false);
        Cub(aula, "Rellotge_Minut", rc + new Vector3(0.04f, 0, -0.035f), new Vector3(0.08f, 0.010f, 0.006f), acer, false);

        // Interruptor de la paret, al costat de la porta: posa en tensió la consola.
        // Contenidor sense escala perquè les peces filles no heretin la mida de la base.
        GameObject baseInt = new GameObject("MV_InterruptorBase");
        baseInt.transform.SetParent(aula, false);
        baseInt.transform.localPosition = new Vector3(3.65f, 1.25f, 4.38f);
        Cub(baseInt.transform, "Interruptor_Base", Vector3.zero,
            new Vector3(0.09f, 0.14f, 0.02f), ledBlanc, false);
        GameObject teclaInt = Cub(baseInt.transform, "Interruptor_Tecla", new Vector3(0, 0, -0.02f),
            new Vector3(0.045f, 0.07f, 0.015f), alumini, false);
        BoxCollider ib = baseInt.AddComponent<BoxCollider>();
        ib.size = new Vector3(0.22f, 0.28f, 0.08f);
        MVInteractable ii = baseInt.AddComponent<MVInteractable>();
        Camp(ii, "missatge", "Activar alimentació");
        MVInterruptor interruptor = baseInt.AddComponent<MVInterruptor>();
        Camp(interruptor, "posicioEncesa", new Vector3(0f, -0.018f, 0f));

        // Tauló de suro amb pòster aeronàutic minimalista a la paret est (pista 2).
        GameObject suroPoster = Cub(aula, "Suro", new Vector3(5.89f, 1.85f, -0.5f),
            new Vector3(0.04f, 1.1f, 1.5f), suro);
        Canvas cp = CanvasMón(aula, "MV_PosterAero", new Vector3(5.86f, 1.85f, -0.5f),
            new Vector2(130, 90), 0.01f, Quaternion.Euler(0, 90, 0));
        TextCanvas(cp.transform, "TitolPoster", "AERODINÀMICA", 16, new Color(0.18f, 0.24f, 0.32f),
            new Vector2(0, 28), new Vector2(124, 26), TextAnchor.MiddleCenter);
        TextCanvas(cp.transform, "CosPoster", "L = ½ · ρ · V² · S · C_L\nAula MV · EETAC", 12,
            new Color(0.25f, 0.30f, 0.36f), new Vector2(0, -8), new Vector2(120, 50), TextAnchor.MiddleCenter);
        TextCanvas(cp.transform, "MargenPoster", "Creuer = 1/3 · STALL ≥ 15°", 11, ColorCoral(),
            new Vector2(0, -34), new Vector2(120, 18), TextAnchor.MiddleCenter);
        MVInteractable ip = suroPoster.AddComponent<MVInteractable>();
        Camp(ip, "missatge", "Llegir pòster");
        MVPistaNota pn = suroPoster.AddComponent<MVPistaNota>();
        Camp(pn, "titol", "PÒSTER D'AERODINÀMICA");
        Camp(pn, "cos", "Anotació al marge del professor:\n\n" +
            "«En vol de creuer mantén un angle d'atac igual\n" +
            "a un terç del límit on l'ala entra en pèrdua.\n" +
            "Si α ≥ 15° apareix el STALL i la sustentació cau.\n" +
            "La sustentació creix amb V² i amb\n" +
            "C_L ≈ 2π·α (α en radiants).»");
    }

    // ---------- Mobiliari ----------
    static GameObject Mobiliari(Transform aula)
    {
        // Taula del professor: faldó frontal, potes robustes i atrezzo.
        Vector3 tp = new Vector3(-1.0f, 0f, 3.05f);
        Cub(aula, "TaulaProf_Tapa", tp + new Vector3(0, 0.78f, 0), new Vector3(2.8f, 0.06f, 0.95f), fusta);
        Cub(aula, "TaulaProf_Faldo", tp + new Vector3(0, 0.62f, 0.43f), new Vector3(2.6f, 0.28f, 0.04f), fusta, false);
        Cub(aula, "TaulaProf_Pota1", tp + new Vector3(-1.28f, 0.37f, -0.38f), new Vector3(0.06f, 0.74f, 0.06f), acer);
        Cub(aula, "TaulaProf_Pota2", tp + new Vector3(1.28f, 0.37f, -0.38f), new Vector3(0.06f, 0.74f, 0.06f), acer);
        Cub(aula, "TaulaProf_Pota3", tp + new Vector3(-1.28f, 0.37f, 0.38f), new Vector3(0.06f, 0.74f, 0.06f), acer);
        Cub(aula, "TaulaProf_Pota4", tp + new Vector3(1.28f, 0.37f, 0.38f), new Vector3(0.06f, 0.74f, 0.06f), acer);

        // Atrezzo: tassa/portalápices, quadern i maqueta d'avió de paper sobre la taula.
        Cilindre(aula, "Atrezzo_Tassa", tp + new Vector3(-1.1f, 0.87f, -0.15f), 0.045f, 0.12f, blau, false);
        Cub(aula, "Atrezzo_Quadern", tp + new Vector3(0.95f, 0.82f, 0.12f), new Vector3(0.28f, 0.02f, 0.36f), pantalla, false);
        Cub(aula, "Atrezzo_AvioPaper", tp + new Vector3(0.55f, 0.82f, -0.15f), new Vector3(0.24f, 0.012f, 0.08f), ledBlanc, false,
            Quaternion.Euler(0, 22, 0));

        // Pista 3: nota doblada sobre la taula del professor (explica el flux del puzle).
        GameObject notaProf = Cub(aula, "NotaProfessor", tp + new Vector3(-1.15f, 0.81f, 0.27f),
            new Vector3(0.16f, 0.008f, 0.11f), ledBlanc, false);
        BoxCollider npc = notaProf.AddComponent<BoxCollider>();
        npc.size = new Vector3(2.6f, 5f, 3f);
        AfegeixPista(notaProf, "Llegir nota", "NOTA DEL PROFESSOR",
            "1. Activa l'interruptor de la paret, al costat de la porta: sense corrent la consola no respon.\n\n" +
            "2. Llegeix les pistes de l'aula, calcula la V mínima i obre el calaix tancat de la taula.\n\n" +
            "3. Ajusta V i α als valors exactes, prem «PROVA DE VOL», recull el fragment MV i inserta'l al lector de la porta.");

        // Calaix amb candado de 3 xifres (codi 028 = V mínima) a la cara frontal de la taula.
        GameObject calaix = new GameObject("MV_Calaix");
        calaix.transform.SetParent(aula, false);
        calaix.transform.localPosition = tp + new Vector3(-0.95f, 0.63f, -0.40f);
        Cub(calaix.transform, "Calaix_Cos", Vector3.zero, new Vector3(0.56f, 0.19f, 0.40f), fusta, false);
        Cub(calaix.transform, "Calaix_Front", new Vector3(0, 0, -0.205f), new Vector3(0.60f, 0.22f, 0.025f), fusta, false);
        Cub(calaix.transform, "Calaix_Nansa", new Vector3(0, 0, -0.226f), new Vector3(0.14f, 0.018f, 0.02f), alumini, false);
        GameObject candado = Cub(calaix.transform, "Candado", new Vector3(0.18f, 0.02f, -0.226f),
            new Vector3(0.09f, 0.09f, 0.02f), acer, false);
        BoxCollider cc = candado.AddComponent<BoxCollider>();
        cc.size = new Vector3(2.8f, 2.8f, 3f);
        MVInteractable ci = candado.AddComponent<MVInteractable>();
        Camp(ci, "missatge", "Candado del calaix (3 xifres)");
        candado.AddComponent<MVCandado>();

        // Nota dins del calaix: només interactiva un cop obert amb el codi correcte.
        GameObject notaCalaix = Cub(calaix.transform, "NotaCalaix", new Vector3(-0.10f, 0.10f, -0.05f),
            new Vector3(0.16f, 0.008f, 0.12f), ledBlanc, false);
        BoxCollider nc = notaCalaix.AddComponent<BoxCollider>();
        nc.size = new Vector3(2.6f, 5f, 3f);
        MVInteractable ni = notaCalaix.AddComponent<MVInteractable>();
        Camp(ni, "missatge", "Llegir nota del calaix");
        Camp(ni, "actiuInicial", false);
        AfegeixPista(notaCalaix, "", "NOTA DINS EL CALAIX",
            "Consell de laboratori:\n\n" +
            "No hi ha cap valor donat a la consola: dedueix\n" +
            "l'angle del pòster i la velocitat del quadern.\n" +
            "Tots dos s'han d'ajustar al valor exacte (una\n" +
            "dècima), sense marges ni aproximacions.\n\n" +
            "Quan el vol estigui estabilitzat, la consola\n" +
            "alliberarà el fragment MV per a la porta.");

        // Fragment MV: apareix sobre la taula en resoldre i cal recollir-lo amb E.
        GameObject fragment = Cub(aula, "FragmentMV", tp + new Vector3(-0.60f, 0.87f, 0.34f),
            new Vector3(0.16f, 0.10f, 0.16f), verd, false);
        BoxCollider fc = fragment.AddComponent<BoxCollider>();
        fc.size = new Vector3(2.2f, 2.2f, 2.2f);
        MVInteractable fi = fragment.AddComponent<MVInteractable>();
        Camp(fi, "missatge", "Recollir fragment MV");
        Camp(fi, "actiuInicial", false);
        fragment.AddComponent<MVFragment>();

        // 9 taules + 9 cadires d'alumne.
        float[] columnes = { -3.5f, -0.5f, 2.5f };
        float[] files = { -2.8f, -1.3f, 0.2f };
        for (int c = 0; c < columnes.Length; c++)
            for (int f = 0; f < files.Length; f++)
            {
                string id = "MV_Taula_" + (c + 1) + "_" + (f + 1);
                Vector3 pos = new Vector3(columnes[c], 0, files[f]);
                TaulaAlumne(aula, id, pos);
                CadiraAlumne(aula, "MV_Cadira_" + (c + 1) + "_" + (f + 1),
                    new Vector3(pos.x, 0, pos.z - 0.66f));
            }

        // Pista 1: quadern a una mesa d'alumne amb el càlcul de V començat.
        GameObject quadern = Cub(aula, "QuadernPista", new Vector3(-3.5f, 0.79f, -1.3f),
            new Vector3(0.30f, 0.025f, 0.22f), pantalla);
        BoxCollider qc = quadern.GetComponent<BoxCollider>();
        qc.size = new Vector3(2.4f, 4f, 3f);
        AfegeixPista(quadern, "Llegir quadern", "QUADERN DE LABORATORI · MV",
            "Objectiu: L ≥ W = 4.000 N\n\n" +
            "L = ½ · ρ · V² · S · C_L\n" +
            "ρ = 1,225 kg/m³ · S = 16 m²\n" +
            "C_L ≈ 2π · α, amb α en radiants (α° · π/180)\n\n" +
            "Fes servir l'angle de creuer que indica el pòster\n" +
            "i després calcula la V mínima. Arrodoneix cap\n" +
            "amunt: les 3 xifres obren el calaix del pupitre.\n\n" +
            "La consola demana els dos valors exactes, amb\n" +
            "una dècima de precisió i sense tolerància.");

        return fragment;
    }

    static void AfegeixPista(GameObject obj, string missatge, string titol, string cos)
    {
        if (!string.IsNullOrEmpty(missatge))
        {
            MVInteractable inter = obj.AddComponent<MVInteractable>();
            Camp(inter, "missatge", missatge);
        }
        MVPistaNota pista = obj.AddComponent<MVPistaNota>();
        Camp(pista, "titol", titol);
        Camp(pista, "cos", cos);
    }

    static void TaulaAlumne(Transform pare, string id, Vector3 p)
    {
        Cub(pare, id + "_Tapa", p + new Vector3(0, 0.75f, 0), new Vector3(1.35f, 0.045f, 0.68f), fusta);
        Cub(pare, id + "_Bandeja", p + new Vector3(0, 0.63f, 0.02f), new Vector3(1.18f, 0.015f, 0.55f), alumini, false);
        float x = 0.59f, z = 0.26f;
        Cub(pare, id + "_Pota1", p + new Vector3(-x, 0.36f, -z), new Vector3(0.035f, 0.72f, 0.035f), acer, false);
        Cub(pare, id + "_Pota2", p + new Vector3(x, 0.36f, -z), new Vector3(0.035f, 0.72f, 0.035f), acer, false);
        Cub(pare, id + "_Pota3", p + new Vector3(-x, 0.36f, z), new Vector3(0.035f, 0.72f, 0.035f), acer, false);
        Cub(pare, id + "_Pota4", p + new Vector3(x, 0.36f, z), new Vector3(0.035f, 0.72f, 0.035f), acer, false);
        Cub(pare, id + "_Peu1", p + new Vector3(-x, 0.02f, -z), new Vector3(0.05f, 0.04f, 0.05f), cautxu, false);
        Cub(pare, id + "_Peu2", p + new Vector3(x, 0.02f, z), new Vector3(0.05f, 0.04f, 0.05f), cautxu, false);
    }

    static void CadiraAlumne(Transform pare, string id, Vector3 p)
    {
        Cub(pare, id + "_Seient", p + new Vector3(0, 0.45f, 0), new Vector3(0.46f, 0.035f, 0.44f), blau);
        Cub(pare, id + "_RespaldarBaix", p + new Vector3(0, 0.68f, -0.20f), new Vector3(0.46f, 0.24f, 0.03f),
            blau, false, Quaternion.Euler(-8, 0, 0));
        Cub(pare, id + "_RespaldarAlt", p + new Vector3(0, 0.88f, -0.23f), new Vector3(0.46f, 0.22f, 0.03f),
            blau, false, Quaternion.Euler(6, 0, 0));
        float x = 0.19f, z = 0.18f;
        Cub(pare, id + "_Pota1", p + new Vector3(-x, 0.22f, -z), new Vector3(0.025f, 0.44f, 0.025f), acer, false);
        Cub(pare, id + "_Pota2", p + new Vector3(x, 0.22f, -z), new Vector3(0.025f, 0.44f, 0.025f), acer, false);
        Cub(pare, id + "_Pota3", p + new Vector3(-x, 0.22f, z), new Vector3(0.025f, 0.44f, 0.025f), acer, false);
        Cub(pare, id + "_Pota4", p + new Vector3(x, 0.22f, z), new Vector3(0.025f, 0.44f, 0.025f), acer, false);
    }

    // ---------- Consola física diegètica sobre la taula ----------
    static MVConsolaVol ConstrueixConsola()
    {
        GameObject go = new GameObject("MV_Consola");
        go.transform.position = new Vector3(-1.0f, 0.85f, 3.05f);
        go.transform.rotation = Quaternion.Euler(-28f, 0f, 0f); // inclinada cap al jugador
        Transform c = go.transform;

        Cub(c, "Consola_Chassis", Vector3.zero, new Vector3(1.20f, 0.06f, 0.48f), acer);
        Cub(c, "Consola_BiselSup", new Vector3(0, 0.035f, -0.23f), new Vector3(1.22f, 0.025f, 0.03f), alumini, false);
        Cub(c, "Consola_BiselInf", new Vector3(0, 0.035f, 0.23f), new Vector3(1.22f, 0.025f, 0.03f), alumini, false);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cilindre(c, "Consola_Tornill_" + sx + "_" + sz,
                    new Vector3(sx * 0.56f, 0.04f, sz * 0.205f), 0.012f, 0.01f, alumini, false);

        // Ranures metàl·liques i palanques 3D.
        MVPalanca palancaV = CreaPalanca(c, "V", -0.30f, 0f, 60f, 10f, blau);
        MVPalanca palancaA = CreaPalanca(c, "A", 0.30f, 0f, 25f, 0f, taronja);

        // Escales graduades al costat de cada ranura.
        for (int i = 0; i <= 10; i++)
        {
            float z = -0.14f + i * 0.028f;
            Cub(c, "GraellaV_" + i, new Vector3(-0.39f, 0.035f, z), new Vector3(0.035f, 0.005f, 0.005f), alumini, false);
            Cub(c, "GraellaA_" + i, new Vector3(0.39f, 0.035f, z), new Vector3(0.035f, 0.005f, 0.005f), alumini, false);
        }

        // Displays digitals integrats en un replà posterior inclinat.
        Cub(c, "Consola_Repla", new Vector3(0, 0.10f, -0.20f), new Vector3(1.14f, 0.16f, 0.06f), acer, false);
        Canvas cv = CanvasMón(c, "MV_DisplayV", new Vector3(-0.30f, 0.12f, -0.26f),
            new Vector2(220, 60), 0.001f, Quaternion.Euler(34, 0, 0));
        FonsCanvas(cv.transform, new Color(0.04f, 0.07f, 0.09f, 0.96f));
        TextCanvas(cv.transform, "TxtV", "10.0 m/s", 34, new Color(0.45f, 0.85f, 1f),
            Vector2.zero, new Vector2(212, 54), TextAnchor.MiddleCenter);

        Canvas ca = CanvasMón(c, "MV_DisplayA", new Vector3(0.30f, 0.12f, -0.26f),
            new Vector2(220, 60), 0.001f, Quaternion.Euler(34, 0, 0));
        FonsCanvas(ca.transform, new Color(0.04f, 0.07f, 0.09f, 0.96f));
        TextCanvas(ca.transform, "TxtA", "0.0°", 34, new Color(1f, 0.68f, 0.35f),
            Vector2.zero, new Vector2(212, 54), TextAnchor.MiddleCenter);

        Canvas ce = CanvasMón(c, "MV_DisplayEstat", new Vector3(0, 0.12f, -0.26f),
            new Vector2(180, 60), 0.001f, Quaternion.Euler(34, 0, 0));
        FonsCanvas(ce.transform, new Color(0.04f, 0.07f, 0.09f, 0.96f));
        TextCanvas(ce.transform, "TxtEstat", "ESPERA", 20, new Color(1f, 0.45f, 0.35f),
            Vector2.zero, new Vector2(174, 54), TextAnchor.MiddleCenter);

        // Botó físic «PROVA DE VOL» + LED d'estat.
        GameObject boto = Cilindre(c, "Consola_Boto", new Vector3(0, 0.055f, 0.14f),
            0.075f, 0.035f, taronja, true);
        Canvas cb = CanvasMón(c, "MV_RotulBoto", new Vector3(0, 0.042f, 0.215f),
            new Vector2(180, 28), 0.001f, Quaternion.Euler(90, 0, 0));
        TextCanvas(cb.transform, "TxtBoto", "PROVA DE VOL", 20, Color.white,
            Vector2.zero, new Vector2(176, 26), TextAnchor.MiddleCenter);

        GameObject led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        led.name = "MV_LEDConsola";
        led.transform.SetParent(c, false);
        led.transform.localPosition = new Vector3(0.21f, 0.055f, 0.14f);
        led.transform.localScale = Vector3.one * 0.035f;
        led.GetComponent<Renderer>().sharedMaterial = MVTextures.Material("M_LEDConsola",
            new Color(0.85f, 0.18f, 0.15f), 0.2f, 0f, null, new Color(0.7f, 0.1f, 0.08f));

        MVConsolaVol consola = go.AddComponent<MVConsolaVol>();
        SerializedObject so = new SerializedObject(consola);
        so.FindProperty("palancaVelocitat").objectReferenceValue = palancaV;
        so.FindProperty("palancaAngle").objectReferenceValue = palancaA;
        so.FindProperty("displayVelocitat").objectReferenceValue = cv.GetComponentInChildren<Text>(true);
        so.FindProperty("displayAngle").objectReferenceValue = ca.GetComponentInChildren<Text>(true);
        so.FindProperty("displayEstat").objectReferenceValue = ce.GetComponentInChildren<Text>(true);
        so.FindProperty("led").objectReferenceValue = led.GetComponent<Renderer>();
        so.FindProperty("boto").objectReferenceValue = boto.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        return consola;
    }

    static MVPalanca CreaPalanca(Transform consola, string id, float x, float min, float max,
        float valorInicial, Material colorGrip)
    {
        // Ranura fosca + dues guies metàl·liques.
        Cub(consola, "Ranura_" + id, new Vector3(x, 0.034f, 0), new Vector3(0.06f, 0.008f, 0.34f), pantalla, false);
        Cub(consola, "GuiaEsq_" + id, new Vector3(x - 0.045f, 0.036f, 0), new Vector3(0.012f, 0.012f, 0.34f), alumini, false);
        Cub(consola, "GuiaDreta_" + id, new Vector3(x + 0.045f, 0.036f, 0), new Vector3(0.012f, 0.012f, 0.34f), alumini, false);

        // Palanca: tija metàl·lica + empunyadura cilíndrica de color.
        GameObject palanca = new GameObject("MV_Palanca_" + id, typeof(RectTransform));
        palanca.transform.SetParent(consola, false);
        palanca.transform.localPosition = new Vector3(x, 0.04f, 0);
        Cilindre(palanca.transform, "Tija", new Vector3(0, 0.05f, 0), 0.012f, 0.10f, alumini, true);
        GameObject mànec = Cilindre(palanca.transform, "Empunyadura", new Vector3(0, 0.115f, 0),
            0.032f, 0.075f, colorGrip, true);
        // Zona de clic ampliada i invisible (~0,27 x 0,15 x 0,27 m): l'empunyadura
        // visible mesura només 6 cm i era massa difícil de clicar amb precisió.
        BoxCollider zonaClic = mànec.AddComponent<BoxCollider>();
        zonaClic.size = new Vector3(4.2f, 2.0f, 4.2f);

        MVPalanca p = palanca.AddComponent<MVPalanca>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("handle").objectReferenceValue = mànec.transform;
        so.FindProperty("direccio").vector3Value = Vector3.forward;
        so.FindProperty("cursa").floatValue = 0.28f;
        so.FindProperty("minim").floatValue = min;
        so.FindProperty("maxim").floatValue = max;
        so.FindProperty("valor").floatValue = valorInicial;
        so.FindProperty("colorNormal").colorValue = id == "V" ? new Color(0.20f, 0.50f, 0.88f) : new Color(0.95f, 0.52f, 0.15f);
        so.FindProperty("colorRessaltat").colorValue = id == "V" ? new Color(0.55f, 0.8f, 1f) : new Color(1f, 0.78f, 0.45f);
        so.ApplyModifiedPropertiesWithoutUndo();
        return p;
    }

    // ---------- HUD mínim, panells diegètics i jugador ----------
    static Transform CreaHUD()
    {
        GameObject go = new GameObject("MV_Panell", typeof(RectTransform));
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 10;
        go.AddComponent<GraphicRaycaster>();
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Mirilla central diminuta i sutil.
        GameObject mirilla = new GameObject("Mirilla", typeof(RectTransform), typeof(Image));
        mirilla.transform.SetParent(go.transform, false);
        Centra(mirilla.GetComponent<RectTransform>(), Vector2.zero, new Vector2(6, 6));
        mirilla.GetComponent<Image>().color = new Color(1, 1, 1, 0.5f);
        mirilla.GetComponent<Image>().raycastTarget = false;

        // Prompt d'interacció i avis discret a baix.
        Text prompt = CreaText(go.transform, "MV_Prompt", "", 24, new Color(1f, 0.95f, 0.72f),
            new Vector2(0, -455f), new Vector2(900, 36), TextAnchor.MiddleCenter);
        prompt.raycastTarget = false;
        Text avis = CreaText(go.transform, "Avis",
            "WASD moure't · E interactuar · Clic i arrossega palanques",
            18, new Color(1, 1, 1, 0.72f), new Vector2(0, -500f), new Vector2(900, 32), TextAnchor.MiddleCenter);
        avis.raycastTarget = false;

        // Fulla de notes (pistes del aula), amagada fins a llegir una nota.
        GameObject fulla = new GameObject("MV_FullaNotes", typeof(RectTransform), typeof(Image));
        fulla.transform.SetParent(go.transform, false);
        Estira(fulla.GetComponent<RectTransform>());
        fulla.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.90f);
        Text titol = CreaText(fulla.transform, "TitolFulla", "", 34, new Color(1f, 0.86f, 0.55f),
            new Vector2(0, 290f), new Vector2(1100, 50), TextAnchor.MiddleCenter);
        titol.raycastTarget = false;
        Text cosFulla = CreaText(fulla.transform, "CosFulla", "", 28, new Color(0.95f, 0.96f, 0.94f),
            new Vector2(0, 0), new Vector2(1100, 460), TextAnchor.MiddleCenter);
        cosFulla.raycastTarget = false;
        Text peuFulla = CreaText(fulla.transform, "PeuFulla", "", 20, new Color(0.7f, 0.75f, 0.78f),
            new Vector2(0, -310f), new Vector2(900, 34), TextAnchor.MiddleCenter);
        peuFulla.raycastTarget = false;
        MVFullaNotes fullaScript = fulla.AddComponent<MVFullaNotes>();
        Camp(fullaScript, "fulla", fulla);
        Camp(fullaScript, "titol", titol);
        Camp(fullaScript, "cos", cosFulla);
        Camp(fullaScript, "peu", peuFulla);
        fulla.SetActive(false);

        // Teclat numèric del calaix (codi 028), amagat fins a interactuar amb el candado.
        GameObject teclat = new GameObject("MV_Teclat", typeof(RectTransform), typeof(Image));
        teclat.transform.SetParent(go.transform, false);
        Estira(teclat.GetComponent<RectTransform>());
        teclat.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.90f);
        Text titolTeclat = CreaText(teclat.transform, "TitolTeclat", "CALAIX · CODI DE 3 XIFRES", 32,
            new Color(1f, 0.86f, 0.55f), new Vector2(0, 320f), new Vector2(900, 48), TextAnchor.MiddleCenter);
        titolTeclat.raycastTarget = false;
        Text display = CreaText(teclat.transform, "MV_CodiDisplay", "___", 58, new Color(0.45f, 0.95f, 0.55f),
            new Vector2(0, 225f), new Vector2(400, 76), TextAnchor.MiddleCenter);
        display.raycastTarget = false;
        string[] tecles = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "ESC" };
        for (int i = 0; i < tecles.Length; i++)
        {
            int col = i % 3, fila = i / 3;
            CreaBotoTeclat(teclat.transform, tecles[i], new Vector2((col - 1) * 115f, 95f - fila * 98f));
        }
        teclat.SetActive(false);

        // Interacció en primera persona amb la tecla E.
        go.AddComponent<MVInteraccions>();

        // Joystick per a mòbil (invisible fins a tocar la meitat esquerra).
        GameObject baseJoy = new GameObject("MV_JoystickBase", typeof(RectTransform), typeof(Image));
        baseJoy.transform.SetParent(go.transform, false);
        RectTransform b = baseJoy.GetComponent<RectTransform>();
        b.anchorMin = b.anchorMax = Vector2.zero;
        b.anchoredPosition = new Vector2(150f, 150f);
        b.sizeDelta = new Vector2(150f, 150f);
        baseJoy.GetComponent<Image>().color = new Color(1, 1, 1, 0.14f);

        GameObject palanca = new GameObject("MV_JoystickPalanca", typeof(RectTransform), typeof(Image));
        palanca.transform.SetParent(baseJoy.transform, false);
        Centra(palanca.GetComponent<RectTransform>(), Vector2.zero, new Vector2(64, 64));
        palanca.GetComponent<Image>().color = new Color(1, 1, 1, 0.45f);

        return go.transform;
    }

    static void CreaBotoTeclat(Transform pare, string etiqueta, Vector2 pos)
    {
        GameObject b = new GameObject("Boto_" + etiqueta, typeof(RectTransform), typeof(Image), typeof(Button));
        b.transform.SetParent(pare, false);
        Centra(b.GetComponent<RectTransform>(), pos, new Vector2(96, 80));
        Image im = b.GetComponent<Image>();
        im.color = new Color(0.16f, 0.20f, 0.24f, 0.96f);
        Button btn = b.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(0.30f, 0.42f, 0.52f);
        colors.pressedColor = new Color(0.20f, 0.65f, 0.40f);
        btn.colors = colors;
        Text t = CreaText(b.transform, "Txt", etiqueta, etiqueta == "ESC" ? 22 : 30, Color.white,
            Vector2.zero, new Vector2(90, 74), TextAnchor.MiddleCenter);
        t.raycastTarget = false;
        btn.onClick.AddListener(() =>
        {
            MVCandado candado = Object.FindAnyObjectByType<MVCandado>();
            if (candado == null) return;
            if (etiqueta.Length == 1 && etiqueta[0] >= '0' && etiqueta[0] <= '9') candado.PremDigit(etiqueta);
            else if (etiqueta == "C") candado.Esborra();
            else candado.Tanca();
        });
    }

    static void CreaJugador(Transform canvasHUD)
    {
        GameObject jugador = new GameObject("MV_Jugador", typeof(CharacterController));
        jugador.tag = "Player";
        jugador.transform.position = new Vector3(-1.9f, 0.9f, -3.7f);
        CharacterController cc = jugador.GetComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = Vector3.zero;

        GameObject cam = new GameObject("MV_Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.transform.SetParent(jugador.transform, false);
        cam.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        cam.GetComponent<Camera>().fieldOfView = 65f;

        RectTransform joyBase = canvasHUD.Find("MV_JoystickBase").GetComponent<RectTransform>();
        RectTransform joyPalanca = joyBase.Find("MV_JoystickPalanca").GetComponent<RectTransform>();

        JugadorPrimeraPersona jp = jugador.AddComponent<JugadorPrimeraPersona>();
        SerializedObject so = new SerializedObject(jp);
        so.FindProperty("cap").objectReferenceValue = cam.transform;
        so.FindProperty("joystickBase").objectReferenceValue = joyBase;
        so.FindProperty("joystickPalanca").objectReferenceValue = joyPalanca;
        so.FindProperty("sensibilitat").floatValue = 70f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Àudio ambiental i efectes 100% procedural ----------
    static void CreaSo()
    {
        GameObject root = new GameObject("MV_So");
        MVSo so = root.AddComponent<MVSo>();
        Camp(so, "tictac", CreaAudio(root.transform, "MV_Tictac", 0.30f));
        Camp(so, "zumbit", CreaAudio(root.transform, "MV_Zumbit", 0.45f));
        Camp(so, "efectes", CreaAudio(root.transform, "MV_Efectes", 0.85f));
    }

    static AudioSource CreaAudio(Transform pare, string nom, float volum)
    {
        GameObject go = new GameObject(nom, typeof(AudioSource));
        go.transform.SetParent(pare, false);
        AudioSource a = go.GetComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        a.volume = volum;
        return a;
    }

    // ---------- Manòmetre analògic de sustentació L ----------
    static void CreaManometre(Transform aula, Sprite esfera)
    {
        Vector3 p = new Vector3(2.45f, 1.95f, 4.35f);
        Cub(aula, "Manometre_Placa", p, new Vector3(0.62f, 0.74f, 0.035f), acer, false);
        Cilindre(aula, "Manometre_Carcassa", p + new Vector3(0, 0.06f, -0.035f), 0.24f, 0.035f,
            alumini, false, Quaternion.Euler(90, 0, 0));

        Canvas cm = CanvasMón(aula, "MV_Manometre", p + new Vector3(0, 0.06f, -0.056f),
            new Vector2(220, 220), 0.001f);
        GameObject fons = new GameObject("Esfera", typeof(RectTransform), typeof(Image));
        fons.transform.SetParent(cm.transform, false);
        Centra(fons.GetComponent<RectTransform>(), Vector2.zero, new Vector2(220, 220));
        Image img = fons.GetComponent<Image>();
        img.sprite = esfera;
        img.raycastTarget = false;

        GameObject agulla = new GameObject("Agulla", typeof(RectTransform), typeof(Image));
        agulla.transform.SetParent(cm.transform, false);
        RectTransform art = agulla.GetComponent<RectTransform>();
        art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
        art.pivot = new Vector2(0.5f, 0f);
        art.anchoredPosition = Vector2.zero;
        art.sizeDelta = new Vector2(5, 84);
        Image ai = agulla.GetComponent<Image>();
        ai.color = new Color(0.85f, 0.16f, 0.14f);
        ai.raycastTarget = false;

        GameObject cargol = new GameObject("Cargol", typeof(RectTransform), typeof(Image));
        cargol.transform.SetParent(cm.transform, false);
        Centra(cargol.GetComponent<RectTransform>(), Vector2.zero, new Vector2(12, 12));
        cargol.GetComponent<Image>().color = new Color(0.18f, 0.20f, 0.22f);
        cargol.GetComponent<Image>().raycastTarget = false;

        Canvas ce = CanvasMón(aula, "MV_EtiquetaManometre", p + new Vector3(0, -0.26f, -0.03f),
            new Vector2(220, 46), 0.001f);
        TextCanvas(ce.transform, "TxtManometre", "SUSTENTACIÓ L\nW = 4.000 N", 16,
            ColorTiza(), Vector2.zero, new Vector2(216, 44), TextAnchor.MiddleCenter);

        MVManometre man = cm.gameObject.AddComponent<MVManometre>();
        Camp(man, "agulla", agulla.transform);
    }

    // ---------- Helpers ----------
    static void Camp(Object obj, string camp, object valor)
    {
        if (obj == null) return;
        SerializedObject so = new SerializedObject(obj);
        SerializedProperty prop = so.FindProperty(camp);
        if (prop == null) return;
        if (valor is Object referencia) prop.objectReferenceValue = referencia;
        else if (valor is string text) prop.stringValue = text;
        else if (valor is bool b) prop.boolValue = b;
        else if (valor is Vector3 v) prop.vector3Value = v;
        else if (valor is float f) prop.floatValue = f;
        else if (valor is int n) prop.intValue = n;
        else if (valor is Color c) prop.colorValue = c;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Color ColorTiza() => new Color(0.937f, 0.925f, 0.894f);
    static Color ColorCoral() => new Color(0.97f, 0.66f, 0.56f);

    static GameObject Cub(Transform pare, string nom, Vector3 pos, Vector3 mida, Material mat,
        bool ambCollider = true, Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "MV_" + nom;
        go.transform.SetParent(pare, false);
        go.transform.localPosition = pos;
        go.transform.localScale = mida;
        if (rot.HasValue) go.transform.localRotation = rot.Value;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!ambCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Cilindre(Transform pare, string nom, Vector3 pos, float radi, float alcada,
        Material mat, bool ambCollider = true, Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "MV_" + nom;
        go.transform.SetParent(pare, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(radi * 2f, alcada, radi * 2f);
        if (rot.HasValue) go.transform.localRotation = rot.Value;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!ambCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Canvas CanvasMón(Transform pare, string nom, Vector3 pos, Vector2 midaPx,
        float escala, Quaternion? rot = null)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(pare, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = midaPx;
        rt.localScale = Vector3.one * escala;
        return c;
    }

    static void FonsCanvas(Transform pare, Color color)
    {
        GameObject go = new GameObject("Fons", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(pare, false);
        Estira(go.GetComponent<RectTransform>());
        go.GetComponent<Image>().color = color;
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

    static void TextCanvas(Transform pare, string nom, string text, int mida, Color color,
        Vector2 pos, Vector2 midaRect, TextAnchor alineacio)
    {
        CreaText(pare, nom, text, mida, color, pos, midaRect, alineacio);
    }

    static void Linea(Transform pare, string nom, Vector2 pos, Vector2 mida, Color color, float gruix = 2f)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(pare, false);
        Centra(go.GetComponent<RectTransform>(), pos, new Vector2(mida.x, gruix));
        go.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0, 0,
            Mathf.Atan2(mida.y, mida.x) * Mathf.Rad2Deg);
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
