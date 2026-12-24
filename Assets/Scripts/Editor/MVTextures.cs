using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

// Generador de texturas i materials procedural per a l'Aula MV.
// Detecta el Render Pipeline actiu (Built-in o URP) i crea els materials
// amb el shader compatible per evitar materials magenta.
public static class MVTextures
{
    const string CarpetaMaterials = "Assets/Nivell1MV/Materials";
    const string CarpetaTextures = "Assets/Nivell1MV/Textures";

    static Shader ShaderActiu()
    {
        Shader s = GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Lit")
            : Shader.Find("Standard");
        return s != null ? s : Shader.Find("Standard");
    }

    public static void PreparaCarpetes()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Nivell1MV"))
            AssetDatabase.CreateFolder("Assets", "Nivell1MV");
        if (!AssetDatabase.IsValidFolder(CarpetaMaterials))
            AssetDatabase.CreateFolder("Assets/Nivell1MV", "Materials");
        if (!AssetDatabase.IsValidFolder(CarpetaTextures))
            AssetDatabase.CreateFolder("Assets/Nivell1MV", "Textures");
    }

    public static Texture2D Textura(string nom, Func<int, int, Texture2D> generador, int mida)
    {
        PreparaCarpetes();
        string path = CarpetaTextures + "/" + nom + ".asset";
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        t = generador(mida, mida);
        t.name = nom;
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        t.Apply(false, false);
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    public static Material Material(string nom, Color color, float smoothness = 0.1f,
        float metallic = 0f, Texture2D textura = null, Color? emissio = null)
    {
        PreparaCarpetes();
        string path = CarpetaMaterials + "/" + nom + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(ShaderActiu());
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = ShaderActiu();

        m.color = color;
        m.SetFloat("_Glossiness", smoothness);   // Built-in Standard
        m.SetFloat("_Smoothness", smoothness);   // URP/Lit
        m.SetFloat("_Metallic", metallic);
        if (textura != null)
        {
            m.mainTexture = textura;
            m.SetTexture("_BaseMap", textura);
        }
        if (emissio.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissio.Value);
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // Pissarra verda mate amb pols de tiza i bandes de borrat suaus.
    public static Texture2D Pizarra(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
        Color baseC = new Color(0.122f, 0.227f, 0.180f); // #1F3A2E
        Random r = new Random(4242);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = (float)r.NextDouble() * 0.018f - 0.009f;
                float banda = 0.012f * Mathf.Sin((float)y / h * 28f + Mathf.Sin(x * 0.01f));
                t.SetPixel(x, y, new Color(
                    Mathf.Clamp01(baseC.r + n + banda),
                    Mathf.Clamp01(baseC.g + n + banda),
                    Mathf.Clamp01(baseC.b + n + banda)));
            }
        // Restes de tiza difuminades (el·lipsos de baixa opacitat).
        for (int i = 0; i < 60; i++)
        {
            int cx = r.Next(w), cy = r.Next(h);
            int rx = 30 + r.Next(90), ry = 6 + r.Next(26);
            float a = 0.02f + (float)r.NextDouble() * 0.035f;
            for (int y = Math.Max(0, cy - ry); y < Math.Min(h, cy + ry); y++)
                for (int x = Math.Max(0, cx - rx); x < Math.Min(w, cx + rx); x++)
                {
                    float d = (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry);
                    if (d >= 1f) continue;
                    float f = (1f - d) * a;
                    Color c = t.GetPixel(x, y);
                    t.SetPixel(x, y, Color.Lerp(c, new Color(0.86f, 0.87f, 0.82f), f));
                }
        }
        t.Apply();
        return t;
    }

    // Terrazo clar amb motes i juntas fines.
    public static Texture2D Terrazo(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
        Random r = new Random(77);
        Color baseC = new Color(0.84f, 0.82f, 0.78f);
        Color[] motes = {
            new Color(0.62f, 0.60f, 0.57f), new Color(0.71f, 0.67f, 0.60f),
            new Color(0.55f, 0.53f, 0.50f), new Color(0.78f, 0.72f, 0.65f)
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                t.SetPixel(x, y, baseC * (0.97f + (float)r.NextDouble() * 0.05f));
        for (int i = 0; i < w * h / 60; i++)
        {
            int x = r.Next(w), y = r.Next(h), rad = 1 + r.Next(2);
            Color c = motes[r.Next(motes.Length)];
            for (int dy = -rad; dy <= rad; dy++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    int px = (x + dx + w) % w, py = (y + dy + h) % h;
                    t.SetPixel(px, py, Color.Lerp(t.GetPixel(px, py), c, 0.55f));
                }
        }
        int pas = w / 4;
        Color junta = new Color(0.68f, 0.66f, 0.62f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (x % pas < 2 || y % pas < 2) t.SetPixel(x, y, junta);
        t.Apply();
        return t;
    }

    // Fusta laminada clara amb veta suau.
    public static Texture2D Fusta(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
        Random r = new Random(99);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float veta = 0.045f * Mathf.Sin(y * 0.32f + 2.5f * Mathf.Sin(x * 0.018f))
                           + 0.015f * Mathf.Sin(y * 1.1f);
                float n = (float)r.NextDouble() * 0.02f - 0.01f;
                t.SetPixel(x, y, new Color(
                    0.78f + veta + n, 0.63f + veta * 0.85f + n, 0.45f + veta * 0.65f + n));
            }
        t.Apply();
        return t;
    }

    public static Texture2D Guix(int w, int h)
    {
        return SorollSuau(w, h, new Color(0.925f, 0.910f, 0.875f), 0.014f, 11); // #ECE8DF
    }

    public static Texture2D Acustic(int w, int h)
    {
        return SorollSuau(w, h, new Color(0.945f, 0.940f, 0.925f), 0.03f, 33);
    }

    public static Texture2D Suro(int w, int h)
    {
        return SorollSuau(w, h, new Color(0.76f, 0.60f, 0.40f), 0.08f, 55);
    }

    static Texture2D SorollSuau(int w, int h, Color baseC, float amp, int seed)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
        Random r = new Random(seed);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = (float)r.NextDouble() * amp - amp * 0.5f;
                t.SetPixel(x, y, new Color(
                    Mathf.Clamp01(baseC.r + n), Mathf.Clamp01(baseC.g + n), Mathf.Clamp01(baseC.b + n)));
            }
        t.Apply();
        return t;
    }
}
