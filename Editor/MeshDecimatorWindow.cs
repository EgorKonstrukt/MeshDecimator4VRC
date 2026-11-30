using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

// VRChat Mesh Decimator — in-Editor mesh optimization for avatars.
// RU: FBX-файлы не трогаются: упрощаются копии мешей (*_Decimated.asset).
// EN: FBX files stay untouched: only mesh copies (*_Decimated.asset) are simplified.
public class MeshDecimatorWindow : EditorWindow
{
    private const string OutDir = "Assets/MeshDecimator/Decimated";
    private const string ManifestPath = "Assets/MeshDecimator/Decimated/Manifest.asset";
    private const string Suffix = "_Decimated";
    private const string LangKey = "MeshDecimator_Lang"; // 0 = RU, 1 = EN

    [MenuItem("Tools/VRChat Mesh Decimator", false, 1000)]
    public static void Open()
    {
        var w = GetWindow<MeshDecimatorWindow>("Mesh Decimator");
        w.minSize = new Vector2(560, 520);
        if (Selection.activeGameObject != null)
        {
            w.targetRoot = Selection.activeGameObject;
            w.Scan();
        }
    }

    private class Row
    {
        public Renderer renderer;
        public Mesh mesh;
        public bool include = true;
        public float quality = 0.9f;
        public int tris;
        public int shapes;
        public string label;
    }

    private GameObject targetRoot;
    private readonly List<Row> rows = new List<Row>();
    private Vector2 scroll;
    private float targetTotal = 70000f;
    private string note = "";
    private int lang;

    private string T(string ru, string en) { return lang == 0 ? ru : en; }

    private void OnEnable() { lang = EditorPrefs.GetInt(LangKey, 1); }

    private void SetLang(int v)
    {
        lang = v;
        EditorPrefs.SetInt(LangKey, v);
    }

    private static int TriCount(Mesh m) { return m != null ? m.triangles.Length / 3 : 0; }

    private static Mesh GetMesh(Renderer r)
    {
        var smr = r as SkinnedMeshRenderer;
        if (smr != null) return smr.sharedMesh;
        var mr = r as MeshRenderer;
        if (mr != null)
        {
            var f = mr.GetComponent<MeshFilter>();
            if (f != null) return f.sharedMesh;
        }
        return null;
    }

    private static void SetMesh(Renderer r, Mesh m)
    {
        var smr = r as SkinnedMeshRenderer;
        if (smr != null) { smr.sharedMesh = m; return; }
        var mr = r as MeshRenderer;
        if (mr != null)
        {
            var f = mr.GetComponent<MeshFilter>();
            if (f != null) f.sharedMesh = m;
        }
    }

