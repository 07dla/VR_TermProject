using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Creates a standing, photo-referenced sculpted 3D faculty avatar when a lab scene starts.</summary>
public static class ProfessorCharacterFactory
{
    private sealed class FacultyStyle
    {
        public string id;
        public string displayName;
        public string sceneObjectName;
        public Color suit;
        public Color hair;
        public Color tie;
        public bool bald;
    }

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static Shader resolvedLitShader;
    private static readonly FacultyStyle Seo = new FacultyStyle
    {
        id = "Seo", displayName = "서정일 교수님", sceneObjectName = "서정일 교수님 · 정밀 연구 캐릭터",
        suit = new Color32(36, 43, 57, 255), hair = new Color32(145, 137, 124, 255), tie = new Color32(44, 56, 78, 255)
    };
    private static readonly FacultyStyle Lee = new FacultyStyle
    {
        id = "Lee", displayName = "이양민 교수님", sceneObjectName = "이양민 교수님 · 심야 연구 캐릭터",
        suit = new Color32(45, 52, 49, 255), hair = new Color32(27, 29, 28, 255), tie = new Color32(38, 50, 68, 255)
    };
    private static readonly FacultyStyle Ock = new FacultyStyle
    {
        id = "Ock", displayName = "옥수열 교수님", sceneObjectName = "옥수열 교수님 · 데이터 보관실 캐릭터",
        suit = new Color32(59, 61, 62, 255), hair = new Color32(117, 118, 116, 255), tie = new Color32(91, 51, 57, 255), bald = true
    };

    public static void ApplyToStage(string sceneName)
    {
        return;

        FacultyStyle style = sceneName == "01_Stage_Seo" ? Seo : sceneName == "02_Stage_Lee" ? Lee : sceneName == "03_Stage_Ock" ? Ock : null;
        if (style == null) return;

        GameObject original = GameObject.Find(style.sceneObjectName);
        if (original == null) original = GameObject.Find("Stylized professor placeholder · " + style.displayName);
        if (original == null)
        {
            Debug.LogWarning("Professor avatar root not found for " + style.displayName);
            return;
        }
        if (original.transform.Find("3D sculpted face · " + style.id) != null) return;
        resolvedLitShader = FindProjectLitShader(original);
        if (resolvedLitShader == null)
        {
            Debug.LogError("Professor avatar could not find a supported URP shader; check project render pipeline settings.");
            return;
        }

        Vector3 position = original.transform.position;
        Quaternion rotation = original.transform.rotation;
        original.SetActive(false);

        GameObject avatar = new GameObject(style.sceneObjectName);
        avatar.transform.SetPositionAndRotation(position, rotation);
        BuildStandingAvatar(avatar.transform, style);
        Debug.Log("[ProfessorAvatar] Created sculpted 3D character: " + style.displayName + " using " + resolvedLitShader.name);
    }

