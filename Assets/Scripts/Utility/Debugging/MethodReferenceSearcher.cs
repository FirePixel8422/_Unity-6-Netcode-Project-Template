using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Events;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class MethodReferenceSearcher : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("Method Search")]
    [SerializeField] private MonoBehaviour target;
    [SerializeField] private string methodName;

    private List<MethodReferenceEntry> methodReferences = new();
    public List<MethodReferenceEntry> MethodReferences => methodReferences;

    private void OnValidate()
    {
        gameObject.tag = "EditorOnly";

        if (PrefabUtility.IsPartOfPrefabAsset(gameObject)) return;

        Search();
    }

    public void Search()
    {
        methodReferences.Clear();

        if (target == null || string.IsNullOrEmpty(methodName)) return;

        foreach (var gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!gameObject.scene.IsValid()) continue;

            foreach (var script in gameObject.GetComponents<MonoBehaviour>())
            {
                if (script == null || script == this) continue;

                if (ReferencesMethod(script))
                {
                    methodReferences.Add(new MethodReferenceEntry
                    {
                        script = script,
                        info = script.isActiveAndEnabled ? "Enabled" : "Disabled"
                    });
                }
            }
        }

        EditorUtility.SetDirty(this);
    }

    private bool ReferencesMethod(MonoBehaviour script)
    {
        return ContainsMethodReference(script, new HashSet<object>(ReferenceComparer.Instance), script);
    }

    private bool ContainsMethodReference(object value, HashSet<object> visited, MonoBehaviour root)
    {
        if (value == null) { return false; }

        if (value is UnityEventBase unityEvent)
        {
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (unityEvent.GetPersistentTarget(i) != target) continue;
                if (unityEvent.GetPersistentMethodName(i) == methodName) { return true; }
            }

            return false;
        }

        if (value is UnityEngine.Object object1 && object1 != root) { return false; }
        if (value is string || value.GetType().IsPrimitive || value.GetType().IsEnum) { return false; }
        if (!value.GetType().IsValueType && !visited.Add(value)) { return false; }

        if (value is IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ContainsMethodReference(list[i], visited, root)) { return true; }
            }

            return false;
        }

        Type type = value.GetType();
        if (value is UnityEngine.Object @object && @object != root && !type.IsValueType) { return false; }

        while (type != null)
        {
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

            foreach (var field in fields)
            {
                if (field.IsStatic || field.IsNotSerialized) continue;
                if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), true) && !field.IsDefined(typeof(SerializeReference), true)) continue;

                if (ContainsMethodReference(field.GetValue(value), visited, root)) { return true; }
            }

            type = type.BaseType;
        }

        return false;
    }

    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();

        public new bool Equals(object x, object y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
#endif
}

#if UNITY_EDITOR
[Serializable]
public class MethodReferenceEntry
{
    public UnityEngine.Object script;

    [TextArea]
    public string info;
}

[CustomEditor(typeof(MethodReferenceSearcher))]
public class MethodReferenceSearcherEditor : Editor
{
    private bool showMethodReferences = true;

    public override void OnInspectorGUI()
    {
        var searcher = (MethodReferenceSearcher)target;

        DrawDefaultInspector();

        if (PrefabUtility.IsPartOfPrefabAsset(searcher.gameObject)) return;

        if (GUILayout.Button("Reload"))
        {
            searcher.Search();
        }

        EditorGUILayout.Space();

        showMethodReferences = EditorGUILayout.Foldout(showMethodReferences, $"Method References ({searcher.MethodReferences.Count})", true);

        if (showMethodReferences)
        {
            foreach (var entry in searcher.MethodReferences)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.ObjectField("Object", entry.script, typeof(UnityEngine.Object), true);
                EditorGUILayout.LabelField("Info", entry.info);

                EditorGUILayout.EndVertical();
            }
        }
    }
}
#endif