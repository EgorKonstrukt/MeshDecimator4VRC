using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityMeshSimplifier;

// VRChat Mesh Decimator — окно оптимизации мешей аватара прямо в Unity.
// FBX-файлы не трогаются: упрощаются копии мешей (*_Decimated.asset).
public class MeshDecimatorWindow : EditorWindow
{
    private const string OutDir = "Assets/MeshDecimator/Decimated";
    private const string ManifestPath = "Assets/MeshDecimator/Decimated/Manifest.asset";
    private const string Suffix = "_Decimated";

    [MenuItem("Tools/VRChat Mesh Decimator", false, 1000)]
    public static void Open()
    {
        var w = GetWindow<MeshDecimatorWindow>("Mesh Decimator");
        w.minSize = new Vector2(560, 480);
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
        if (targetRoot == null) { note = "Выбери корень аватара в поле выше и нажми «Сканировать»."; return; }
        foreach (var r in targetRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r is SkinnedMeshRenderer || r is MeshRenderer)
            {
                var m = GetMesh(r);
                if (m == null) continue;
                if (m.name.EndsWith(Suffix)) continue; // уже оптимизирован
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
        if (rows.Count == 0) note = "Меши не найдены. Выбери корень аватара.";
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
        EditorGUILayout.LabelField("VRChat Mesh Decimator", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Как пользоваться (3 шага):\n" +
            "1. Перетащи корень аватара в поле и нажми «Сканировать».\n" +
            "2. Выставь качество каждому мешу (или жми «Авто-подбор под цель»).\n" +
            "3. Жми «Оптимизировать». Оригинальные FBX не меняются, возврат — кнопка «Откатить».",
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        targetRoot = (GameObject)EditorGUILayout.ObjectField("Корень аватара", targetRoot, typeof(GameObject), true);
        if (GUILayout.Button("Сканировать", GUILayout.Width(110))) Scan();
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(note)) EditorGUILayout.HelpBox(note, MessageType.Warning);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Меши (" + rows.Count + ")", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(200));
        foreach (var r in rows)
        {
            EditorGUILayout.BeginHorizontal();
            r.include = EditorGUILayout.Toggle(r.include, GUILayout.Width(18));
            EditorGUILayout.LabelField(r.label + "  |  " + r.tris + " tris, шейпы: " + r.shapes,
                GUILayout.MinWidth(260));
            EditorGUILayout.LabelField(Mathf.RoundToInt(r.tris * (r.include ? r.quality : 1f)).ToString(),
                GUILayout.Width(70));
            r.quality = EditorGUILayout.Slider(r.quality, 0.3f, 1f);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Легко 0.95")) SetAll(0.95f);
        if (GUILayout.Button("Средне 0.90")) SetAll(0.90f);
        if (GUILayout.Button("Сильно 0.80")) SetAll(0.80f);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        targetTotal = EditorGUILayout.FloatField("Цель (всего tris)", targetTotal);
        if (GUILayout.Button("Авто-подбор под цель", GUILayout.Width(170))) AutoFit();
        EditorGUILayout.EndHorizontal();

        int cur = CurrentTotal();
        int proj = ProjectedTotal();
        EditorGUILayout.LabelField("Сейчас: " + cur + "   →   Прогноз: " + proj + "   (срез: " + (cur - proj) + ")");
        float p = cur > 0 ? 1f - (float)(proj - targetTotal) / cur : 0f;
        EditorGUILayout.ProgressBar(Mathf.Clamp01(p), proj <= targetTotal ? "Влезает в цель ✓" : "Не влезает в цель");

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
        if (GUILayout.Button("Оптимизировать", GUILayout.Height(32))) Optimize();
        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("Обновить", GUILayout.Height(32))) Scan();
        if (GUILayout.Button("Откатить", GUILayout.Height(32))) Revert();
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
            note = "Даже quality 0.30 не даст цель. Убери лишние меши/рендеры или подними цель.";
    }

    private static void EnsureReadable(Mesh src)
    {
        string path = AssetDatabase.GetAssetPath(src);
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp != null && !imp.isReadable)
        {
            imp.isReadable = true;
            imp.SaveAndReimport();
            Debug.Log("[Decimator] Включён Read/Write: " + path);
        }
        else if (imp == null && !src.isReadable)
        {
            throw new System.Exception("Меш '" + src.name + "' нечитаемый и это не FBX: " + path);
        }
    }

    private void Optimize()
    {
        if (rows.Count == 0) { note = "Сначала отсканируй аватара."; return; }
        if (!EditorUtility.DisplayDialog("Оптимизация мешей",
            "Создадутся копии мешей (*_Decimated.asset), FBX не тронуты. " +
            "Меш с большим числом блендшейпов может считаться несколько минут, редактор подвиснет. Продолжить?",
            "Поехали", "Отмена")) return;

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
                    // источник мог переимпортироваться — обновим ссылку
                    src = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(srcGuid));
                    r.mesh = src;
                    EditorUtility.DisplayProgressBar("Decimator", "Считаю " + src.name + "...", 0.2f);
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
                    Debug.Log(string.Format("[Decimator] {0}: {1} -> {2} tris (шейпы {3}->{4}, субмеши {5})",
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
        note = "Готово: заменено рендеров: " + n + ". Проверь внешность и SDK.";
    }

    private void Revert()
    {
        var manifest = AssetDatabase.LoadAssetAtPath<DecimationManifest>(ManifestPath);
        if (manifest == null || manifest.entries.Count == 0) { note = "Нечего откатывать."; return; }
        int n = 0;
        var renderers = targetRoot != null
            ? targetRoot.GetComponentsInChildren<Renderer>(true)
            : FindObjectsOfType<Renderer>();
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
        note = "Откачено рендеров: " + n + ".";
        Scan();
    }
}
