using System;
using System.Collections.Generic;
using UnityEngine;
using CrowSupport.Events;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SOReferenceSearcher : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("SO Search")]
    [SerializeField] private ScriptableObject target;

    private List<ScriptInvokerEntry> potentialInvokers = new();
    private List<ScriptListenerEntry> listeners = new();

    public List<ScriptInvokerEntry> PotentialInvokers => potentialInvokers;
    public List<ScriptListenerEntry> Listeners => listeners;

    private void OnValidate()
    {
        gameObject.tag = "EditorOnly";
        if (PrefabUtility.IsPartOfPrefabAsset(gameObject)) return;

        Search();
    }

    public void Search()
    {
        potentialInvokers.Clear();
        listeners.Clear();

        if (target == null) return;

        foreach (var gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!gameObject.scene.IsValid()) continue;

            foreach (var script in gameObject.GetComponents<MonoBehaviour>())
            {
                if (script == null || script == this) continue;
                if (!ReferencesEvent(script)) continue;

                if (IsListener(script))
                {
                    listeners.Add(new ScriptListenerEntry
                    {
                        script = script,
                        info = GetInfo(script),
                    });
                }
                else
                {
                    potentialInvokers.Add(new ScriptInvokerEntry
                    {
                        script = script,
                        info = GetInfo(script)
                    });
                }
            }
        }

        EditorUtility.SetDirty(this);
    }

    private bool ReferencesEvent(MonoBehaviour script)
    {
        var serializedObject = new SerializedObject(script);
        var property = serializedObject.GetIterator();

        while (property.NextVisible(true))
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == target)
                return true;
        }

        return false;
    }

    private string GetInfo(MonoBehaviour script)
    {
        var serializedObject = new SerializedObject(script);
        var property = serializedObject.GetIterator();

        while (property.NextVisible(true))
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != target)
                continue;

            return $"{property.name} | {(script.isActiveAndEnabled ? "Enabled" : "Disabled")}";
        }

        return $"{(script.isActiveAndEnabled ? "Enabled" : "Disabled")}";
    }

    private static bool IsListener(MonoBehaviour script)
    {
        return script is EventListenerBase;
    }
#endif
}

#if UNITY_EDITOR
[Serializable]
public class ScriptInvokerEntry
{
    public UnityEngine.Object script;

    [TextArea]
    public string info;
}

[Serializable]
public class ScriptListenerEntry
{
    public UnityEngine.Object script;

    [TextArea]
    public string info;
}

[CustomEditor(typeof(SOReferenceSearcher))]
public class ScriptableObjectReferenceSearcherEditor : Editor
{
    private bool showInvokers = true;
    private bool showListeners = true;

    public override void OnInspectorGUI()
    {
        var searcher = (SOReferenceSearcher)target;

        DrawDefaultInspector();

        if (PrefabUtility.IsPartOfPrefabAsset(searcher.gameObject)) return;

        if (GUILayout.Button("Reload"))
        {
            searcher.Search();
        }

        EditorGUILayout.Space();

        showInvokers = EditorGUILayout.Foldout(showInvokers, $"Potential Listeners/Invokers ({searcher.PotentialInvokers.Count})", true);

        if (showInvokers)
        {
            foreach (var entry in searcher.PotentialInvokers)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.ObjectField("Object", entry.script, typeof(UnityEngine.Object), true);
                EditorGUILayout.LabelField("Info", entry.info);

                EditorGUILayout.EndVertical();
            }
        }

        EditorGUILayout.Space();

        showListeners = EditorGUILayout.Foldout(showListeners, $"Listeners ({searcher.Listeners.Count})", true);

        if (showListeners)
        {
            foreach (var entry in searcher.Listeners)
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