#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using TMPro;

public static class CampusWorldBuilder
{
    private const string RootName = "WORLD_ART_GENERATED";
    private const string MaterialFolder = "Assets/Materials/World";
    private const string KoreanFontPath = "Assets/Materials/World/FA_AppleGothic_KoreanDynamic.asset";
    private const string OfficeKoreanFontPath = "Assets/Materials/World/FA_AppleGothic_OfficeDynamic.asset";
    private const string OfficePrefabPath = "Assets/VNB - Office Set/Prefabs/Office/";
    private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    private static TMP_FontAsset KoreanFont;

    [InitializeOnLoadMethod]
    private static void AlignOpenEndingOfficeDeskPropsOnce()
    {
        EditorApplication.delayCall += () =>
        {
            const string sessionKey = "CampusWorldBuilder.EndingOfficeDeskPropsAligned";
            if (SessionState.GetBool(sessionKey, false)) return;

            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "04_Ending_Office" || scene.isDirty) return;

            SessionState.SetBool(sessionKey, true);
            scene = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
            AlignEndingOfficeDeskProps();
        };
    }

    [MenuItem("VR Term Project/Build Polished Environments")]
    public static void BuildAll()
    {
        if (!EditorUtility.DisplayDialog("Rebuild every game scene?", "This rebuilds the corridor and all three professor rooms as well as the ending office. Use Rebuild Department Office Only to update the ending scene safely.", "Rebuild all scenes", "Cancel")) return;
        EnsureMaterials();
        EnsureKoreanFont();
        BuildHall();
        BuildSeoLab();
        BuildLeeLab();
        BuildOckLab();
        BuildEndingOffice();
        AssetDatabase.SaveAssets();
        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene("Assets/Scene/00_Hub_Corridor.unity", true),
            new EditorBuildSettingsScene("Assets/Scene/01_Stage_Seo.unity", true),
            new EditorBuildSettingsScene("Assets/Scene/02_Stage_Lee.unity", true),
            new EditorBuildSettingsScene("Assets/Scene/03_Stage_Ock.unity", true),
            new EditorBuildSettingsScene("Assets/Scene/04_Ending_Office.unity", true)
        };
        EditorSceneManager.OpenScene("Assets/Scene/00_Hub_Corridor.unity", OpenSceneMode.Single);
        Debug.Log("[CampusWorldBuilder] All five game environments have been built.");
    }

    [MenuItem("VR Term Project/Rebuild Seo Research Lab Only")]
    public static void RebuildSeoResearchLabOnly()
    {
        EnsureMaterials();
        EnsureKoreanFont();
        BuildSeoLab();
        AssetDatabase.SaveAssets();
        Debug.Log("[CampusWorldBuilder] Rebuilt only the Seo research lab.");
    }

    [MenuItem("VR Term Project/Rebuild Department Office Only")]
    public static void RebuildDepartmentOfficeOnly()
    {
        EnsureOfficeMaterials(); EnsureOfficeKoreanFont(); BuildEndingOffice(); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scene/04_Ending_Office.unity", OpenSceneMode.Single);
        Debug.Log("Rebuilt only the department office ending scene.");
    }

    [MenuItem("VR Term Project/Align Ending Office Desk Props")]
    public static void AlignEndingOfficeDeskProps()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "04_Ending_Office")
        {
            Debug.LogWarning("Open the ending office scene before aligning its desk props.");
            return;
        }

        int aligned = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (!candidate.name.EndsWith(" desk")) continue;
                string station = candidate.name.Substring(0, candidate.name.Length - " desk".Length);
                if (!TryGetRendererBounds(candidate.gameObject, out Bounds deskBounds)) continue;
                float desktopY = deskBounds.max.y;

                AlignPropToDesktop(FindSceneObject(scene, station + " computer"), desktopY, candidate.rotation, ref aligned);
                AlignPropToDesktop(FindSceneObject(scene, station + " phone"), desktopY, candidate.rotation, ref aligned);
                AlignPropToDesktop(FindSceneObject(scene, station + " printer"), desktopY, candidate.rotation, ref aligned);
            }
        }

        if (aligned == 0)
        {
            Debug.LogWarning("No ending-office workstation props were found to align.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Aligned {aligned} office desk props flush to the actual desktop surfaces.");
    }

    private static GameObject FindSceneObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == objectName) return child.gameObject;
        return null;
    }

    private static void AlignPropToDesktop(GameObject prop, float desktopY, Quaternion facing, ref int aligned)
    {
        if (prop == null) return;
        float previousY = prop.transform.position.y;
        prop.transform.rotation = facing;
        PlaceAssetOnDesktop(prop, desktopY);
        aligned++;
        Debug.Log($"Placed {prop.name}: y {previousY:F3} → {prop.transform.position.y:F3}, tabletop y {desktopY:F3}.");
    }

    private static void PlaceAssetOnDesktop(GameObject prop, float desktopY)
    {
        if (prop == null || !TryGetRendererBounds(prop, out Bounds propBounds)) return;
        prop.transform.position += Vector3.up * (desktopY + 0.015f - propBounds.min.y);
    }

    private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static void EnsureOfficeKoreanFont()
    {
        KoreanFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OfficeKoreanFontPath);
        if(KoreanFont!=null && KoreanFont.atlasTextures!=null && KoreanFont.atlasTextures.Length>0 && KoreanFont.atlasTextures[0]!=null)return;
        Font source=AssetDatabase.LoadAssetAtPath<Font>("Assets/AppleGothic.ttf");
        if(source==null){Debug.LogError("AppleGothic.ttf is missing; office labels need a Korean font.");return;}
        KoreanFont=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
        if(KoreanFont==null){Debug.LogError("Could not create the office Korean font.");return;}
        KoreanFont.name="FA_AppleGothic_OfficeDynamic"; AssetDatabase.CreateAsset(KoreanFont,OfficeKoreanFontPath);
        if(KoreanFont.material!=null)AssetDatabase.AddObjectToAsset(KoreanFont.material,OfficeKoreanFontPath);
        if(KoreanFont.atlasTextures!=null)foreach(Texture2D atlas in KoreanFont.atlasTextures)if(atlas!=null)AssetDatabase.AddObjectToAsset(atlas,OfficeKoreanFontPath);
        EditorUtility.SetDirty(KoreanFont);
    }

    private static void EnsureKoreanFont()
    {
        KoreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (KoreanFont != null && KoreanFont.atlasTextures != null && KoreanFont.atlasTextures.Length > 0 && KoreanFont.atlasTextures[0] != null) return;
        if (KoreanFont != null)
        {
            AssetDatabase.DeleteAsset(KoreanFontPath);
            KoreanFont = null;
        }
        Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/AppleGothic.ttf");
        if (source == null)
        {
            Debug.LogError("AppleGothic.ttf is missing; Korean text cannot be generated.");
            return;
        }
        KoreanFont = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        if (KoreanFont == null)
        {
            Debug.LogError("Failed to create the dynamic Korean TMP font asset.");
            return;
        }
        KoreanFont.name = "FA_AppleGothic_KoreanDynamic";
        AssetDatabase.CreateAsset(KoreanFont, KoreanFontPath);
        if (KoreanFont.material != null) AssetDatabase.AddObjectToAsset(KoreanFont.material, KoreanFontPath);
        if (KoreanFont.atlasTextures != null)
            foreach (Texture2D atlas in KoreanFont.atlasTextures)
                if (atlas != null) AssetDatabase.AddObjectToAsset(atlas, KoreanFontPath);
        EditorUtility.SetDirty(KoreanFont);
        AssetDatabase.SaveAssets();
    }

    private static void EnsureOfficeMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "World");
        Mats.Clear();
        string[] names = { "Terrazzo", "Ivory", "WarmWhite", "Oak", "OakLight", "Brass", "BlackMetal", "GlassBlue", "Midnight", "Blue", "BlueLight", "Green", "Paper", "Coral", "Screen", "Whiteboard" };
        foreach (string n in names) Mats[n] = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_" + n + ".mat");
        AddMat("OfficeFloor", new Color32(174,183,185,255), .18f);
        AddMat("OfficeWall", new Color32(187,201,202,255), .14f);
        AddMat("OfficeFeature", new Color32(44,72,81,255), .24f);
        AddMat("OfficeWood", new Color32(91,68,55,255), .34f);
        AddMat("OfficeWoodLight", new Color32(153,121,91,255), .28f);
        AddMat("OfficeNavy", new Color32(28,46,62,255), .26f);
        AddMat("OfficeBrass", new Color32(183,148,85,255), .66f);
        AddMat("OfficePaper", new Color32(238,236,224,255), .08f);
        AddMat("OfficeScreen", new Color32(20,34,45,255), .35f, new Color(.08f,.22f,.3f));
        Mats["Terrazzo"]=Mats["OfficeFloor"]; Mats["Ivory"]=Mats["OfficeWall"]; Mats["WarmWhite"]=Mats["OfficePaper"];
        Mats["Oak"]=Mats["OfficeWood"]; Mats["OakLight"]=Mats["OfficeWoodLight"]; Mats["Brass"]=Mats["OfficeBrass"];
        Mats["Midnight"]=Mats["OfficeNavy"]; Mats["Blue"]=Mats["OfficeFeature"]; Mats["Screen"]=Mats["OfficeScreen"];
    }

    private static void EnsureMaterials()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "World");
        Mats.Clear();
        AddMat("Midnight", new Color32(24, 39, 58, 255), 0.22f);
        AddMat("Blue", new Color32(27, 89, 145, 255), 0.24f);
        AddMat("BlueLight", new Color32(83, 157, 204, 255), 0.2f, new Color(0.08f, 0.2f, 0.34f));
        AddMat("QuestNeon", new Color32(30, 226, 255, 255), 0.2f, new Color(0.02f, 0.72f, 0.95f));
        AddMat("Ivory", new Color32(226, 220, 204, 255), 0.15f);
        AddMat("WarmWhite", new Color32(246, 242, 231, 255), 0.12f);
        AddMat("Concrete", new Color32(163, 169, 165, 255), 0.2f);
        AddMat("Terrazzo", new Color32(194, 190, 177, 255), 0.2f);
        AddMat("Oak", new Color32(137, 94, 59, 255), 0.28f);
        AddMat("OakLight", new Color32(180, 134, 88, 255), 0.26f);
        AddMat("Brass", new Color32(193, 155, 82, 255), 0.65f);
        AddMat("BlackMetal", new Color32(44, 51, 56, 255), 0.72f);
        AddMat("GlassBlue", new Color32(80, 146, 177, 180), 0.68f);
        AddMat("Paper", new Color32(244, 239, 220, 255), 0.05f);
        AddMat("Coral", new Color32(208, 107, 82, 255), 0.1f);
        AddMat("Green", new Color32(80, 119, 91, 255), 0.16f);
        AddMat("Screen", new Color32(35, 62, 76, 255), 0.35f, new Color(0.03f, 0.14f, 0.19f));
        AddMat("Can", new Color32(53, 125, 88, 255), 0.5f);
        AddMat("UsbGold", new Color32(218, 177, 68, 255), 0.72f, new Color(0.18f, 0.12f, 0.02f));
        AddMat("UsbBlue", new Color32(48, 100, 149, 255), 0.55f);
        AddMat("UsbRed", new Color32(164, 66, 59, 255), 0.48f);
        AddMat("Whiteboard", new Color32(231, 235, 228, 255), 0.24f);
        AddMat("ProfessorSkin", new Color32(220, 174, 151, 255), 0.18f);
        AddMat("ProfessorSuitSeo", new Color32(36, 43, 57, 255), 0.34f);
        AddMat("ProfessorSuitLee", new Color32(45, 52, 49, 255), 0.26f);
        AddMat("ProfessorSuitOck", new Color32(59, 61, 62, 255), 0.24f);
        AddMat("ProfessorHairSeo", new Color32(145, 137, 124, 255), 0.22f);
        AddMat("ProfessorHairHighlightSeo", new Color32(181, 171, 153, 255), 0.25f);
        AddMat("ProfessorHairLee", new Color32(27, 29, 28, 255), 0.1f);
        AddMat("ProfessorHairOck", new Color32(117, 118, 116, 255), 0.16f);
        AddMat("ProfessorShirt", new Color32(239, 239, 231, 255), 0.12f);
        AddMat("ProfessorTieSeo", new Color32(61, 44, 71, 255), 0.22f);
        AddMat("ProfessorTieLee", new Color32(38, 50, 68, 255), 0.22f);
        AddMat("ProfessorTieOck", new Color32(91, 51, 57, 255), 0.2f);
        AddMat("ProfessorEyeWhite", new Color32(245, 239, 226, 255), 0.12f);
        AddMat("ProfessorEye", new Color32(67, 76, 72, 255), 0.12f);
        AddMat("ProfessorFaceShadow", new Color32(137, 91, 80, 255), 0.12f);
        AddMat("ProfessorLip", new Color32(151, 91, 87, 255), 0.12f);
        AddMat("ProfessorGlasses", new Color32(147, 119, 79, 255), 0.78f);
    }

    private static void AddMat(string name, Color color, float smoothness, Color? emission = null)
    {
        string path = MaterialFolder + "/M_" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader) { name = "M_" + name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color); else mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        Mats[name] = mat;
    }

    private static GameObject NewRoot(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        // Previous ExecuteAlways avatar previews were saved as separate scene
        // roots. Remove those stale previews so a rebuild cannot stack them
        // over the character created beneath WORLD_ART_GENERATED.
        string[] staleAvatarNames = {
            "서정일 교수님 · 정밀 연구 캐릭터",
            "이양민 교수님 · 심야 연구 캐릭터",
            "옥수열 교수님 · 데이터 보관실 캐릭터"
        };
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            foreach (string staleName in staleAvatarNames)
                if (sceneRoot.name == staleName)
                {
                    Object.DestroyImmediate(sceneRoot);
                    break;
                }
        }
        GameObject root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        return root;
    }

    private static void Save(string path, GameObject root)
    {
        Scene scene = root.scene;
        ConfigureScene(scene.name == "02_Stage_Lee" ? 0.18f : scene.name.Contains("Stage") ? 0.55f : scene.name == "04_Ending_Office" ? 0.48f : 0.72f);
        if(scene.name=="02_Stage_Lee") { RenderSettings.ambientLight=new Color(.13f,.17f,.24f); RenderSettings.fogColor=new Color(.055f,.075f,.11f); RenderSettings.fogDensity=.012f; }
        if(scene.name=="04_Ending_Office") { RenderSettings.ambientLight=new Color(.43f,.50f,.55f); RenderSettings.fogColor=new Color(.58f,.65f,.68f); RenderSettings.fogDensity=.003f; }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
    }

    private static void ConfigureScene(float ambient)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(ambient, ambient * 0.95f, ambient * 0.86f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.68f, 0.70f, 0.69f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.006f;
    }

    private static void BuildHall()
    {
        const string path = "Assets/Scene/00_Hub_Corridor.unity";
        GameObject root = NewRoot(path);
        GameObject trim = Group(root, "Architecture · Warm stone and campus blue");
        Box(trim, "Ceiling soffit", new Vector3(0, 4.55f, 0), new Vector3(9.9f, 0.18f, 30f), "Ivory");
        Box(trim, "Continuous navy dado · left", new Vector3(-3.91f, 0.43f, 0), new Vector3(0.10f, 0.86f, 29.8f), "Midnight");
        Box(trim, "Continuous navy dado · right", new Vector3(3.91f, 0.43f, 0), new Vector3(0.10f, 0.86f, 29.8f), "Midnight");
        Box(trim, "Brass reveal · left", new Vector3(-3.84f, 0.91f, 0), new Vector3(0.025f, 0.025f, 29.7f), "Brass");
        Box(trim, "Brass reveal · right", new Vector3(3.84f, 0.91f, 0), new Vector3(0.025f, 0.025f, 29.7f), "Brass");
        Box(trim, "Runner", new Vector3(0, 0.061f, 0), new Vector3(2.25f, 0.025f, 29.7f), "Blue");
        for (int z = -13; z <= 13; z += 2)
        {
            Box(trim, "Terrazzo joint", new Vector3(0, 0.078f, z), new Vector3(9.8f, 0.006f, 0.018f), "Ivory");
            Box(trim, "Ceiling light housing", new Vector3(0, 4.42f, z), new Vector3(1.35f, 0.035f, 0.62f), "WarmWhite");
            Box(trim, "Ceiling light diffuser", new Vector3(0, 4.395f, z), new Vector3(1.20f, 0.012f, 0.47f), "BlueLight");
        }
        AddPointLight(trim, "Warm ceiling wash", new Vector3(0, 3.9f, 0), new Color(1f, 0.87f, 0.68f), 2.0f, 8f, true);
        AddPointLight(trim, "Cool corridor fill", new Vector3(0, 3.8f, 9), new Color(0.62f, 0.78f, 1f), 1.2f, 7f);
        AddPointLight(trim, "Warm corridor fill", new Vector3(0, 3.8f, -9), new Color(1f, 0.78f, 0.56f), 1.2f, 7f);

        SidePlaque(root, -1, -4, "01", "서정일 교수 연구실", "규격과 정리정돈 · 난이도 ★★★", "기초설계", "Blue");
        SidePlaque(root, -1, 4, "02", "이양민 교수 연구실", "메일 확인 · 난이도 ★★★★", "컴퓨터구조", "Coral");
        SidePlaque(root, 1, -4, "03", "옥수열 교수 연구실", "잃어버린 연구 데이터 · 난이도 ★★", "자료구조", "Green");
        SidePlaque(root, 1, 4, "04", "학과사무실", "최종 성적 확인", "CSE OFFICE", "Brass");
        WallPoster(root, -1, -10.8f, "DONG-A UNIVERSITY", "컴퓨터공학과 · 2026학년도 2학기\n연구실 안전 수칙 / 세미나 일정 / 학과 공지", "Blue");
        WallPoster(root, 1, 9.2f, "CSE STUDENT UNION", "학우 여러분, 이번 주 세미나에 초대합니다\n졸업작품 전시 · 코딩 클리닉 · 야식 모임", "Coral");
        AddVendingMachine(root, new Vector3(-3.52f, 0, 11.2f));
        AddBench(root, new Vector3(3.45f, 0, -10.8f), -90f);
        AddPlant(root, new Vector3(3.38f, 0, 12.4f));
        AddPlant(root, new Vector3(-3.4f, 0, -12.8f));
        AddFireCabinet(root, new Vector3(3.87f, 1.15f, 0.2f));
        AddHallwayStudents(root);
        ConfigureHallEnd();
        AddHallCameraAndController();
        Save(path, root);
    }

    private static void AddHallwayStudents(GameObject root)
    {
        // Background students make the corridor feel inhabited while staying clear
        // of the central walking lane and every quest/door trigger.
        AddHallwayStudent(root, "Character 08", new Vector3(-3.12f, 0, -9.95f), 270f, "학과 공지 확인 중");
        AddHallwayStudent(root, "Character 06", new Vector3(-2.88f, 0, 10.25f), 270f, "자판기 앞에서 잠깐 휴식");
        AddHallwayStudent(root, "Character 03", new Vector3(3.08f, 0, -9.72f), 90f, "세미나 시작을 기다리는 중");
    }

    private static void AddHallwayStudent(GameObject root, string characterId, Vector3 position, float yaw, string caption)
    {
        string prefabPath = "Assets/Hodaart/HodaartLowPolyCharacterCollection3/Prefabs/" + characterId + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("Optional hallway character prefab was not found: " + prefabPath);
            return;
        }

        GameObject student = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.scene);
        student.name = "Background student · " + characterId;
        student.transform.SetParent(root.transform, true);
        student.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        Text(root, "Student activity caption", caption, position + new Vector3(0, 2.12f, 0), yaw, 0.105f, "Midnight", TextAlignmentOptions.Center);
    }

    private static void SidePlaque(GameObject root, int side, float z, string number, string title, string subtitle, string course, string accent)
    {
        float x = side < 0 ? -3.78f : 3.78f;
        float yaw = side < 0 ? 90f : -90f;
        Vector3 pos = new Vector3(x, 2.05f, z);
        GameObject board = Box(Group(root, "Door identity · " + number), "Enamel plaque", pos, new Vector3(0.065f, 0.72f, 2.35f), "Midnight");
        Box(board.transform.parent.gameObject, "Plaque blue accent", pos + new Vector3(side * -0.043f, 0, 0.95f), new Vector3(0.035f, 0.72f, 0.08f), accent);
        Text(board.transform.parent.gameObject, "Office title", title, pos + new Vector3(side * -0.047f, 0.14f, 0), yaw, 0.30f, "WarmWhite", TextAlignmentOptions.Center);
        Text(board.transform.parent.gameObject, "Office course", course + "   /   " + number, pos + new Vector3(side * -0.05f, -0.02f, 0), yaw, 0.18f, "Brass", TextAlignmentOptions.Center);
        Text(board.transform.parent.gameObject, "Office descriptor", subtitle, pos + new Vector3(side * -0.05f, -0.20f, 0), yaw, 0.115f, "Paper", TextAlignmentOptions.Center);
        // A small readiness meter ties the plaques into the game premise.
        for (int i = 0; i < 5; i++) Box(board.transform.parent.gameObject, "Affinity pip " + i,
            pos + new Vector3(side * -0.055f, -0.30f, -0.68f + i * 0.22f), new Vector3(0.035f, 0.045f, 0.16f), i < 2 ? accent : "BlackMetal");
    }

    private static void WallPoster(GameObject root, int side, float z, string heading, string copy, string accent)
    {
        float x = side < 0 ? -3.86f : 3.86f;
        float yaw = side < 0 ? 90f : -90f;
        Vector3 p = new Vector3(x, 2.05f, z);
        GameObject g = Group(root, "Student noticeboard · " + heading);
        Box(g, "Noticeboard frame", p, new Vector3(0.08f, 1.38f, 2.65f), "Oak");
        Box(g, "Noticeboard felt", p + new Vector3(-side * 0.045f, 0, 0), new Vector3(0.025f, 1.24f, 2.5f), "Paper");
        Box(g, "Header stripe", p + new Vector3(-side * 0.068f, 0.44f, 0), new Vector3(0.02f, 0.26f, 2.45f), accent);
        Text(g, "Notice header", heading, p + new Vector3(-side * 0.085f, 0.42f, 0), yaw, 0.28f, "WarmWhite", TextAlignmentOptions.Center);
        Text(g, "Notice content", copy, p + new Vector3(-side * 0.075f, -0.12f, 0), yaw, 0.15f, "Midnight", TextAlignmentOptions.Center);
        for (int i = 0; i < 3; i++) Box(g, "Pinned paper " + i, p + new Vector3(-side * 0.067f, -0.42f, -0.76f + i * 0.72f), new Vector3(0.015f, 0.28f, 0.55f), i == 1 ? "BlueLight" : "Ivory");
    }

    private static void ConfigureHallEnd()
    {
        GameObject endDoor = GameObject.Find("Door_Ending");
        if (endDoor != null)
        {
            endDoor.transform.position = new Vector3(0, 1.5f, 14.78f);
            endDoor.transform.localScale = new Vector3(2.35f, 3f, 0.2f);
            BoxCollider[] colliders = endDoor.GetComponents<BoxCollider>();
            foreach (BoxCollider c in colliders)
            {
                if (c.isTrigger) { c.center = Vector3.zero; c.size = new Vector3(0.95f, 0.85f, 10.0f); }
                else { c.center = Vector3.zero; c.size = Vector3.one; }
            }
            SceneChange change = endDoor.GetComponent<SceneChange>();
            if (change != null) { change.promptMessage = "[E] 학과사무실에서 최종 성적 확인"; change.requiresAllMissions = true; }
        }
        GameObject front = GameObject.Find("Wall_Front");
        if (front != null)
        {
            front.transform.position = new Vector3(-2.65f, 1.5f, 15f);
            front.transform.localScale = new Vector3(2.7f, 5f, 0.2f);
            GameObject rightSegment = Box(GameObject.Find(RootName), "Hall end wall · right segment", new Vector3(2.65f, 1.5f, 15f), new Vector3(2.7f, 5f, 0.2f), "Ivory");
            rightSegment.AddComponent<BoxCollider>();
        }
        GameObject oldWindow = GameObject.Find("Window"); if (oldWindow != null) oldWindow.SetActive(false);
        GameObject art = GameObject.Find(RootName);
        Box(art, "End portal surround", new Vector3(0, 1.5f, 14.83f), new Vector3(2.65f, 3.15f, 0.08f), "Oak");
        Box(art, "End portal canopy", new Vector3(0, 3.35f, 14.68f), new Vector3(2.95f, 0.12f, 0.48f), "Blue");
        Text(art, "Department office portal", "CSE  ·  학과사무실", new Vector3(0, 3.38f, 14.40f), 0, 0.24f, "WarmWhite", TextAlignmentOptions.Center);
    }

    private static void AddHallCameraAndController()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        cam.transform.position = new Vector3(0, 1.62f, -12.4f);
        cam.transform.rotation = Quaternion.identity;
        cam.fieldOfView = 72f;
        cam.nearClipPlane = 0.06f;
        PlayerMove movement = cam.GetComponent<PlayerMove>();
        if (movement == null) movement = cam.gameObject.AddComponent<PlayerMove>();
        CharacterController cc = cam.GetComponent<CharacterController>();
        if (cc == null) cc = cam.gameObject.AddComponent<CharacterController>();
        cc.height = 1.72f; cc.radius = 0.28f; cc.center = new Vector3(0, -0.78f, 0); cc.stepOffset = 0.3f;
        Rigidbody rb = cam.GetComponent<Rigidbody>(); if (rb != null) Object.DestroyImmediate(rb);
        SphereCollider sphere = cam.GetComponent<SphereCollider>(); if (sphere != null) Object.DestroyImmediate(sphere);
        cam.tag = "MainCamera";
    }

    private static void BuildSeoLab()
    {
        GameObject root = NewRoot("Assets/Scene/01_Stage_Seo.unity");
        BuildLabShell(root, "서정일 교수 연구실 · 정밀 실험실", "Blue");
        Desk(root, new Vector3(0, 0, 1.2f), "Main workbench", "OakLight");
        Desk(root, new Vector3(-3.35f, 0, 2.0f), "Reference desk", "Oak");
        AddProfessor(root, new Vector3(0, 0, 3.35f), "서정일 교수님");
        AddNameplate(root, new Vector3(0, 1.10f, 1.82f), "서정일  /  연구 기본기");
        OfficeChair(root, new Vector3(0, 0, 4.25f), "Advisor chair");
        Shelf(root, new Vector3(4.55f, 0, 3.1f), "File archive", 5);
        Whiteboard(root, new Vector3(-4.95f, 2.35f, 1.1f), 90f, "LAB STANDARD OPERATING PROCEDURE", "01  LABEL EACH SAMPLE\n02  ALIGN TO THE GRID\n03  RETURN TO STORAGE");
        AddLaptop(root, new Vector3(0, 1.1f, 0.65f), "SCREEN");
        AddMicroscope(root, new Vector3(-1.4f, 1.1f, 1.5f));
        AddFlask(root, new Vector3(-0.65f, 1.1f, 1.65f), "BlueLight");
        AddPaperStack(root, new Vector3(1.45f, 1.1f, 1.45f), 3);
        AddMug(root, new Vector3(2.15f, 1.1f, 0.65f));
        AddClock(root, new Vector3(0, 3.75f, 6.72f));
        AddRoomPlant(root, new Vector3(4.7f, 0, -3.1f));
        // Six distinct props begin in visible disarray between the workbench, floor edge and archive desk.
        AddArrangementItem(root, "현미경", new Vector3(-3.8f, 0.08f, -0.4f), "microscope");
        AddArrangementItem(root, "시약 샘플", new Vector3(3.45f, 0.08f, -1.8f), "sample");
        AddArrangementItem(root, "논문 정리함", new Vector3(3.55f, 0.08f, 4.2f), "archive");
        AddArrangementItem(root, "커피잔", new Vector3(-4.3f, 0.08f, 4.3f), "mug");
        AddArrangementItem(root, "실험 기록지", new Vector3(4.25f, 0.08f, 0.0f), "papers");
        AddArrangementItem(root, "버니어 캘리퍼스", new Vector3(-4.1f, 0.08f, 1.1f), "caliper");
        string[] itemIds = { "현미경", "시약 샘플", "논문 정리함", "커피잔", "실험 기록지", "버니어 캘리퍼스" };
        for (int i = 0; i < itemIds.Length; i++)
            AddPlacementMarker(root, itemIds[i], new Vector3(-1.30f + i * 0.52f, 1.02f, 1.25f));
        GameObject mission = new GameObject("Mission · Order and alignment"); mission.transform.SetParent(root.transform, false); mission.AddComponent<OrderAndAlignmentMission>();
        StageTimer oldTimer = Object.FindFirstObjectByType<StageTimer>(); if (oldTimer != null) Object.DestroyImmediate(oldTimer);
        AddRoomCamera("01_Stage_Seo");
        Save("Assets/Scene/01_Stage_Seo.unity", root);
    }

    private static void BuildLeeLab()
    {
        GameObject root = NewRoot("Assets/Scene/02_Stage_Lee.unity");
        BuildLabShell(root, "이양민 교수 연구실 · 심야 컴퓨팅 랩", "Coral");
        foreach(Light existingLight in root.GetComponentsInChildren<Light>()) existingLight.intensity*=.24f;
        Desk(root, new Vector3(0.2f, 0, 0.9f), "Multi-monitor workstation", "Midnight");
        Desk(root, new Vector3(-3.4f, 0, 2.5f), "Graduate desk", "Oak");
        AddProfessor(root, new Vector3(0.2f, 0, 3.15f), "이양민 교수님");
        AddNameplate(root, new Vector3(0.2f, 1.10f, 1.55f), "이양민  /  메일 확인했나?");
        OfficeChair(root, new Vector3(0.2f, 0, 4.2f), "Advisor chair");
        Shelf(root, new Vector3(4.6f, 0, 3.2f), "Paper overflow", 3);
        Whiteboard(root, new Vector3(-4.95f, 2.25f, 1.0f), 90f, "INBOX  148   /   DEADLINES  07", "메일 확인했나?\n초안 수정 → 오타 정리 → 답장\n마감 23:59 (어제)");
        for (int i = 0; i < 3; i++) AddMonitor(root, new Vector3(-1.25f + i * 1.2f, 1.25f, 0.1f), i);
        AddPaperStack(root, new Vector3(-0.5f, 1.1f, 1.35f), 5);
        AddPaperStack(root, new Vector3(2.15f, 1.1f, 1.75f), 4);
        AddKeyboard(root,new Vector3(-.1f,1.12f,.88f));
        AddDeskLamp(root,new Vector3(2.05f,1.1f,1.3f));
        AddPointLight(root,"Desk lamp · warm pool",new Vector3(2.05f,2.25f,1.15f),new Color(1f,.68f,.31f),2.6f,4.2f,true);
        AddSpotLight(root,"Ceiling task spot · monitor glow",new Vector3(.25f,4.25f,1.2f),new Color(.38f,.68f,1f),3.4f,9f,54f);
        AddPointLight(root,"Monitor spill · cyan",new Vector3(.15f,1.75f,.12f),new Color(.16f,.64f,1f),1.25f,3.5f);
        for(int i=0;i<5;i++) AddCan(root,new Vector3(-2.35f+i*.26f,.03f,2.95f+((i%2)*.18f)));
        for(int i=0;i<4;i++) Box(root,"Overnight patch note · " + i,new Vector3(-2.2f+i*.72f,1.12f,1.38f+(i%2)*.27f),new Vector3(.52f,.025f,.35f),i%2==0?"Paper":"WarmWhite");
        AddCan(root, new Vector3(1.35f, 1.1f, 0.45f));
        AddCan(root, new Vector3(-2.8f, 0.03f, 2.8f));
        Refrigerator(root, new Vector3(4.55f, 0, -2.8f));
        AddWallClock(root, new Vector3(0, 3.75f, 6.72f));
        AddRoomPlant(root, new Vector3(-4.65f, 0, -3.1f));
        GameObject mission = new GameObject("Mission · Energy and rapid replies"); mission.transform.SetParent(root.transform, false); mission.AddComponent<LateNightMailMission>();
        AddRoomCamera("02_Stage_Lee");
        Save("Assets/Scene/02_Stage_Lee.unity", root);
    }

    private static void BuildOckLab()
    {
        GameObject root = NewRoot("Assets/Scene/03_Stage_Ock.unity");
        BuildLabShell(root, "옥수열 교수 연구실 · 연구 데이터 보관실", "Green");
        Desk(root, new Vector3(0.3f, 0, 1.0f), "Research desk", "Oak");
        AddProfessor(root, new Vector3(0.3f, 0, 3.15f), "옥수열 교수님");
        AddNameplate(root, new Vector3(0.3f, 1.10f, 1.4f), "옥수열  /  학회 발표 D–1");
        OfficeChair(root, new Vector3(0.3f, 0, 4.2f), "Advisor chair");
        Shelf(root, new Vector3(-4.6f, 0, 2.4f), "Archive A", 6);
        Shelf(root, new Vector3(4.6f, 0, 2.4f), "Archive B", 6);
        Whiteboard(root, new Vector3(0, 2.35f, 6.72f), 0f, "INTERNATIONAL CONFERENCE · T–01:00", "발표 자료 최종 확인\n연구 데이터 USB 분실\n마지막 기억: 책상 근처");
        AddLaptop(root, new Vector3(0.5f, 1.1f, 0.5f), "CONFERENCE FINAL");
        AddPaperStack(root, new Vector3(-1.35f, 1.1f, 1.3f), 5);
        AddPaperStack(root, new Vector3(2.1f, 1.1f, 1.55f), 3);
        AddBoxStack(root, new Vector3(2.9f, 0, 3.0f));
        Vector3[] usbPositions = {
            new Vector3(-1.05f, 0.78f, 0.48f),
            new Vector3(-4.45f, 1.20f, 2.65f),
            new Vector3(2.10f, 1.17f, 1.72f),
            new Vector3(2.75f, 0.78f, 3.35f)
        };
        string[] usbLabels = { "영화가 들어있는 USB", "텅 빈 USB", "지난 학기 발표 USB", "동아대 황금 연구 USB" };
        string[] usbMaterials = { "UsbBlue", "UsbRed", "BlackMetal", "UsbGold" };
        int authenticIndex = usbPositions.Length - 1;
        SearchableUSB[] hiddenUsb = new SearchableUSB[usbPositions.Length];
        for (int i = 0; i < usbPositions.Length; i++)
        {
            hiddenUsb[i] = AddUSB(root, usbPositions[i], usbMaterials[i], usbLabels[i], i == authenticIndex);
            hiddenUsb[i].gameObject.SetActive(false);
        }
        SearchSpot[] searchSpots = {
            AddSearchSpot(root, "책상 서랍", "서랍", new Vector3(-1.05f, 0.72f, 0.68f), new Vector3(0.72f, 0.34f, 0.16f), new[] { hiddenUsb[0] }, "낡은 메모만 남아 있습니다."),
            AddSearchSpot(root, "기록 책장", "책장", new Vector3(-4.42f, 1.08f, 2.48f), new Vector3(0.70f, 0.38f, 0.14f), new[] { hiddenUsb[1] }, "논문 사이를 더 살펴봅니다."),
            AddSearchSpot(root, "무너진 논문 더미", "논문 더미", new Vector3(2.08f, 1.04f, 1.58f), new Vector3(0.76f, 0.30f, 0.16f), new[] { hiddenUsb[2] }, "종이 더미 아래를 확인합니다."),
            AddSearchSpot(root, "보관 상자", "보관 상자", new Vector3(2.76f, 0.82f, 3.15f), new Vector3(0.72f, 0.30f, 0.16f), new[] { hiddenUsb[3] }, "상자 안쪽에서 금속이 반짝입니다."),
            AddSearchSpot(root, "교수님 의자 밑", "의자 밑", new Vector3(0.3f, 0.18f, 4.35f), new Vector3(0.78f, 0.12f, 0.72f), new SearchableUSB[0], "먼지만 쌓여 있습니다.")
        };
        // The runtime mission shuffles these physical USB props among the search
        // locations on every visit. The fifth clue intentionally has no USB and
        // costs a small amount of score.
        AddRoomPlant(root, new Vector3(0, 0, -3.8f));
        Text(root,"Ock worried thought","…USB가 어디 갔지?",new Vector3(.3f,2.65f,3.0f),180f,.15f,"Coral",TextAlignmentOptions.Center);
        Cylinder(root,"Forgotten coffee ring",new Vector3(1.75f,1.11f,.95f),new Vector3(.28f,.006f,.28f),"Oak");
        GameObject mission = new GameObject("Mission · Lost conference USB"); mission.transform.SetParent(root.transform, false); mission.AddComponent<LostUSBMission>();
        AddRoomCamera("03_Stage_Ock");
        Save("Assets/Scene/03_Stage_Ock.unity", root);
    }

    private static void BuildEndingOffice()
    {
        GameObject root = NewRoot("Assets/Scene/04_Ending_Office.unity");
        BuildLabShell(root, "컴퓨터공학과 학과 행정실 · 성적/졸업 상담", "OfficeBrass");
        SetOfficeMaterial(root,"Polished floor","OfficeFloor"); SetOfficeMaterial(root,"Area rug","OfficeNavy");
        Transform runner=FindOfficePart(root,"Area rug"); if(runner!=null) runner.localScale=new Vector3(3.0f,.025f,11.4f);
        SetOfficeMaterial(root,"Left wall","OfficeWall"); SetOfficeMaterial(root,"Right wall","OfficeWall");
        SetOfficeMaterial(root,"Front wall left","OfficeWall"); SetOfficeMaterial(root,"Front wall right","OfficeWall"); SetOfficeMaterial(root,"Front wall above door","OfficeWall");
        SetOfficeMaterial(root,"Back wall","OfficeFeature"); SetOfficeMaterial(root,"Ceiling","OfficePaper");
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name=="Ceiling light diffuser") t.gameObject.SetActive(false);

        // Cool sage walls, walnut service wall and a clear central aisle make this read as an admin suite.
        Box(root,"Office walnut feature wall",new Vector3(0,1.65f,7.48f),new Vector3(11.1f,3.0f,.09f),"OfficeWood");
        Box(root,"Office upper feature panel",new Vector3(0,3.13f,7.48f),new Vector3(11.1f,.82f,.08f),"OfficeFeature");
        Box(root,"Office brass wall rail",new Vector3(0,2.68f,7.53f),new Vector3(11f,.035f,.04f),"OfficeBrass");
        Box(root,"Admin identity plaque",new Vector3(0,3.15f,7.39f),new Vector3(7.6f,.76f,.12f),"OfficeNavy");
        Box(root,"Admin identity plaque · gold rule",new Vector3(0,3.53f,7.31f),new Vector3(7.5f,.025f,.025f),"OfficeBrass");
        Text(root,"Office identity plaque","DONG-A UNIVERSITY  ·  COMPUTER ENGINEERING",new Vector3(0,3.25f,7.25f),0,.17f,"OfficePaper",TextAlignmentOptions.Center);
        Text(root,"Office identity subtitle","학과 행정실  /  STUDENT SERVICES",new Vector3(0,2.98f,7.25f),0,.14f,"OfficePaper",TextAlignmentOptions.Center);

        // Four staff stations line opposite side walls and face inward; no classroom rows.
        OfficeWorkstation(root,new Vector3(-4.42f,0,1.35f),true,"수강·학적"); OfficeWorkstation(root,new Vector3(-4.42f,0,4.05f),true,"졸업·장학");
        OfficeWorkstation(root,new Vector3(4.42f,0,1.35f),false,"성적·증명"); OfficeWorkstation(root,new Vector3(4.42f,0,4.05f),false,"학생 상담");
        Box(root,"Reception stone counter",new Vector3(0,1.02f,5.95f),new Vector3(4.6f,.14f,.92f),"OfficeWoodLight");
        Box(root,"Reception paneled front",new Vector3(0,.53f,5.56f),new Vector3(4.45f,.86f,.12f),"OfficeNavy");
        Box(root,"Reception brass inlay",new Vector3(0,.98f,5.47f),new Vector3(4.52f,.035f,.035f),"OfficeBrass");
        AddMonitor(root,new Vector3(-.92f,1.1f,6.14f),0); AddMonitor(root,new Vector3(.92f,1.1f,6.14f),0);
        Text(root,"Reception service label","민원 접수  ·  성적 / 졸업 / 장학",new Vector3(0,.59f,5.47f),0,.115f,"OfficePaper",TextAlignmentOptions.Center);
        OfficeCabinet(root,new Vector3(-4.65f,0,5.95f),"학적 기록 보관함"); OfficeCabinet(root,new Vector3(4.65f,0,5.95f),"성적 기록 보관함");
        OfficeNotice(root,new Vector3(-5.59f,2.55f,-2.4f),90f,"행정 안내","수강 변경 기간\n성적 이의 신청\n졸업 사정 일정");
        OfficeNotice(root,new Vector3(5.59f,2.55f,2.6f),-90f,"민원 접수","운영 09:00–17:00\n점심 12:00–13:00\n온라인 증명 발급");
        AddOfficeClock(root,new Vector3(5.57f,3.45f,-3.1f));
        OfficeAsset(root,"Chair_Conference_Teal",new Vector3(-4.45f,0,-4.0f),-90f,.72f,"Waiting lounge chair 1");
        OfficeAsset(root,"Chair_Conference_Teal",new Vector3(-4.45f,0,-2.35f),-90f,.72f,"Waiting lounge chair 2");
        Cylinder(root,"Waiting side table",new Vector3(-3.45f,.48f,-3.25f),new Vector3(.52f,.06f,.52f),"OfficeWoodLight");
        Box(root,"Brochure stand",new Vector3(3.95f,.55f,-4.55f),new Vector3(.72f,1.0f,.16f),"OfficeNavy");
        Text(root,"Brochure stand label","학사 안내",new Vector3(3.95f,.65f,-4.64f),0,.10f,"OfficePaper",TextAlignmentOptions.Center);
        for(int i=0;i<3;i++){ float z=-1.7f+i*2.8f; Cylinder(root,"Warm office pendant "+i,new Vector3(0,4.12f,z),new Vector3(.62f,.12f,.62f),"OfficeBrass"); AddPointLight(root,"Office pendant pool "+i,new Vector3(0,3.95f,z),new Color(1f,.83f,.62f),1.15f,5.5f); }
        AddRoomPlant(root,new Vector3(1.8f,0,-5.25f)); AddRoomPlant(root,new Vector3(-1.8f,0,-5.25f));
        GameObject hud=new GameObject("HUD · Final transcript"); hud.transform.SetParent(root.transform,false); hud.AddComponent<MissionHUD>().koreanFont=KoreanFont;
        GameObject results=new GameObject("Final grade controller"); results.transform.SetParent(root.transform,false); results.AddComponent<FinalGradeController>();
        AddRoomCamera("04_Ending_Office"); Save("Assets/Scene/04_Ending_Office.unity",root);
    }

    private static void OfficeWorkstation(GameObject root,Vector3 c,bool left,string label)
    {
        float side=left?1f:-1f; float yaw=left?-90f:90f; float facingYaw=yaw+180f;
        GameObject desk=OfficeAsset(root,"desk_2_alternative_modern",c,facingYaw,.72f,label+" desk");
        float desktopY=TryGetRendererBounds(desk,out Bounds deskBounds)?deskBounds.max.y:.84f;
        GameObject computer=OfficeAsset(root,"computer_new",c+new Vector3(side*.18f,0f,-.28f),facingYaw,.58f,label+" computer");
        PlaceAssetOnDesktop(computer,desktopY);
        GameObject phone=OfficeAsset(root,"phone",c+new Vector3(side*.20f,0f,.58f),facingYaw,.58f,label+" phone");
        PlaceAssetOnDesktop(phone,desktopY);
        if(label=="졸업·장학")
        {
            GameObject printer=OfficeAsset(root,"printer",c+new Vector3(side*.30f,0f,-.65f),facingYaw,.48f,label+" printer");
            PlaceAssetOnDesktop(printer,desktopY);
        }
        OfficeAsset(root,"standard_office_chair_1",c+new Vector3(side*1.20f,0,0),facingYaw,.72f,label+" staff chair");
        Text(root,label+" · service label",label,c+new Vector3(0,1.24f,1.08f),yaw,.085f,"OfficeNavy",TextAlignmentOptions.Center);
        AddPointLight(root,label+" · desk task light",c+new Vector3(-side*.35f,1.5f,.72f),new Color(1f,.78f,.50f),.48f,2.2f);
    }

    private static GameObject OfficeAsset(GameObject root,string assetName,Vector3 p,float yaw,float scale,string displayName)
    {
        GameObject prefab=AssetDatabase.LoadAssetAtPath<GameObject>(OfficePrefabPath+assetName+".prefab");
        if(prefab==null)prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowPolyOfficeProps_LITE/Prefabs/"+assetName+".prefab");
        if(prefab==null)prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VNB - Office Set/Prefabs/Furniture/"+assetName+".prefab");
        if(prefab==null){Debug.LogWarning("Office prefab not found: "+assetName);return null;}
        GameObject instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
        instance.name=displayName; instance.transform.position=p; instance.transform.rotation=Quaternion.Euler(0,yaw,0); instance.transform.localScale=Vector3.one*scale;
        foreach(Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials=renderer.sharedMaterials; bool changed=false;
            for(int i=0;i<materials.Length;i++){Material converted=GetOfficeCompatibleMaterial(materials[i]); if(converted!=materials[i]){materials[i]=converted;changed=true;}}
            if(changed)renderer.sharedMaterials=materials;
        }
        return instance;
    }

    private static Material GetOfficeCompatibleMaterial(Material source)
    {
        if(source==null || source.shader==null || source.shader.name.Contains("Universal Render Pipeline"))return source;
        Shader urp=Shader.Find("Universal Render Pipeline/Lit"); if(urp==null)return source;
        const string folder="Assets/Materials/World/OfficeImported";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Materials/World","OfficeImported");
        string sourcePath=AssetDatabase.GetAssetPath(source); string key=string.IsNullOrEmpty(sourcePath)?source.name:AssetDatabase.AssetPathToGUID(sourcePath);
        string path=folder+"/Office_"+key+".mat";
        Material converted=AssetDatabase.LoadAssetAtPath<Material>(path); if(converted!=null)return converted;
        converted=new Material(source){name="Office_"+source.name}; converted.shader=urp;
        if(source.HasProperty("_MainTex")){Texture tex=source.GetTexture("_MainTex");converted.SetTexture("_BaseMap",tex);converted.SetTextureScale("_BaseMap",source.GetTextureScale("_MainTex"));converted.SetTextureOffset("_BaseMap",source.GetTextureOffset("_MainTex"));}
        Color tint=source.HasProperty("_Color")?source.GetColor("_Color"):Color.white; converted.SetColor("_BaseColor",tint);
        if(source.HasProperty("_Metallic"))converted.SetFloat("_Metallic",source.GetFloat("_Metallic"));
        if(source.HasProperty("_Glossiness"))converted.SetFloat("_Smoothness",source.GetFloat("_Glossiness"));
        if(source.HasProperty("_BumpMap"))converted.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));
        if(source.IsKeywordEnabled("_EMISSION") && source.HasProperty("_EmissionColor")){converted.EnableKeyword("_EMISSION");converted.SetColor("_EmissionColor",source.GetColor("_EmissionColor"));}
        AssetDatabase.CreateAsset(converted,path); return converted;
    }

    private static void OfficeCabinet(GameObject root,Vector3 c,string label)
    {
        OfficeAsset(root,"file_cabinet_medium",c,0,.62f,label);
        Text(root,label+" · archive label",label,c+new Vector3(0,2.35f,-.48f),0,.075f,"OfficePaper",TextAlignmentOptions.Center);
    }

    private static void OfficeNotice(GameObject root,Vector3 p,float yaw,string title,string body)
    {
        Quaternion r=Quaternion.Euler(0,yaw,0); GameObject frame=Box(root,title+" · frame",p,new Vector3(2.4f,1.6f,.12f),"OfficeWood");frame.transform.rotation=r;
        GameObject board=Box(root,title+" · felt board",p+r*new Vector3(0,0,-.075f),new Vector3(2.25f,1.45f,.025f),"OfficeFeature");board.transform.rotation=r;
        Text(root,title+" · title",title,p+r*new Vector3(0,.42f,-.11f),yaw,.14f,"OfficePaper",TextAlignmentOptions.Center);
        Text(root,title+" · notice",body,p+r*new Vector3(0,-.15f,-.11f),yaw,.105f,"OfficePaper",TextAlignmentOptions.Center);
    }

    private static void AddOfficeClock(GameObject root,Vector3 p)
    {
        OfficeAsset(root,"clock",p,90f,.72f,"Admin wall clock · office asset");
    }

    private static void SetOfficeMaterial(GameObject root,string objectName,string materialName)
    {
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true)) if(t.name==objectName){Renderer r=t.GetComponent<Renderer>();if(r!=null)r.sharedMaterial=Mats[materialName];return;}
    }

    private static Transform FindOfficePart(GameObject root,string objectName)
    {
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true)) if(t.name==objectName)return t;
        return null;
    }

    private static void BuildLabShell(GameObject root, string title, string accent)
    {
        GameObject shell = Group(root, "Architecture · " + title);
        GameObject floor = Box(shell, "Polished floor", new Vector3(0, -0.12f, 0.5f), new Vector3(11.6f, 0.24f, 14.4f), "Terrazzo");
        floor.AddComponent<BoxCollider>();
        Box(shell, "Area rug", new Vector3(0, 0.012f, 1.0f), new Vector3(7.8f, 0.025f, 8.4f), "Ivory");
        GameObject back = Box(shell, "Back wall", new Vector3(0, 2.25f, 7.55f), new Vector3(11.6f, 4.5f, 0.25f), "WarmWhite"); back.AddComponent<BoxCollider>();
        GameObject left = Box(shell, "Left wall", new Vector3(-5.8f, 2.25f, 0.5f), new Vector3(0.25f, 4.5f, 14.2f), "Ivory"); left.AddComponent<BoxCollider>();
        GameObject right = Box(shell, "Right wall", new Vector3(5.8f, 2.25f, 0.5f), new Vector3(0.25f, 4.5f, 14.2f), "Ivory"); right.AddComponent<BoxCollider>();
        Box(shell, "Ceiling", new Vector3(0, 4.55f, 0.5f), new Vector3(11.6f, 0.18f, 14.4f), "WarmWhite");
        Box(shell, "Back wall color band", new Vector3(0, 3.85f, 7.38f), new Vector3(11.35f, 0.11f, 0.04f), accent);
        Box(shell, "Left baseboard", new Vector3(-5.64f, 0.18f, 0.5f), new Vector3(0.055f, 0.36f, 14.0f), "Oak");
        Box(shell, "Right baseboard", new Vector3(5.64f, 0.18f, 0.5f), new Vector3(0.055f, 0.36f, 14.0f), "Oak");
        Box(shell, "Large interior window", new Vector3(5.62f, 2.85f, -1.7f), new Vector3(0.06f, 2.2f, 3.7f), "GlassBlue");
        for (int x = -4; x <= 4; x += 2)
            Box(shell, "Ceiling light diffuser", new Vector3(x, 4.43f, 1.0f), new Vector3(0.8f, 0.025f, 2.6f), "WarmWhite");
        AddPointLight(shell, "Key · warm practical", new Vector3(0, 3.8f, 1f), new Color(1f, 0.85f, 0.67f), 2.8f, 9f, true);
        AddPointLight(shell, "Fill · soft daylight", new Vector3(4.5f, 3.2f, -2f), new Color(0.68f, 0.82f, 1f), 1.1f, 8f);
        Text(shell, "Room title", title, new Vector3(0, 3.35f, 7.37f), 0, 0.24f, "Midnight", TextAlignmentOptions.Center);
        AddFrontWallWithDoorOpening(shell);
        AddDoorFrame(shell, new Vector3(0, 1.4f, -6.55f));
        GameObject exit = new GameObject("Exit to corridor · E"); exit.transform.SetParent(shell.transform, true); exit.transform.position = new Vector3(0, 1.3f, -5.85f);
        BoxCollider trigger = exit.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(2.4f, 2.6f, 1.6f);
        SceneChange change = exit.AddComponent<SceneChange>(); change.targetSceneName = "00_Hub_Corridor"; change.promptMessage = "[E] 복도로 돌아가기";
        GameObject hud = new GameObject("HUD · Mission interface"); hud.transform.SetParent(root.transform, false); hud.AddComponent<MissionHUD>().koreanFont = KoreanFont;
    }

    private static void AddFrontWallWithDoorOpening(GameObject shell)
    {
        // Close the entrance side of each lab while leaving a properly sized
        // doorway for the existing door and exit trigger.
        const float wallZ = -6.6f;
        const float sideWidth = 4.35f;
        const float sideOffset = 3.625f;

        GameObject left = Box(shell, "Front wall left", new Vector3(-sideOffset, 2.25f, wallZ), new Vector3(sideWidth, 4.5f, 0.25f), "WarmWhite");
        left.AddComponent<BoxCollider>();
        GameObject right = Box(shell, "Front wall right", new Vector3(sideOffset, 2.25f, wallZ), new Vector3(sideWidth, 4.5f, 0.25f), "WarmWhite");
        right.AddComponent<BoxCollider>();
        GameObject lintel = Box(shell, "Front wall above door", new Vector3(0f, 3.725f, wallZ), new Vector3(2.9f, 1.55f, 0.25f), "WarmWhite");
        lintel.AddComponent<BoxCollider>();
    }

    private static GameObject Group(GameObject parent, string name)
    {
        GameObject g = new GameObject(name); g.transform.SetParent(parent.transform, false); return g;
    }

    private static GameObject Box(GameObject parent, string name, Vector3 pos, Vector3 size, string matName)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.SetParent(parent.transform, true); g.transform.position = pos; g.transform.localScale = size;
        Renderer r = g.GetComponent<Renderer>(); r.sharedMaterial = Mats[matName]; r.shadowCastingMode = ShadowCastingMode.On;
        Collider c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
        return g;
    }

    private static GameObject Cylinder(GameObject parent, string name, Vector3 pos, Vector3 size, string matName)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name; g.transform.SetParent(parent.transform, true); g.transform.position = pos; g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = Mats[matName];
        Collider c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
        return g;
    }

    private static void Text(GameObject parent, string name, string content, Vector3 pos, float yaw, float size, string color, TextAlignmentOptions align)
    {
        GameObject g = new GameObject(name); g.transform.SetParent(parent.transform, true); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * 0.1f;
        TextMeshPro tmp = g.AddComponent<TextMeshPro>();
        if (KoreanFont != null) tmp.font = KoreanFont;
        tmp.text = content; tmp.fontSize = size * 100f; tmp.color = Mats[color].color; tmp.alignment = align; tmp.textWrappingMode = TextWrappingModes.Normal; tmp.rectTransform.sizeDelta = new Vector2(20f, 8f); tmp.richText = true;
    }

    private static void AddPointLight(GameObject parent, string name, Vector3 pos, Color color, float intensity, float range, bool castShadows = false)
    {
        GameObject g = new GameObject(name); g.transform.SetParent(parent.transform, true); g.transform.position = pos;
        Light l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range;
        l.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
    }

    private static void AddSpotLight(GameObject parent,string name,Vector3 pos,Color color,float intensity,float range,float angle)
    {
        GameObject g=new GameObject(name); g.transform.SetParent(parent.transform,true); g.transform.position=pos; g.transform.rotation=Quaternion.Euler(72f,0,0);
        Light l=g.AddComponent<Light>(); l.type=LightType.Spot; l.color=color; l.intensity=intensity; l.range=range; l.spotAngle=angle; l.shadows=LightShadows.Soft;
    }

    private static void AddDeskLamp(GameObject root,Vector3 p)
    {
        Cylinder(root,"Desk lamp weighted base",p+new Vector3(0,.035f,0),new Vector3(.24f,.035f,.24f),"BlackMetal");
        Cylinder(root,"Desk lamp articulated stem",p+new Vector3(0,.36f,0),new Vector3(.035f,.33f,.035f),"Brass");
        Cylinder(root,"Desk lamp shade",p+new Vector3(0,.66f,-.04f),new Vector3(.28f,.12f,.28f),"Brass");
        Cylinder(root,"Desk lamp diffuser",p+new Vector3(0,.59f,-.04f),new Vector3(.21f,.018f,.21f),"WarmWhite");
    }

    private static void AddKeyboard(GameObject root,Vector3 p)
    {
        Box(root,"Mechanical keyboard chassis",p,new Vector3(.88f,.045f,.30f),"BlackMetal");
        for(int row=0;row<5;row++) for(int col=0;col<14;col++)
        {
            string mat=(row==0 && col%4==0)?"Coral":"BlueLight";
            Box(root,"Mechanical keycap",p+new Vector3(-.39f+col*.06f,.028f,-.105f+row*.052f),new Vector3(.045f,.018f,.038f),mat);
        }
    }

    private static void AddDoorFrame(GameObject root, Vector3 p)
    {
        Box(root, "Door surround", p + new Vector3(0, 0.1f, 0), new Vector3(2.7f, 2.9f, 0.12f), "Oak");
        Box(root, "Door leaf", p + new Vector3(0, 0.1f, 0.075f), new Vector3(2.42f, 2.68f, 0.08f), "Midnight");
        Box(root, "Door vision panel", p + new Vector3(0, 0.72f, 0.13f), new Vector3(1.8f, 0.78f, 0.02f), "GlassBlue");
        Cylinder(root, "Door handle", p + new Vector3(0.91f, 0.05f, 0.15f), new Vector3(0.045f, 0.045f, 0.045f), "Brass");
    }

    private static void Desk(GameObject root, Vector3 p, string name, string topMat)
    {
        GameObject d = Group(root, name);
        Box(d, "Desk top", p + new Vector3(0, 1.02f, 0), new Vector3(3.2f, 0.14f, 1.45f), topMat);
        Box(d, "Desk modesty panel", p + new Vector3(0, 0.62f, 0.58f), new Vector3(2.9f, 0.66f, 0.10f), "Oak");
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Box(d, "Desk leg", p + new Vector3(x * 1.42f, 0.47f, z * 0.58f), new Vector3(0.09f, 0.94f, 0.09f), "BlackMetal");
        Box(d, "Desk drawer", p + new Vector3(-0.95f, 0.78f, 0.2f), new Vector3(0.68f, 0.33f, 0.62f), "OakLight");
        Box(d, "Desk drawer pull", p + new Vector3(-0.95f, 0.81f, -0.12f), new Vector3(0.22f, 0.035f, 0.035f), "Brass");
    }

    private static void Shelf(GameObject root, Vector3 p, string name, int levels)
    {
        GameObject g = Group(root, name);
        for (int x = -1; x <= 1; x += 2) Box(g, "Shelf upright", p + new Vector3(x * 0.82f, 1.35f, 0), new Vector3(0.10f, 2.7f, 0.55f), "Oak");
        for (int i = 0; i < levels; i++)
        {
            float y = 0.2f + i * 0.48f;
            Box(g, "Shelf board", p + new Vector3(0, y, 0), new Vector3(1.75f, 0.08f, 0.65f), "OakLight");
            for (int b = 0; b < 3; b++) Box(g, "Indexed research binder", p + new Vector3(-0.55f + b * 0.52f, y + 0.22f, 0.04f), new Vector3(0.39f, 0.36f, 0.38f), b == 1 ? "Blue" : "Green");
        }
    }

    private static void Whiteboard(GameObject root, Vector3 p, float yaw, string heading, string copy)
    {
        Quaternion rot = Quaternion.Euler(0, yaw, 0);
        GameObject frame = Box(root, "Research whiteboard frame", p, new Vector3(3.1f, 1.45f, 0.12f), "BlackMetal"); frame.transform.rotation = rot;
        GameObject surface = Box(root, "Research whiteboard surface", p + rot * new Vector3(0, 0, -0.075f), new Vector3(2.92f, 1.27f, 0.025f), "Whiteboard"); surface.transform.rotation = rot;
        Text(root, "Whiteboard heading", heading, p + rot * new Vector3(0, 0.35f, -0.10f), yaw, 0.16f, "Blue", TextAlignmentOptions.Center);
        Text(root, "Whiteboard notes", copy, p + rot * new Vector3(0, -0.12f, -0.10f), yaw, 0.14f, "Midnight", TextAlignmentOptions.Center);
    }

    private static void AddArrangementItem(GameObject root, string itemId, Vector3 p, string kind)
    {
        GameObject item = Group(root, "Draggable item · " + itemId); item.transform.position = p;
        item.transform.rotation = Quaternion.Euler(0, Random.Range(-55f, 55f), 0);
        BoxCollider collider = item.AddComponent<BoxCollider>(); collider.size = new Vector3(0.8f, 0.8f, 0.8f);
        ArrangementItem data = item.AddComponent<ArrangementItem>(); data.itemId = itemId;
        if (kind == "microscope")
        {
            Cylinder(item, "Microscope weighted base", p + new Vector3(0, 0.05f, 0), new Vector3(0.34f, 0.06f, 0.28f), "BlackMetal");
            Box(item, "Microscope column", p + new Vector3(0, 0.34f, 0), new Vector3(0.07f, 0.52f, 0.08f), "Blue");
            Cylinder(item, "Microscope eyepiece", p + new Vector3(0, 0.62f, 0.05f), new Vector3(0.09f, 0.15f, 0.09f), "BlackMetal");
        }
        else if (kind == "sample")
        {
            Cylinder(item, "Sample vial body", p + new Vector3(0, 0.16f, 0), new Vector3(0.19f, 0.16f, 0.19f), "BlueLight");
            Cylinder(item, "Sample vial neck", p + new Vector3(0, 0.36f, 0), new Vector3(0.07f, 0.07f, 0.07f), "GlassBlue");
            Cylinder(item, "Sample vial cap", p + new Vector3(0, 0.44f, 0), new Vector3(0.11f, 0.04f, 0.11f), "Brass");
        }
        else if (kind == "mug")
        {
            Cylinder(item, "Ceramic mug body", p + new Vector3(0, 0.22f, 0), new Vector3(0.24f, 0.22f, 0.24f), "WarmWhite");
            Cylinder(item, "Coffee surface", p + new Vector3(0, 0.435f, 0), new Vector3(0.19f, 0.012f, 0.19f), "Oak");
            Cylinder(item, "Mug foot", p + new Vector3(0, 0.018f, 0), new Vector3(0.19f, 0.025f, 0.19f), "WarmWhite");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Cylinder(item, "Mug handle segment", p + new Vector3(0.24f + Mathf.Cos(a) * 0.09f, 0.22f + Mathf.Sin(a) * 0.12f, 0), new Vector3(0.035f, 0.055f, 0.035f), "WarmWhite");
            }
        }
        else if (kind == "papers")
        {
            for (int i = 0; i < 7; i++)
            {
                GameObject sheet = Box(item, "Loose experiment sheet " + i,
                    p + new Vector3((i % 3 - 1) * 0.12f, 0.012f + i * 0.018f, (i % 2 == 0 ? -0.04f : 0.05f)),
                    new Vector3(0.54f, 0.018f, 0.40f), i % 3 == 0 ? "Paper" : "WarmWhite");
                sheet.transform.rotation = Quaternion.Euler(0, (i % 2 == 0 ? -1 : 1) * (7 + i * 3), 0);
            }
            Box(item, "Paper clip", p + new Vector3(0.12f, 0.145f, 0.02f), new Vector3(0.11f, 0.025f, 0.025f), "Brass");
        }
        else if (kind == "caliper")
        {
            Box(item, "Caliper rail", p + new Vector3(0, 0.08f, 0), new Vector3(0.66f, 0.045f, 0.075f), "BlackMetal");
            Box(item, "Fixed caliper jaw", p + new Vector3(-0.24f, 0.15f, 0), new Vector3(0.045f, 0.20f, 0.075f), "BlackMetal");
            Box(item, "Sliding caliper jaw", p + new Vector3(0.13f, 0.15f, 0), new Vector3(0.045f, 0.20f, 0.075f), "Blue");
            Box(item, "Caliper thumb wheel", p + new Vector3(0.13f, 0.08f, 0.09f), new Vector3(0.12f, 0.06f, 0.04f), "Brass");
        }
        else
        {
            Box(item, "Research archive box", p + new Vector3(0, 0.18f, 0), new Vector3(0.55f, 0.36f, 0.48f), "OakLight");
            Box(item, "Archive label", p + new Vector3(0, 0.2f, -0.25f), new Vector3(0.28f, 0.15f, 0.02f), "Paper");
        }
    }

    private static void AddPlacementMarker(GameObject root, string itemId, Vector3 p)
    {
        GameObject marker = Group(root, "Placement zone · " + itemId);
        marker.transform.position = p;
        int slot = Mathf.RoundToInt((p.x + 1.30f) / 0.52f);
        marker.transform.rotation = Quaternion.Euler(0, (slot % 4) * 90f, 0);
        PlacementMarker data = marker.AddComponent<PlacementMarker>(); data.expectedItemId = itemId;
        BoxCollider trigger = marker.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(0.70f, 0.42f, 0.70f);
        Cylinder(marker, "Neon target pad", p+new Vector3(0,.085f,0), new Vector3(0.72f, 0.012f, 0.72f), "QuestNeon");
        Cylinder(marker, "Center snap beacon", p + new Vector3(0, 0.105f, 0), new Vector3(0.16f, 0.016f, 0.16f), "WarmWhite");
        for(int side=0;side<4;side++)
        {
            float a=side*Mathf.PI*.5f; Vector3 offset=new Vector3(Mathf.Sin(a)*.42f,.12f,Mathf.Cos(a)*.42f);
            GameObject tick=Box(marker,"Pulsing neon corner · "+side,p+offset,new Vector3(.13f,.025f,.035f),"QuestNeon"); tick.transform.rotation=Quaternion.Euler(0,side*90f,0);
        }
        GameObject arrow = Box(marker, "Brass orientation guide", p + new Vector3(0, 0.13f, -0.20f), new Vector3(0.05f, 0.025f, 0.25f), "Brass");
        arrow.transform.rotation = marker.transform.rotation;
        Text(marker, "Zone label", itemId, p + new Vector3(0, 0.16f, -0.34f), 0, 0.075f, "Midnight", TextAlignmentOptions.Center);
    }

    private static void AddProfessor(GameObject root, Vector3 position, string displayName)
    {
        return;

        string professorId = displayName == "서정일 교수님" ? "Seo" : displayName == "이양민 교수님" ? "Lee" : "Ock";
        string characterName = displayName == "서정일 교수님"
            ? "서정일 교수님 · 정밀 연구 캐릭터"
            : displayName == "이양민 교수님"
                ? "이양민 교수님 · 심야 연구 캐릭터"
                : displayName == "옥수열 교수님"
                    ? "옥수열 교수님 · 데이터 보관실 캐릭터"
                    : "Stylized professor placeholder · " + displayName;
        GameObject character = Group(root, characterName);
        character.transform.position = position;
        character.transform.rotation = Quaternion.Euler(0, 180f, 0);
        // The bundled LowPolyOffice FBXs are T-pose NPCs and do not
        // match the custom faculty style. Keep the deliberate standing avatar
        // construction here instead of forcing those unrelated stock models in.
        BuildProfessorBody(character, professorId);
        Text(root, "Character caption", displayName, position + new Vector3(0, 2.12f, 0.05f), 0, 0.12f, "WarmWhite", TextAlignmentOptions.Center);
    }

    private static void BuildProfessorBody(GameObject character, string professorId)
    {
        string suit = professorId == "Seo" ? "ProfessorSuitSeo" : professorId == "Lee" ? "ProfessorSuitLee" : "ProfessorSuitOck";
        string hair = professorId == "Seo" ? "ProfessorHairSeo" : professorId == "Lee" ? "ProfessorHairLee" : "ProfessorHairOck";
        string tie = professorId == "Seo" ? "ProfessorTieSeo" : professorId == "Lee" ? "ProfessorTieLee" : "ProfessorTieOck";

        ProfessorPrimitive(character, PrimitiveType.Cube, "Tailored jacket", new Vector3(0, 1.25f, 0), new Vector3(0.62f, 0.76f, 0.38f), suit);
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Jacket shoulders", new Vector3(0, 1.55f, 0), new Vector3(0.78f, 0.31f, 0.42f), suit);
        ProfessorPrimitive(character, PrimitiveType.Cube, "White shirt", new Vector3(0, 1.30f, 0.201f), new Vector3(0.23f, 0.63f, 0.032f), "ProfessorShirt");
        ProfessorPrimitive(character, PrimitiveType.Cube, "Tie knot", new Vector3(0, 1.58f, 0.226f), new Vector3(0.105f, 0.105f, 0.035f), tie);
        ProfessorPrimitive(character, PrimitiveType.Cube, "Tie", new Vector3(0, 1.27f, 0.225f), new Vector3(0.09f, 0.43f, 0.035f), tie);

        ProfessorPrimitive(character, PrimitiveType.Cube, "Tailored trousers left", new Vector3(-0.17f, 0.66f, 0), new Vector3(0.29f, 0.78f, 0.32f), suit);
        ProfessorPrimitive(character, PrimitiveType.Cube, "Tailored trousers right", new Vector3(0.17f, 0.66f, 0), new Vector3(0.29f, 0.78f, 0.32f), suit);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.17f;
            ProfessorPrimitive(character, PrimitiveType.Cube, "Lower leg", new Vector3(x, 0.22f, 0.015f), new Vector3(0.20f, 0.40f, 0.22f), suit);
            ProfessorPrimitive(character, PrimitiveType.Cube, "Polished shoe", new Vector3(x, 0.08f, 0.10f), new Vector3(0.23f, 0.13f, 0.36f), "BlackMetal");
            ProfessorPrimitive(character, PrimitiveType.Cube, "Suit sleeve", new Vector3(side * 0.40f, 1.18f, 0.015f), new Vector3(0.19f, 0.63f, 0.22f), suit);
            ProfessorPrimitive(character, PrimitiveType.Cube, "Shirt cuff", new Vector3(side * 0.40f, 0.89f, 0.025f), new Vector3(0.18f, 0.13f, 0.20f), "ProfessorShirt");
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Hand", new Vector3(side * 0.40f, 0.75f, 0.035f), new Vector3(0.15f, 0.17f, 0.16f), "ProfessorSkin");
        }

        ProfessorPrimitive(character, PrimitiveType.Cylinder, "Neck", new Vector3(0, 1.69f, 0), new Vector3(0.14f, 0.18f, 0.14f), "ProfessorSkin");
        SculptedProfessorHead(character);
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Left ear", new Vector3(-0.185f, 1.72f, 0.005f), new Vector3(0.075f, 0.11f, 0.075f), "ProfessorSkin");
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Right ear", new Vector3(0.185f, 1.72f, 0.005f), new Vector3(0.075f, 0.11f, 0.075f), "ProfessorSkin");

        if (professorId == "Seo")
        {
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Silver swept-wave hair silhouette", new Vector3(0, 1.93f, -0.045f), new Vector3(0.43f, 0.20f, 0.36f), hair);
            for (int side = -1; side <= 1; side += 2)
            {
                ProfessorPrimitive(character, PrimitiveType.Sphere, "Long temple wave", new Vector3(side * 0.17f, 1.79f, -0.02f), new Vector3(0.12f, 0.19f, 0.29f), hair);
                ProfessorPrimitive(character, PrimitiveType.Sphere, "Sculpted side-swept lock", new Vector3(side * 0.14f, 1.965f, 0.055f), new Vector3(0.16f, 0.075f, 0.22f), "ProfessorHairHighlightSeo");
                ProfessorPrimitive(character, PrimitiveType.Sphere, "Outer curl", new Vector3(side * 0.285f, 1.90f, -0.015f), new Vector3(0.095f, 0.12f, 0.17f), "ProfessorHairHighlightSeo");
            }
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Center-part wave", new Vector3(0, 1.99f, -0.035f), new Vector3(0.17f, 0.07f, 0.20f), "ProfessorHairHighlightSeo");
        }
        else if (professorId == "Lee")
        {
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Short hair cap", new Vector3(0, 1.89f, -0.05f), new Vector3(0.44f, 0.20f, 0.37f), hair);
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Front fringe volume", new Vector3(0, 1.83f, 0.095f), new Vector3(0.38f, 0.12f, 0.22f), hair);
        }
        else
        {
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Silver temple hair left", new Vector3(-0.18f, 1.79f, -0.035f), new Vector3(0.12f, 0.15f, 0.31f), hair);
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Silver temple hair right", new Vector3(0.18f, 1.79f, -0.035f), new Vector3(0.12f, 0.15f, 0.31f), hair);
        }

        BuildProfessorFaceGeometry(character, professorId, hair);
        GameObject sculptMarker = new GameObject("3D sculpted face · " + professorId);
        sculptMarker.transform.SetParent(character.transform, false);
    }

    private static void SculptedProfessorHead(GameObject character)
    {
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
        GameObject head = new GameObject("Sculpted jaw and cheek head mesh");
        head.transform.SetParent(character.transform, false);
        head.AddComponent<MeshFilter>().sharedMesh = mesh;
        head.AddComponent<MeshRenderer>().sharedMaterial = Mats["ProfessorSkin"];
    }

    private static void BuildProfessorFaceGeometry(GameObject character, string professorId, string hairMaterial)
    {
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Left cheek plane", new Vector3(-0.102f, 1.665f, 0.142f), new Vector3(0.13f, 0.09f, 0.065f), "ProfessorSkin");
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Right cheek plane", new Vector3(0.102f, 1.665f, 0.142f), new Vector3(0.13f, 0.09f, 0.065f), "ProfessorSkin");
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.082f;
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Soft eye socket", new Vector3(x, 1.777f, 0.177f), new Vector3(0.073f, 0.041f, 0.020f), "ProfessorFaceShadow");
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Almond eye", new Vector3(x, 1.778f, 0.193f), new Vector3(0.058f, 0.026f, 0.020f), "ProfessorEyeWhite");
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Iris and pupil", new Vector3(x, 1.778f, 0.210f), new Vector3(0.019f, 0.022f, 0.009f), "ProfessorEye");
            ProfessorPrimitive(character, PrimitiveType.Sphere, "Tapered brow", new Vector3(x, 1.824f, 0.181f), new Vector3(0.13f, 0.014f, 0.018f), hairMaterial);
        }
        ProfessorPrimitive(character, PrimitiveType.Capsule, "Fine nose bridge", new Vector3(0, 1.702f, 0.203f), new Vector3(0.034f, 0.085f, 0.034f), "ProfessorSkin");
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Refined nose tip", new Vector3(0, 1.657f, 0.232f), new Vector3(0.048f, 0.034f, 0.040f), "ProfessorSkin");
        ProfessorPrimitive(character, PrimitiveType.Sphere, "Upper lip", new Vector3(0, 1.585f, 0.193f), new Vector3(0.055f, 0.010f, 0.012f), "ProfessorLip");
        ProfessorPrimitive(character, PrimitiveType.Cube, "Fine mouth line", new Vector3(0, 1.578f, 0.205f), new Vector3(0.075f, 0.004f, 0.004f), "ProfessorFaceShadow");
        if (professorId == "Seo" || professorId == "Ock")
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.083f;
                Vector3[] ring = new Vector3[33];
                for (int i = 0; i < ring.Length; i++)
                {
                    float a = i / 32f * Mathf.PI * 2f;
                    ring[i] = new Vector3(x + Mathf.Cos(a) * 0.069f, 1.778f + Mathf.Sin(a) * 0.050f, 0.226f);
                }
                ProfessorTube(character, "Fine gold round glasses rim", ring, 0.0045f);
                ProfessorTube(character, "Glasses temple arm", new[] {
                    new Vector3(x + side * 0.069f, 1.778f, 0.226f),
                    new Vector3(side * 0.17f, 1.772f, 0.205f),
                    new Vector3(side * 0.19f, 1.75f, 0.12f)
                }, 0.004f);
            }
            ProfessorPrimitive(character, PrimitiveType.Cube, "Fine gold glasses bridge", new Vector3(0, 1.81f, 0.226f), new Vector3(0.035f, 0.006f, 0.008f), "ProfessorGlasses");
        }
    }

    private static void ProfessorTube(GameObject character, string name, Vector3[] points, float radius)
    {
        const int sides = 6;
        Vector3[] vertices = new Vector3[points.Length * sides];
        int[] triangles = new int[(points.Length - 1) * sides * 6];
        for (int p = 0; p < points.Length; p++)
        {
            Vector3 tangent = points[Mathf.Min(p + 1, points.Length - 1)] - points[Mathf.Max(p - 1, 0)];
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
            triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
            triangles[t++] = a; triangles[t++] = d; triangles[t++] = c;
        }
        Mesh mesh = new Mesh { name = name }; mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GameObject tube = new GameObject(name); tube.transform.SetParent(character.transform, false);
        tube.AddComponent<MeshFilter>().sharedMesh = mesh;
        tube.AddComponent<MeshRenderer>().sharedMaterial = Mats["ProfessorGlasses"];
    }

    private static void AddProfessorFace(GameObject character, Texture2D texture, string professorId)
    {
        const int segments = 40;
        const int rings = 10;
        float faceRadiusX = 0.177f;
        float faceRadiusY = 0.218f;
        float headRadiusX = 0.23f;
        float headRadiusY = 0.28f;
        float headRadiusZ = 0.23f;
        Vector3 faceCenter = new Vector3(0, 1.72f, 0);
        Vector3[] vertices = new Vector3[1 + segments * rings];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[segments * (1 + 2 * (rings - 1)) * 3];
        vertices[0] = faceCenter + new Vector3(0, 0, headRadiusZ + 0.004f);
        uvs[0] = new Vector2(0.5f, 0.5f);
        for (int ring = 1; ring <= rings; ring++)
        {
            float radius = ring / (float)rings;
            for (int segment = 0; segment < segments; segment++)
            {
                float angle = segment * Mathf.PI * 2f / segments;
                float x = Mathf.Cos(angle) * radius * faceRadiusX;
                float y = Mathf.Sin(angle) * radius * faceRadiusY;
                float surface = Mathf.Sqrt(Mathf.Max(0.02f, 1f - x * x / (headRadiusX * headRadiusX) - y * y / (headRadiusY * headRadiusY)));
                int index = 1 + (ring - 1) * segments + segment;
                vertices[index] = faceCenter + new Vector3(x, y, headRadiusZ * surface + 0.005f);
                uvs[index] = new Vector2(0.5f + x / (2f * faceRadiusX), 0.5f + y / (2f * faceRadiusY));
            }
        }
        int t = 0;
        for (int segment = 0; segment < segments; segment++)
        {
            int next = (segment + 1) % segments;
            triangles[t++] = 0; triangles[t++] = 1 + segment; triangles[t++] = 1 + next;
        }
        for (int ring = 1; ring < rings; ring++)
        {
            int inner = 1 + (ring - 1) * segments;
            int outer = 1 + ring * segments;
            for (int segment = 0; segment < segments; segment++)
            {
                int next = (segment + 1) % segments;
                triangles[t++] = inner + segment; triangles[t++] = outer + segment; triangles[t++] = outer + next;
                triangles[t++] = inner + segment; triangles[t++] = outer + next; triangles[t++] = inner + next;
            }
        }
        Mesh mesh = new Mesh { name = "Photo-textured curved professor face" };
        mesh.vertices = vertices; mesh.uv = uvs; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GameObject face = new GameObject("3D photo-textured face · " + professorId);
        face.transform.SetParent(character.transform, false);
        MeshFilter filter = face.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
        MeshRenderer renderer = face.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = CreateFaceMaterial(texture, professorId);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
    }

    private static Material CreateFaceMaterial(Texture2D texture, string professorId)
    {
        string assetPath = MaterialFolder + "/M_ProfessorPhotoFace_" + professorId + ".mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (material == null)
        {
            material = new Material(shader) { name = "M_ProfessorPhotoFace_" + professorId };
            AssetDatabase.CreateAsset(material, assetPath);
        }
        material.shader = shader;
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject ProfessorPrimitive(GameObject character, PrimitiveType type, string name, Vector3 localPosition, Vector3 size, string materialName)
    {
        GameObject piece = GameObject.CreatePrimitive(type);
        piece.name = name;
        piece.transform.SetParent(character.transform, true);
        piece.transform.position = character.transform.TransformPoint(localPosition);
        piece.transform.rotation = character.transform.rotation;
        piece.transform.localScale = size;
        Renderer renderer = piece.GetComponent<Renderer>();
        renderer.sharedMaterial = Mats[materialName];
        renderer.shadowCastingMode = ShadowCastingMode.On;
        Collider collider = piece.GetComponent<Collider>(); if (collider != null) Object.DestroyImmediate(collider);
        return piece;
    }

    private static void AddNameplate(GameObject root, Vector3 p, string content)
    {
        Box(root, "Desk nameplate base", p, new Vector3(0.9f, 0.05f, 0.28f), "BlackMetal");
        Box(root, "Desk nameplate face", p + new Vector3(0, 0.055f, 0), new Vector3(0.84f, 0.16f, 0.025f), "Brass");
        Text(root, "Professor nameplate", content, p + new Vector3(0, 0.06f, -0.016f), 0, 0.085f, "Midnight", TextAlignmentOptions.Center);
    }

    private static void OfficeChair(GameObject root, Vector3 p, string name)
    {
        GameObject chair = Group(root, name);
        Cylinder(chair, "Chair base", p + new Vector3(0, 0.14f, 0), new Vector3(0.42f, 0.07f, 0.42f), "BlackMetal");
        Cylinder(chair, "Chair column", p + new Vector3(0, 0.38f, 0), new Vector3(0.08f, 0.25f, 0.08f), "BlackMetal");
        Box(chair, "Chair cushion", p + new Vector3(0, 0.62f, 0), new Vector3(0.72f, 0.18f, 0.68f), "Blue");
        Box(chair, "Chair back", p + new Vector3(0, 1.18f, 0.3f), new Vector3(0.68f, 0.95f, 0.12f), "Midnight");
        Box(chair, "Left armrest", p + new Vector3(-0.39f, 0.89f, 0.05f), new Vector3(0.10f, 0.10f, 0.55f), "BlackMetal");
        Box(chair, "Right armrest", p + new Vector3(0.39f, 0.89f, 0.05f), new Vector3(0.10f, 0.10f, 0.55f), "BlackMetal");
    }

    private static void AddLaptop(GameObject root, Vector3 p, string screenText)
    {
        Box(root, "Laptop keyboard", p, new Vector3(0.8f, 0.045f, 0.55f), "BlackMetal");
        Box(root, "Laptop display", p + new Vector3(0, 0.34f, 0.26f), new Vector3(0.8f, 0.65f, 0.045f), "Midnight");
        Box(root, "Laptop display glow", p + new Vector3(0, 0.34f, 0.231f), new Vector3(0.68f, 0.52f, 0.012f), "Screen");
        Text(root, "Laptop UI", screenText, p + new Vector3(0, 0.34f, 0.22f), 0, 0.07f, "BlueLight", TextAlignmentOptions.Center);
    }

    private static void AddMonitor(GameObject root, Vector3 p, int index)
    {
        Box(root, "Monitor stand", p + new Vector3(0, 0.12f, 0.05f), new Vector3(0.12f, 0.24f, 0.12f), "BlackMetal");
        Box(root, "Monitor housing", p + new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.72f, 0.085f), "BlackMetal");
        Box(root, "Monitor screen", p + new Vector3(0, 0.55f, -0.048f), new Vector3(0.89f, 0.59f, 0.018f), "Screen");
        Box(root, "Monitor status line", p + new Vector3(0, 0.71f, -0.06f), new Vector3(0.70f, 0.025f, 0.01f), index == 1 ? "Coral" : "BlueLight");
    }

    private static void AddPaperStack(GameObject root, Vector3 p, int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject paper = Box(root, "Research paper · " + (i + 1), p + new Vector3((i % 2) * 0.08f, 0.015f * i, (i % 3) * 0.055f), new Vector3(0.5f, 0.018f, 0.68f), "Paper");
            paper.transform.rotation = Quaternion.Euler(0, i % 2 == 0 ? -4f : 5f, i % 2 == 0 ? 0f : 1.6f);
            Box(root, "Paper text mark", paper.transform.position + new Vector3(0, 0.012f, -0.12f), new Vector3(0.31f, 0.006f, 0.014f), "Concrete");
        }
    }

    private static void AddMug(GameObject root, Vector3 p)
    {
        Cylinder(root, "Ceramic coffee cup", p + new Vector3(0, 0.10f, 0), new Vector3(0.11f, 0.10f, 0.11f), "WarmWhite");
        Cylinder(root, "Coffee", p + new Vector3(0, 0.18f, 0), new Vector3(0.075f, 0.01f, 0.075f), "Oak");
    }

    private static void AddCan(GameObject root, Vector3 p)
    {
        Cylinder(root, "Energy drink · Monster", p + new Vector3(0, 0.16f, 0), new Vector3(0.11f, 0.16f, 0.11f), "Can");
        Cylinder(root, "Can rim", p + new Vector3(0, 0.32f, 0), new Vector3(0.10f, 0.012f, 0.10f), "Brass");
        Text(root, "Energy drink label", "M\nENERGY", p + new Vector3(0, 0.17f, -0.11f), 0, 0.075f, "WarmWhite", TextAlignmentOptions.Center);
    }

    private static SearchSpot AddSearchSpot(GameObject root, string objectName, string label, Vector3 p, Vector3 size, SearchableUSB[] contents, string clue)
    {
        GameObject target = Box(root, "Search point · " + objectName, p, size, "Brass");
        BoxCollider collider = target.AddComponent<BoxCollider>();
        collider.size = Vector3.one;
        SearchSpot spot = target.AddComponent<SearchSpot>();
        spot.locationName = objectName;
        spot.clue = clue;
        spot.contents = contents;
        Text(root, "Search label · " + objectName, "[Q] " + label + " 열기", p + new Vector3(0, size.y * 0.8f, -0.04f), 0, 0.09f, "Midnight", TextAlignmentOptions.Center);
        return spot;
    }

    private static SearchableUSB AddUSB(GameObject root, Vector3 p, string material, string label, bool authentic)
    {
        GameObject usb = Group(root, "Searchable USB · " + label);
        Box(usb, "USB body", p, new Vector3(0.28f, 0.09f, 0.12f), material);
        Box(usb, "USB connector", p + new Vector3(0.16f, 0, 0), new Vector3(0.10f, 0.055f, 0.075f), "Brass");
        Text(usb, "USB label", label, p + new Vector3(0, 0.055f, -0.075f), 0, 0.06f, "WarmWhite", TextAlignmentOptions.Center);
        GameObject target = Box(usb, "USB click target", p, new Vector3(0.40f, 0.18f, 0.24f), "UsbGold");
        target.GetComponent<Renderer>().enabled = false;
        target.AddComponent<BoxCollider>();
        SearchableUSB searchable = usb.AddComponent<SearchableUSB>(); searchable.isAuthentic = authentic; searchable.description = label;
        return searchable;
    }

    private static void AddMicroscope(GameObject root, Vector3 p)
    {
        Cylinder(root, "Microscope base", p + new Vector3(0, 0.05f, 0), new Vector3(0.36f, 0.06f, 0.28f), "BlackMetal");
        Box(root, "Microscope arm", p + new Vector3(0, 0.36f, 0), new Vector3(0.08f, 0.55f, 0.09f), "Blue");
        Cylinder(root, "Microscope ocular", p + new Vector3(0, 0.63f, 0.05f), new Vector3(0.10f, 0.18f, 0.10f), "BlackMetal");
        Box(root, "Microscope stage", p + new Vector3(0, 0.28f, -0.14f), new Vector3(0.32f, 0.04f, 0.22f), "BlackMetal");
    }

    private static void AddFlask(GameObject root, Vector3 p, string mat)
    {
        Cylinder(root, "Glass reagent vial", p + new Vector3(0, 0.15f, 0), new Vector3(0.13f, 0.15f, 0.13f), mat);
        Cylinder(root, "Vial neck", p + new Vector3(0, 0.34f, 0), new Vector3(0.05f, 0.08f, 0.05f), "GlassBlue");
        Cylinder(root, "Vial stopper", p + new Vector3(0, 0.43f, 0), new Vector3(0.07f, 0.04f, 0.07f), "Oak");
    }

    private static void AddBoxStack(GameObject root, Vector3 p)
    {
        Box(root, "Archive carton A", p + new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.75f), "OakLight");
        Box(root, "Archive carton B", p + new Vector3(0.38f, 0.9f, 0.08f), new Vector3(0.82f, 0.58f, 0.68f), "Paper");
        Box(root, "Archive label", p + new Vector3(0, 0.33f, -0.39f), new Vector3(0.36f, 0.18f, 0.02f), "WarmWhite");
    }

    private static void Refrigerator(GameObject root, Vector3 p)
    {
        Box(root, "Research refrigerator", p + new Vector3(0, 1.05f, 0), new Vector3(1.15f, 2.1f, 0.92f), "WarmWhite");
        Box(root, "Refrigerator cold panel", p + new Vector3(0, 1.07f, -0.47f), new Vector3(0.94f, 1.85f, 0.025f), "BlueLight");
        Box(root, "Refrigerator handle", p + new Vector3(0.40f, 1.1f, -0.51f), new Vector3(0.045f, 0.58f, 0.035f), "BlackMetal");
        Text(root, "Refrigerator label", "LAB\nDRINKS", p + new Vector3(0, 1.18f, -0.50f), 0, 0.16f, "Midnight", TextAlignmentOptions.Center);
    }

    private static void AddVendingMachine(GameObject root, Vector3 p)
    {
        GameObject g = Group(root, "Campus vending machine");
        Box(g, "Vending body", p + new Vector3(0, 1.25f, 0), new Vector3(1.0f, 2.5f, 0.68f), "Blue");
        Box(g, "Vending glass", p + new Vector3(0, 1.52f, -0.36f), new Vector3(0.82f, 1.62f, 0.025f), "GlassBlue");
        for (int row = 0; row < 3; row++) for (int col = 0; col < 3; col++)
            Box(g, "Drink selection", p + new Vector3(-0.27f + col * 0.27f, 2.08f - row * 0.43f, -0.39f), new Vector3(0.16f, 0.27f, 0.06f), (row + col) % 2 == 0 ? "Can" : "Coral");
        Box(g, "Dispense slot", p + new Vector3(0, 0.33f, -0.38f), new Vector3(0.63f, 0.35f, 0.06f), "Midnight");
        Text(g, "Vending title", "CAMPUS\nREFRESH", p + new Vector3(0, 0.45f, -0.43f), 0, 0.11f, "WarmWhite", TextAlignmentOptions.Center);
    }

    private static void AddBench(GameObject root, Vector3 p, float yaw)
    {
        Quaternion rot = Quaternion.Euler(0, yaw, 0);
        GameObject seat = Box(root, "Corridor bench seat", p + rot * new Vector3(0, 0.52f, 0), new Vector3(1.9f, 0.12f, 0.55f), "OakLight"); seat.transform.rotation = rot;
        GameObject back = Box(root, "Corridor bench back", p + rot * new Vector3(0, 0.97f, 0.23f), new Vector3(1.9f, 0.72f, 0.10f), "Oak"); back.transform.rotation = rot;
        for (int x = -1; x <= 1; x += 2) { GameObject leg = Box(root, "Corridor bench leg", p + rot * new Vector3(x * 0.72f, 0.25f, 0), new Vector3(0.12f, 0.5f, 0.43f), "BlackMetal"); leg.transform.rotation = rot; }
    }

    private static void AddPlant(GameObject root, Vector3 p) { AddRoomPlant(root, p); }
    private static void AddRoomPlant(GameObject root, Vector3 p)
    {
        Cylinder(root, "Planter", p + new Vector3(0, 0.25f, 0), new Vector3(0.45f, 0.25f, 0.45f), "Oak");
        Cylinder(root, "Soil", p + new Vector3(0, 0.49f, 0), new Vector3(0.37f, 0.025f, 0.37f), "Midnight");
        Cylinder(root, "Plant stem", p + new Vector3(0, 1.0f, 0), new Vector3(0.08f, 0.55f, 0.08f), "Green");
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            GameObject leaf = Box(root, "Broad leaf", p + new Vector3(Mathf.Sin(a) * 0.30f, 0.91f + (i % 2) * 0.14f, Mathf.Cos(a) * 0.30f), new Vector3(0.18f, 0.55f, 0.12f), "Green");
            leaf.transform.rotation = Quaternion.Euler(0, i * 72f, (i % 2 == 0 ? -1 : 1) * 28f);
        }
    }

    private static void AddClock(GameObject root, Vector3 p) { AddWallClock(root, p); }
    private static void AddWallClock(GameObject root, Vector3 p)
    {
        Cylinder(root, "Clock housing", p, new Vector3(0.55f, 0.12f, 0.55f), "BlackMetal").transform.rotation = Quaternion.Euler(90, 0, 0);
        Cylinder(root, "Clock face", p + new Vector3(0, 0, -0.08f), new Vector3(0.47f, 0.02f, 0.47f), "WarmWhite").transform.rotation = Quaternion.Euler(90, 0, 0);
        Box(root, "Clock minute hand", p + new Vector3(0, 0, -0.10f), new Vector3(0.025f, 0.015f, 0.30f), "Midnight");
    }

    private static void AddFireCabinet(GameObject root, Vector3 p)
    {
        Box(root, "Fire safety cabinet", p, new Vector3(0.08f, 1.15f, 0.72f), "Coral");
        Box(root, "Fire cabinet glass", p + new Vector3(-0.05f, 0, 0), new Vector3(0.03f, 0.86f, 0.54f), "Paper");
        Text(root, "Fire cabinet sign", "FIRE\nSAFETY", p + new Vector3(-0.08f, 0, 0), 90f, 0.11f, "Coral", TextAlignmentOptions.Center);
    }

    private static void AddRoomCamera(string sceneName)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera"); go.tag = "MainCamera";
            cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
        }
        cam.transform.position = new Vector3(0, 1.62f, -5.1f);
        cam.transform.rotation = Quaternion.identity; cam.fieldOfView = 72f; cam.nearClipPlane = 0.06f;
        PlayerMove move = cam.GetComponent<PlayerMove>(); if (move == null) move = cam.gameObject.AddComponent<PlayerMove>();
        CharacterController cc = cam.GetComponent<CharacterController>(); if (cc == null) cc = cam.gameObject.AddComponent<CharacterController>();
        cc.height = 1.72f; cc.radius = 0.28f; cc.center = new Vector3(0, -0.78f, 0);
        Rigidbody rb = cam.GetComponent<Rigidbody>(); if (rb != null) Object.DestroyImmediate(rb);
        SphereCollider sphere = cam.GetComponent<SphereCollider>(); if (sphere != null) Object.DestroyImmediate(sphere);
    }
}
#endif