    private static void BuildStandingAvatar(Transform root, FacultyStyle style)
    {
        Material suit = MakeMaterial("Professor suit · " + style.id, style.suit);
        Material hair = MakeMaterial("Professor hair · " + style.id, style.hair);
        Material shirt = MakeMaterial("Professor shirt · " + style.id, new Color32(239, 239, 231, 255));
        Material tie = MakeMaterial("Professor tie · " + style.id, style.tie);
        Material skin = MakeMaterial("Professor skin · " + style.id, new Color32(220, 174, 151, 255));
        Material shoe = MakeMaterial("Professor shoes · " + style.id, new Color32(32, 35, 39, 255));

        Shape(root, PrimitiveType.Cube, "Tailored jacket", new Vector3(0, 1.25f, 0), new Vector3(0.62f, 0.76f, 0.38f), suit);
        Shape(root, PrimitiveType.Sphere, "Rounded jacket shoulders", new Vector3(0, 1.55f, 0), new Vector3(0.78f, 0.31f, 0.42f), suit);
        Shape(root, PrimitiveType.Cube, "White shirt", new Vector3(0, 1.30f, 0.201f), new Vector3(0.23f, 0.63f, 0.032f), shirt);
        Shape(root, PrimitiveType.Cube, "Tie knot", new Vector3(0, 1.58f, 0.226f), new Vector3(0.105f, 0.105f, 0.035f), tie);
        Shape(root, PrimitiveType.Cube, "Tie", new Vector3(0, 1.27f, 0.225f), new Vector3(0.09f, 0.43f, 0.035f), tie);

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.17f;
            Shape(root, PrimitiveType.Cube, "Tailored trouser", new Vector3(x, 0.66f, 0), new Vector3(0.29f, 0.78f, 0.32f), suit);
            Shape(root, PrimitiveType.Cube, "Lower leg", new Vector3(x, 0.22f, 0.015f), new Vector3(0.20f, 0.40f, 0.22f), suit);
            Shape(root, PrimitiveType.Cube, "Polished shoe", new Vector3(x, 0.08f, 0.10f), new Vector3(0.23f, 0.13f, 0.36f), shoe);
            Shape(root, PrimitiveType.Cube, "Suit sleeve", new Vector3(side * 0.40f, 1.18f, 0.015f), new Vector3(0.19f, 0.63f, 0.22f), suit);
            Shape(root, PrimitiveType.Cube, "Shirt cuff", new Vector3(side * 0.40f, 0.89f, 0.025f), new Vector3(0.18f, 0.13f, 0.20f), shirt);
            Shape(root, PrimitiveType.Sphere, "Hand", new Vector3(side * 0.40f, 0.75f, 0.035f), new Vector3(0.15f, 0.17f, 0.16f), skin);
        }

        Shape(root, PrimitiveType.Cylinder, "Neck", new Vector3(0, 1.69f, 0), new Vector3(0.14f, 0.18f, 0.14f), skin);
        // A smaller, tapered head keeps the likeness human-proportioned instead of the old oversized ball.
        SculptedHead(root, skin);
        Shape(root, PrimitiveType.Sphere, "Left ear", new Vector3(-0.185f, 1.72f, 0.005f), new Vector3(0.075f, 0.11f, 0.075f), skin);
        Shape(root, PrimitiveType.Sphere, "Right ear", new Vector3(0.185f, 1.72f, 0.005f), new Vector3(0.075f, 0.11f, 0.075f), skin);