    private void Scan()
    {
        rows.Clear();
        note = "";
        if (targetRoot == null)
        {
            note = T("Выбери корень аватара в поле выше и нажми «Сканировать».",
                "Pick the avatar root above and press Scan.");
            return;
        }
        foreach (var r in targetRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r is SkinnedMeshRenderer || r is MeshRenderer)
            {
                var m = GetMesh(r);
                if (m == null) continue;
                if (m.name.EndsWith(Suffix)) continue; // already decimated / уже оптимизирован
                rows.Add(new Row
                {
                    renderer = r,
                    mesh = m,
                    tris = TriCount(m),
                    shapes = m.blendShapeCount,
                    label = r.name + "  (" + m.name + ")"
                });
            }
        }
        if (rows.Count == 0)
            note = T("Меши не найдены. Выбери корень аватара.", "No meshes found. Pick the avatar root.");
    }

    private int CurrentTotal() { return rows.Sum(r => r.tris); }
    private int ProjectedTotal()
    {
        int t = 0;
        foreach (var r in rows) t += r.include ? Mathf.RoundToInt(r.tris * r.quality) : r.tris;
        return t;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("VRChat Mesh Decimator", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        if (GUILayout.Toggle(lang == 0, "RU", "MiniButtonLeft")) SetLang(0);
        if (GUILayout.Toggle(lang == 1, "EN", "MiniButtonRight")) SetLang(1);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox(
            T("Как пользоваться (3 шага):\n" +
              "1. Перетащи корень аватара в поле и нажми «Сканировать».\n" +
              "2. Выставь качество каждому мешу (или жми «Авто-подбор под цель»).\n" +
              "3. Жми «Оптимизировать». Оригинальные FBX не меняются, возврат — кнопка «Откатить».",
              "How to use (3 steps):\n" +
              "1. Drag the avatar root into the field and press Scan.\n" +
              "2. Set quality per mesh (or press Auto-fit to target).\n" +
              "3. Press Optimize. Original FBX files are never modified, Revert brings meshes back."),
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        targetRoot = (GameObject)EditorGUILayout.ObjectField(
            T("Корень аватара", "Avatar root"), targetRoot, typeof(GameObject), true);
        if (GUILayout.Button(T("Сканировать", "Scan"), GUILayout.Width(110))) Scan();
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(note)) EditorGUILayout.HelpBox(note, MessageType.Warning);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(T("Меши (", "Meshes (") + rows.Count + ")", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(200));
        foreach (var r in rows)
        {
            EditorGUILayout.BeginHorizontal();
            r.include = EditorGUILayout.Toggle(r.include, GUILayout.Width(18));
            EditorGUILayout.LabelField(r.label + "  |  " + r.tris +
                T(" tris, шейпы: ", " tris, shapes: ") + r.shapes, GUILayout.MinWidth(260));
            EditorGUILayout.LabelField(Mathf.RoundToInt(r.tris * (r.include ? r.quality : 1f)).ToString(),
                GUILayout.Width(70));
            r.quality = EditorGUILayout.Slider(r.quality, 0.3f, 1f);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(T("Легко 0.95", "Light 0.95"))) SetAll(0.95f);
        if (GUILayout.Button(T("Средне 0.90", "Balanced 0.90"))) SetAll(0.90f);
        if (GUILayout.Button(T("Сильно 0.80", "Aggressive 0.80"))) SetAll(0.80f);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        targetTotal = EditorGUILayout.FloatField(T("Цель (всего tris)", "Target (total tris)"), targetTotal);
        if (GUILayout.Button(T("Авто-подбор под цель", "Auto-fit to target"), GUILayout.Width(170))) AutoFit();
        EditorGUILayout.EndHorizontal();

        int cur = CurrentTotal();
        int proj = ProjectedTotal();
        EditorGUILayout.LabelField(
            T("Сейчас: ", "Now: ") + cur +
            T("   →   Прогноз: ", "   →   Projected: ") + proj +
            T("   (срез: ", "   (cut: ") + (cur - proj) + ")");
        float p = cur > 0 ? 1f - (float)(proj - targetTotal) / cur : 0f;
        Rect pr = EditorGUILayout.GetControlRect(false, 18);
        EditorGUI.ProgressBar(pr, Mathf.Clamp01(p),
            proj <= targetTotal ? T("Влезает в цель ✓", "Fits target ✓") : T("Не влезает в цель", "Over target"));

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
        if (GUILayout.Button(T("Оптимизировать", "Optimize"), GUILayout.Height(32))) Optimize();
        GUI.backgroundColor = Color.white;
        if (GUILayout.Button(T("Обновить", "Refresh"), GUILayout.Height(32))) Scan();
        if (GUILayout.Button(T("Откатить", "Revert"), GUILayout.Height(32))) Revert();
        EditorGUILayout.EndHorizontal();
    }

    private void SetAll(float q)
    {
        foreach (var r in rows) if (r.include) r.quality = q;
    }

    private void AutoFit()
    {
        int excluded = rows.Where(r => !r.include).Sum(r => r.tris);
        int included = rows.Where(r => r.include).Sum(r => r.tris);
        if (included <= 0) return;
        float q = (targetTotal - excluded) / included;
        q = Mathf.Clamp(q, 0.3f, 1f);
        foreach (var r in rows) if (r.include) r.quality = q;
        if (targetTotal - excluded < included * 0.3f)
            note = T("Даже quality 0.30 не даст цель. Убери лишние меши/рендеры или подними цель.",
                "Even quality 0.30 cannot hit the target. Exclude extra meshes/renderers or raise the target.");
    }

    private static void EnsureReadable(Mesh src)
    {
        string path = AssetDatabase.GetAssetPath(src);
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp != null && !imp.isReadable)
        {
            imp.isReadable = true;
            imp.SaveAndReimport();
            Debug.Log("[Decimator] Read/Write enabled: " + path);
        }
        else if (imp == null && !src.isReadable)
        {
            throw new System.Exception("Mesh '" + src.name + "' is not readable and is not an FBX: " + path);
        }
    }

    private void Optimize()
    {
        if (rows.Count == 0)
        {
            note = T("Сначала отсканируй аватара.", "Scan the avatar first.");
            return;
        }
        if (!EditorUtility.DisplayDialog(
            T("Оптимизация мешей", "Optimize meshes"),
            T("Создадутся копии мешей (*_Decimated.asset), FBX не тронуты. " +
              "Меш с большим числом блендшейпов может считаться несколько минут, редактор подвиснет. Продолжить?",
              "Mesh copies (*_Decimated.asset) will be created, FBX files stay untouched. " +
              "A mesh with many blendshapes may take several minutes, the Editor will freeze. Continue?"),
            T("Поехали", "Go"), T("Отмена", "Cancel"))) return;

        System.IO.Directory.CreateDirectory(Application.dataPath + "/MeshDecimator/Decimated");
        var manifest = AssetDatabase.LoadAssetAtPath<DecimationManifest>(ManifestPath);
        if (manifest == null)
        {
            manifest = ScriptableObject.CreateInstance<DecimationManifest>();
            AssetDatabase.CreateAsset(manifest, ManifestPath);
        }

        var done = new Dictionary<string, Mesh>(); // src GUID -> decimated
        int n = 0;
        try
        {
            foreach (var r in rows)
            {
                if (!r.include) continue;
                var src = r.mesh;
                if (src.name.EndsWith(Suffix)) continue;
                string srcGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(src));
                Mesh saved;
                if (!done.TryGetValue(srcGuid, out saved))
                {
                    EnsureReadable(src);
                    // source may have been reimported above — refresh reference
                    // источник мог переимпортироваться выше — обновляем ссылку
                    src = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(srcGuid));
                    r.mesh = src;
                    EditorUtility.DisplayProgressBar("Decimator",
                        T("Считаю ", "Processing ") + src.name + "...", 0.2f);
                    var simplifier = new MeshSimplifier();
                    simplifier.Initialize(src);
                    simplifier.SimplificationOptions = new SimplificationOptions
                    {
                        PreserveBorderEdges = true,
                        PreserveUVSeamEdges = true,
                        PreserveUVFoldoverEdges = true,
                        PreserveSurfaceCurvature = true,
                        EnableSmartLink = true,
                        MaxIterationCount = 100,
                        Agressiveness = 7.0
                    };
                    simplifier.SimplifyMesh(r.quality);
                    var dst = simplifier.ToMesh();
                    dst.name = src.name + Suffix;
                    dst.RecalculateBounds();
                    string path = "Assets/MeshDecimator/Decimated/" + dst.name + ".asset";
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing != null) EditorUtility.CopySerialized(dst, existing);
                    else AssetDatabase.CreateAsset(dst, path);
                    saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    done[srcGuid] = saved;
                    manifest.Upsert(src.name, srcGuid,
                        AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(saved)));
                    Debug.Log(string.Format("[Decimator] {0}: {1} -> {2} tris (shapes {3}->{4}, submeshes {5})",
                        src.name, TriCount(src), TriCount(saved),
                        src.blendShapeCount, saved.blendShapeCount, saved.subMeshCount));
                }
                Undo.RecordObject(r.renderer, "Decimate " + src.name);
                SetMesh(r.renderer, saved);
                r.mesh = saved;
                r.tris = TriCount(saved);
                n++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        EditorUtility.SetDirty(manifest);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        note = T("Готово: заменено рендеров: ", "Done: renderers swapped: ") + n +
            T(". Проверь внешность и SDK.", ". Check the look and the SDK.");
    }

    private void Revert()
    {
        var manifest = AssetDatabase.LoadAssetAtPath<DecimationManifest>(ManifestPath);
        if (manifest == null || manifest.entries.Count == 0)
        {
            note = T("Нечего откатывать.", "Nothing to revert.");
            return;
        }
        int n = 0;
        var renderers = targetRoot != null
            ? targetRoot.GetComponentsInChildren<Renderer>(true)
            : Resources.FindObjectsOfTypeAll<Renderer>();
        foreach (var r in renderers)
        {
            var m = GetMesh(r);
            if (m == null || !m.name.EndsWith(Suffix)) continue;
            string decGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m));
            string origGuid;
            if (manifest.TryGetOriginal(decGuid, out origGuid))
            {
                var orig = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(origGuid));
                if (orig != null)
                {
                    Undo.RecordObject(r, "Revert " + m.name);
                    SetMesh(r, orig);
                    n++;
                }
            }
        }
        note = T("Откачено рендеров: ", "Renderers reverted: ") + n + ".";
        Scan();
    }
}