        if (!style.bald)
        {
            float capY = style.id == "Seo" ? 1.93f : 1.89f;
            Shape(root, PrimitiveType.Sphere, style.id == "Seo" ? "Silver swept-wave hair silhouette" : "Short black hair cap",
                new Vector3(0, capY, -0.045f), style.id == "Seo" ? new Vector3(0.43f, 0.20f, 0.36f) : new Vector3(0.40f, 0.18f, 0.34f), hair);
            if (style.id == "Seo")
            {
                Material highlight = MakeMaterial("Silver hair highlights · Seo", new Color32(181, 171, 153, 255));
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape(root, PrimitiveType.Sphere, "Long temple wave", new Vector3(side * 0.17f, 1.79f, -0.02f), new Vector3(0.12f, 0.19f, 0.29f), hair);
                    Shape(root, PrimitiveType.Sphere, "Sculpted side-swept lock", new Vector3(side * 0.14f, 1.965f, 0.055f), new Vector3(0.16f, 0.075f, 0.22f), highlight);
                    Shape(root, PrimitiveType.Sphere, "Outer curl", new Vector3(side * 0.285f, 1.90f, -0.015f), new Vector3(0.095f, 0.12f, 0.17f), highlight);
                }
                Shape(root, PrimitiveType.Sphere, "Center-part wave", new Vector3(0, 1.99f, -0.035f), new Vector3(0.17f, 0.07f, 0.20f), highlight);
            }
            else
            {
                Shape(root, PrimitiveType.Sphere, "Straight front fringe", new Vector3(0, 1.83f, 0.095f), new Vector3(0.38f, 0.12f, 0.22f), hair);
            }
        }
        else
        {
            Shape(root, PrimitiveType.Sphere, "Silver temple hair left", new Vector3(-0.18f, 1.79f, -0.035f), new Vector3(0.12f, 0.15f, 0.31f), hair);
            Shape(root, PrimitiveType.Sphere, "Silver temple hair right", new Vector3(0.18f, 1.79f, -0.035f), new Vector3(0.12f, 0.15f, 0.31f), hair);
        }

        // The supplied headshots are likeness references. Build the facial features as geometry;
        // mapping the whole photograph onto the head made the earlier result look like a sticker.
        BuildFacialFeatures(root, style);
    }

    private static void SculptedHead(Transform root, Material skin)
    {
        // Profile rings create a soft jaw taper and a broader, flattering cheek/temple line.
        float[] ys = { 1.49f, 1.53f, 1.59f, 1.66f, 1.73f, 1.80f, 1.87f, 1.93f, 1.975f };
        float[] widths = { 0.035f, 0.085f, 0.13f, 0.16f, 0.177f, 0.18f, 0.165f, 0.125f, 0.035f };
        float[] depths = { 0.035f, 0.09f, 0.125f, 0.15f, 0.16f, 0.16f, 0.15f, 0.11f, 0.035f };
        const int segments = 32;
        Vector3[] vertices = new Vector3[ys.Length * segments];
        int[] triangles = new int[(ys.Length - 1) * segments * 6];
        for (int r = 0; r < ys.Length; r++)
            for (int s = 0; s < segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                vertices[r * segments + s] = new Vector3(Mathf.Sin(a) * widths[r], ys[r], Mathf.Cos(a) * depths[r]);
            }
        int t = 0;
        for (int r = 0; r < ys.Length - 1; r++)
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                int a = r * segments + s, b = r * segments + next;
                int c = (r + 1) * segments + next, d = (r + 1) * segments + s;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = d;
            }
        Mesh mesh = new Mesh { name = "Sculpted tapered professor head" };
        mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GameObject head = new GameObject("Sculpted jaw and cheek head mesh"); head.transform.SetParent(root, false);
        head.AddComponent<MeshFilter>().sharedMesh = mesh;
        head.AddComponent<MeshRenderer>().sharedMaterial = skin;
    }

    private static void BuildFacialFeatures(Transform root, FacultyStyle style)
    {
        GameObject faceGroup = new GameObject("3D sculpted face · " + style.id);
        faceGroup.transform.SetParent(root, false);
        Transform face = faceGroup.transform;
        Material skin = MakeMaterial("Professor skin · " + style.id, new Color32(220, 174, 151, 255));
        Material shadow = MakeMaterial("Professor feature shadow · " + style.id, new Color32(163, 119, 103, 255));
        Material white = MakeMaterial("Professor eye whites · " + style.id, new Color32(245, 239, 226, 255));
        Material iris = MakeMaterial("Professor iris · " + style.id, new Color32(73, 83, 78, 255));
        Material dark = MakeMaterial("Professor eyes · " + style.id, new Color32(35, 32, 31, 255));
        Material lip = MakeMaterial("Professor lips · " + style.id, new Color32(175, 121, 111, 255));
        Material hair = MakeMaterial("Professor hair · " + style.id, style.hair);
        Material glasses = MakeMaterial("Professor glasses · " + style.id, new Color32(147, 119, 79, 255));

        // Cheek and brow planes give the face a sculpted silhouette in profile as well as front-on.
        Shape(face, PrimitiveType.Sphere, "Left cheek plane", new Vector3(-0.102f, 1.665f, 0.142f), new Vector3(0.13f, 0.09f, 0.065f), skin);
        Shape(face, PrimitiveType.Sphere, "Right cheek plane", new Vector3(0.102f, 1.665f, 0.142f), new Vector3(0.13f, 0.09f, 0.065f), skin);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.082f;
            Shape(face, PrimitiveType.Sphere, "Soft eye socket", new Vector3(x, 1.777f, 0.177f), new Vector3(0.073f, 0.041f, 0.020f), shadow);
            Shape(face, PrimitiveType.Sphere, "Almond eye", new Vector3(x, 1.778f, 0.193f), new Vector3(0.058f, 0.026f, 0.020f), white);
            Shape(face, PrimitiveType.Sphere, "Iris", new Vector3(x, 1.778f, 0.210f), new Vector3(0.019f, 0.022f, 0.009f), iris);
            Shape(face, PrimitiveType.Sphere, "Pupil", new Vector3(x, 1.778f, 0.217f), new Vector3(0.009f, 0.014f, 0.005f), dark);
            Shape(face, PrimitiveType.Sphere, "Tapered brow", new Vector3(x, 1.824f, 0.181f), new Vector3(0.13f, 0.014f, 0.018f), hair);
        }

        Shape(face, PrimitiveType.Capsule, "Fine nose bridge", new Vector3(0, 1.702f, 0.203f), new Vector3(0.034f, 0.085f, 0.034f), skin);
        Shape(face, PrimitiveType.Sphere, "Refined nose tip", new Vector3(0, 1.657f, 0.232f), new Vector3(0.048f, 0.034f, 0.040f), skin);
        for (int side = -1; side <= 1; side += 2)
            Shape(face, PrimitiveType.Sphere, "Subtle nostril", new Vector3(side * 0.023f, 1.639f, 0.245f), new Vector3(0.010f, 0.007f, 0.005f), shadow);
        Shape(face, PrimitiveType.Sphere, "Upper lip", new Vector3(0, 1.585f, 0.193f), new Vector3(0.055f, 0.010f, 0.012f), lip);
        Shape(face, PrimitiveType.Sphere, "Lower lip", new Vector3(0, 1.568f, 0.192f), new Vector3(0.048f, 0.011f, 0.010f), skin);
        Shape(face, PrimitiveType.Cube, "Fine mouth line", new Vector3(0, 1.578f, 0.205f), new Vector3(0.075f, 0.004f, 0.004f), shadow);

        if (style.id == "Seo" || style.id == "Ock") BuildGlasses(face, glasses, style.id == "Ock");
    }

    private static void BuildGlasses(Transform root, Material frame, bool round)
    {
        float eyeY = 1.777f;
        float z = 0.226f;
        // Lens rims are closed polygon tubes, with a bridge and temples that visibly wrap toward the ears.
        for (int side = -1; side <= 1; side += 2)
        {
            float centerX = side * 0.083f;
            int segments = round ? 24 : 28;
            float rx = round ? 0.071f : 0.078f;
            float ry = round ? 0.052f : 0.044f;
            Vector3[] ring = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                ring[i] = new Vector3(centerX + Mathf.Cos(a) * rx, eyeY + Mathf.Sin(a) * ry, z);
            }
            Tube(root, "Fine gold spectacle rim", ring, 0.0045f, frame);
            Tube(root, "Spectacle temple", new[] {
                new Vector3(centerX + side * rx, eyeY, z),
                new Vector3(side * 0.165f, eyeY - 0.006f, 0.225f),
                new Vector3(side * 0.205f, 1.745f, 0.11f)
            }, 0.004f, frame);
        }
        Shape(root, PrimitiveType.Cube, "Fine spectacle bridge", new Vector3(0, eyeY, z), new Vector3(0.035f, 0.006f, 0.008f), frame);
    }

    private static void Tube(Transform root, string name, Vector3[] points, float radius, Material material)
    {
        GameObject go = new GameObject(name); go.transform.SetParent(root, false);
        Mesh mesh = new Mesh { name = name };
        const int sides = 6;
        Vector3[] vertices = new Vector3[points.Length * sides];
        int[] triangles = new int[(points.Length - 1) * sides * 6];
        for (int p = 0; p < points.Length; p++)
        {
            Vector3 tangent = points[Mathf.Min(p + 1, points.Length - 1)] - points[Mathf.Max(0, p - 1)];
            Vector3 axisA = Vector3.Cross(tangent.normalized, Vector3.forward).normalized;
            if (axisA.sqrMagnitude < 0.01f) axisA = Vector3.right;
            Vector3 axisB = Vector3.Cross(tangent.normalized, axisA).normalized;
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                vertices[p * sides + s] = points[p] + (axisA * Mathf.Cos(a) + axisB * Mathf.Sin(a)) * radius;
            }
        }
        int t = 0;
        for (int p = 0; p < points.Length - 1; p++) for (int s = 0; s < sides; s++)
        {
            int a = p * sides + s, b = p * sides + (s + 1) % sides;
            int c = (p + 1) * sides + s, d = (p + 1) * sides + (s + 1) % sides;
            // Keep the tube's outer face winding pointed away from the center line.
            triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
            triangles[t++] = a; triangles[t++] = d; triangles[t++] = c;
        }
        mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        MeshFilter mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = material;
    }

    private static void AddReliefFace(Transform root, Texture2D portrait, string id)
    {
        const int columns = 48;
        const int rows = 56;
        const float radiusX = 0.177f;
        const float radiusY = 0.218f;
        const float headRadiusX = 0.23f;
        const float headRadiusY = 0.28f;
        const float headRadiusZ = 0.23f;
        Vector3[] vertices = new Vector3[columns * rows];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[(columns - 1) * (rows - 1) * 6];

        for (int y = 0; y < rows; y++)
        {
            float v = y / (float)(rows - 1);
            for (int x = 0; x < columns; x++)
            {
                float u = x / (float)(columns - 1);
                float px = (u - 0.5f) * 2f * radiusX;
                float py = (v - 0.5f) * 2f * radiusY;
                float shell = Mathf.Sqrt(Mathf.Max(0.02f, 1f - px * px / (headRadiusX * headRadiusX) - py * py / (headRadiusY * headRadiusY)));
                float noseBridge = Gaussian(u, 0.50f, 0.055f) * Gaussian(v, 0.53f, 0.18f) * 0.055f;
                float noseTip = Gaussian(u, 0.50f, 0.075f) * Gaussian(v, 0.405f, 0.060f) * 0.045f;
                float cheeks = (Gaussian(u, 0.31f, 0.11f) + Gaussian(u, 0.69f, 0.11f)) * Gaussian(v, 0.43f, 0.09f) * 0.014f;
                float eyeSockets = -(Gaussian(u, 0.34f, 0.085f) + Gaussian(u, 0.66f, 0.085f)) * Gaussian(v, 0.62f, 0.045f) * 0.009f;
                int i = y * columns + x;
                vertices[i] = new Vector3(px, 1.72f + py, headRadiusZ * shell + noseBridge + noseTip + cheeks + eyeSockets + 0.005f);
                uv[i] = new Vector2(u, v);
            }
        }

        int t = 0;
        for (int y = 0; y < rows - 1; y++)
        {
            for (int x = 0; x < columns - 1; x++)
            {
                int a = y * columns + x;
                int b = a + 1;
                int c = a + columns;
                int d = c + 1;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
                triangles[t++] = a; triangles[t++] = d; triangles[t++] = c;
            }
        }

        Mesh mesh = new Mesh { name = "Sculpted photo-relief face · " + id };
        mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GameObject face = new GameObject("3D photo-textured face · " + id);
        face.transform.SetParent(root, false);
        MeshFilter filter = face.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
        MeshRenderer renderer = face.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = MakeFaceMaterial(portrait, id);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    private static float Gaussian(float x, float center, float width)
    {
        float d = (x - center) / width;
        return Mathf.Exp(-0.5f * d * d);
    }

    private static GameObject Shape(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        Collider collider = part.GetComponent<Collider>(); if (collider != null) collider.enabled = false;
        return part;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        if (Materials.TryGetValue(name, out Material cached) && cached != null) return cached;
        Shader shader = resolvedLitShader;
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null)
        {
            Debug.LogError("No supported shader found for professor material " + name);
            return null;
        }
        Material material = new Material(shader) { name = name, color = color };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        Materials[name] = material;
        return material;
    }

    private static Material MakeFaceMaterial(Texture2D texture, string id)
    {
        Material material = MakeMaterial("Professor face photo relief · " + id, Color.white);
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        material.SetFloat("_Surface", 1f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private static Shader FindProjectLitShader(GameObject excludedCharacter)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null && shader.isSupported) return shader;

        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (Renderer candidate in renderers)
        {
            if (candidate == null || candidate.transform.IsChildOf(excludedCharacter.transform)) continue;
            Material[] materials = candidate.sharedMaterials;
            foreach (Material material in materials)
            {
                if (material == null || material.shader == null || !material.shader.isSupported) continue;
                if (material.shader.name.Contains("Universal Render Pipeline")) return material.shader;
            }
        }

        shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader != null && shader.isSupported) return shader;
        shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null && shader.isSupported) return shader;
        return null;
    }
}
