using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Fire_Pixel.Utility
{
    public static class InspectorButtonDrawer
    {
        private const float ButtonHeight = 20f;
        private const float BoxPadding = 4f;
        private const float TabWidth = 15f;
        private const float FoldoutIndent = 15f;

        private class MethodCacheEntry
        {
            public MethodInfo method;
            public ParameterInfo[] parameters;
            public object[] args;
        }

        private static readonly Dictionary<string, MethodCacheEntry> cache = new();
        private static readonly HashSet<Type> compatibilityWarnings = new();

        #region Property Drawing

        public static float GetPropertyHeight(SerializedObject serializedObject, SerializedProperty property)
        {
            Type type = GetPropertyType(property);

            if (type == null || !IsMarked(type))
                return EditorGUI.GetPropertyHeight(property, true);

            float height = EditorGUI.GetPropertyHeight(property, true);

            if (!property.isExpanded)
                return height;

            object value = GetValue(serializedObject.targetObject, property.propertyPath);

            if (value == null)
                return height;

            height += EditorGUIUtility.standardVerticalSpacing;
            height += GetMethodsHeight(value, serializedObject.targetObject, property.propertyPath);

            return height;
        }

        public static void DrawProperty(Rect position, SerializedObject serializedObject, SerializedProperty property)
        {
            Type type = GetPropertyType(property);

            if (type == null || !IsMarked(type))
            {
                EditorGUI.PropertyField(position, property, true);
                return;
            }

            WarnIfMissingCompatibility(type, serializedObject.targetObject);
            DrawMarkedProperty(position, serializedObject, property);
        }

        public static void DrawProperty(SerializedObject serializedObject, SerializedProperty property)
        {
            float height = GetPropertyHeight(serializedObject, property);
            Rect position = EditorGUILayout.GetControlRect(false, height);
            DrawProperty(position, serializedObject, property);
        }

        public static void DrawObjectMethods(object obj)
        {
            if (obj == null)
                return;

            UnityEngine.Object rootObject = obj as UnityEngine.Object;
            string path = obj.GetType().Name;
            float height = GetMethodsHeight(obj, rootObject, path);

            if (height <= 0f)
                return;

            Rect position = EditorGUILayout.GetControlRect(false, height);
            DrawMethods(obj, rootObject, path, position);
        }

        private static void DrawMarkedProperty(Rect position, SerializedObject serializedObject, SerializedProperty property)
        {
            float propertyHeight = EditorGUI.GetPropertyHeight(property, true);
            Rect propertyRect = new Rect(position.x, position.y, position.width, propertyHeight);

            EditorGUI.PropertyField(propertyRect, property, true);

            if (!property.isExpanded)
                return;

            object value = GetValue(serializedObject.targetObject, property.propertyPath);

            if (value == null)
                return;

            float spacing = EditorGUIUtility.standardVerticalSpacing;
            Rect methodsRect = new Rect(position.x, propertyRect.yMax + spacing, position.width, position.height - propertyHeight - spacing);

            DrawMethods(value, serializedObject.targetObject, property.propertyPath, methodsRect);
        }

        #endregion

        #region Method Drawing

        private static float GetMethodsHeight(object obj, UnityEngine.Object rootObject, string path)
        {
            MethodInfo[] methods = obj.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            float height = 0f;
            float spacing = EditorGUIUtility.standardVerticalSpacing;

            foreach (MethodInfo method in methods)
            {
                InspectorButtonAttribute button = method.GetCustomAttribute<InspectorButtonAttribute>();

                if (button == null)
                    continue;

                height += GetMethodHeight(rootObject, method, button, path);
                height += spacing;
            }

            if (height > 0f)
                height -= spacing;

            return height;
        }

        private static float GetMethodHeight(UnityEngine.Object rootObject, MethodInfo method, InspectorButtonAttribute button, string path)
        {
            MethodCacheEntry entry = GetCacheEntry(rootObject, method, path);

            if (entry.parameters.Length == 0)
                return ButtonHeight;

            float spacing = EditorGUIUtility.standardVerticalSpacing;
            float height = BoxPadding + ButtonHeight + spacing + EditorGUIUtility.singleLineHeight;

            string foldoutKey = GetParameterFoldoutKey(rootObject, method, path);

            if (GetParameterFoldout(foldoutKey))
            {
                height += spacing;

                for (int i = 0; i < entry.parameters.Length; i++)
                {
                    height += GetParameterHeight(entry.parameters[i], entry.args[i], GetParameterKey(rootObject, method, path, i));
                    height += spacing;
                }

                height -= spacing;
            }

            height += BoxPadding;

            return height;
        }

        private static void DrawMethods(object obj, UnityEngine.Object rootObject, string path, Rect position)
        {
            MethodInfo[] methods = obj.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            float y = position.y;
            float spacing = EditorGUIUtility.standardVerticalSpacing;

            foreach (MethodInfo method in methods)
            {
                InspectorButtonAttribute button = method.GetCustomAttribute<InspectorButtonAttribute>();

                if (button == null)
                    continue;

                float height = GetMethodHeight(rootObject, method, button, path);
                Rect methodRect = new Rect(position.x, y, position.width, height);

                DrawMethod(methodRect, obj, rootObject, method, button, path);

                y += height + spacing;
            }
        }

        private static MethodCacheEntry GetCacheEntry(UnityEngine.Object rootObject, MethodInfo method, string path)
        {
            string rootId = rootObject != null ? rootObject.GetEntityId().ToString() : "null";
            string key = $"{rootId}_{path}_{method.MetadataToken}";

            if (cache.TryGetValue(key, out MethodCacheEntry entry))
                return entry;

            ParameterInfo[] parameters = method.GetParameters();

            entry = new MethodCacheEntry
            {
                method = method,
                parameters = parameters,
                args = new object[parameters.Length]
            };

            cache[key] = entry;

            return entry;
        }

        private static void DrawMethod(Rect position, object obj, UnityEngine.Object rootObject, MethodInfo method, InspectorButtonAttribute button, string path)
        {
            MethodCacheEntry entry = GetCacheEntry(rootObject, method, path);
            float spacing = EditorGUIUtility.standardVerticalSpacing;

            bool allowed = button.AllowUsageOutsidePlayMode || EditorApplication.isPlaying;
            string label = string.IsNullOrEmpty(button.Label) ? ObjectNames.NicifyVariableName(method.Name) : button.Label;

            if (!allowed)
                label += " (Play Mode Only)";

            if (entry.parameters.Length == 0)
            {
                Rect buttonRect = new Rect(position.x, position.y, position.width, ButtonHeight);

                using (new EditorGUI.DisabledScope(!allowed))
                {
                    if (GUI.Button(buttonRect, label))
                        InvokeMethod(obj, rootObject, method, entry.args, label);
                }

                return;
            }

            GUI.Box(position, GUIContent.none, EditorStyles.helpBox);

            float y = position.y + BoxPadding;

            Rect buttonRectWithParameters = new Rect(position.x + BoxPadding, y, position.width - BoxPadding * 2f, ButtonHeight);

            using (new EditorGUI.DisabledScope(!allowed))
            {
                if (GUI.Button(buttonRectWithParameters, label))
                    InvokeMethod(obj, rootObject, method, entry.args, label);
            }

            y += ButtonHeight + spacing;

            string foldoutKey = GetParameterFoldoutKey(rootObject, method, path);
            bool expanded = GetParameterFoldout(foldoutKey);

            Rect foldoutRect = new Rect(position.x + BoxPadding + TabWidth, y, position.width - BoxPadding * 2f - TabWidth, EditorGUIUtility.singleLineHeight);
            bool newExpanded = EditorGUI.Foldout(foldoutRect, expanded, "Parameters", true);

            if (newExpanded != expanded)
                SetParameterFoldout(foldoutKey, newExpanded);

            if (!newExpanded)
                return;

            y += EditorGUIUtility.singleLineHeight + spacing;

            for (int i = 0; i < entry.parameters.Length; i++)
            {
                string parameterKey = GetParameterKey(rootObject, method, path, i);
                float height = GetParameterHeight(entry.parameters[i], entry.args[i], parameterKey);

                Rect parameterRect = new Rect(position.x + BoxPadding, y, position.width - BoxPadding * 2f, height);

                entry.args[i] = DrawParameter(parameterRect, entry.parameters[i], entry.args[i], parameterKey);

                y += height + spacing;
            }
        }

        private static void InvokeMethod(object obj, UnityEngine.Object rootObject, MethodInfo method, object[] args, string label)
        {
            if (rootObject != null)
                Undo.RecordObject(rootObject, label);

            try
            {
                method.Invoke(obj, args.Length == 0 ? null : args);

                if (rootObject != null)
                {
                    EditorUtility.SetDirty(rootObject);
                    SerializedObjectUpdate(rootObject);
                }
            }
            catch (TargetInvocationException exception)
            {
                Debug.LogException(exception.InnerException ?? exception);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        #endregion

        #region Parameter Drawing

        private static float GetParameterHeight(ParameterInfo parameter, object current, string key)
        {
            return GetValueHeight(parameter.ParameterType, current, key);
        }

        private static float GetValueHeight(Type type, object current, string key)
        {
            float height = EditorGUIUtility.singleLineHeight;

            if (!IsExpandableType(type) || !GetParameterFoldout(key))
                return height;

            height += EditorGUIUtility.standardVerticalSpacing;

            if (IsCollectionType(type))
            {
                int count = GetCollectionCount(current);

                for (int i = 0; i < count; i++)
                {
                    object element = GetCollectionElement(current, type, i);
                    height += GetValueHeight(GetCollectionElementType(type), element, $"{key}.Element{i}");
                    height += EditorGUIUtility.standardVerticalSpacing;
                }

                if (count > 0)
                    height -= EditorGUIUtility.standardVerticalSpacing;

                return height + BoxPadding;
            }

            foreach (FieldInfo field in GetSerializableFields(type))
            {
                string fieldKey = $"{key}.{field.Name}";
                height += GetValueHeight(field.FieldType, current != null ? field.GetValue(current) : null, fieldKey);
                height += EditorGUIUtility.standardVerticalSpacing;
            }

            if (GetSerializableFields(type).Length > 0)
                height -= EditorGUIUtility.standardVerticalSpacing;

            return height + BoxPadding;
        }

        private static object DrawParameter(Rect position, ParameterInfo parameter, object current, string key)
        {
            return DrawValue(position, parameter.Name, parameter.ParameterType, current, key);
        }

        private static object DrawValue(Rect position, string label, Type type, object current, string key)
        {
            if (IsCollectionType(type))
                return DrawCollection(position, label, type, current, key);

            if (IsSerializableType(type))
                return DrawSerializableObject(position, label, type, current, key);

            return DrawSimpleField(position, label, type, current);
        }

        private static object DrawCollection(Rect position, string label, Type type, object current, string key)
        {
            bool expanded = GetParameterFoldout(key);
            int count = GetCollectionCount(current);

            float buttonWidth = 20f;
            float sizeWidth = 38f;
            float rightWidth = buttonWidth * 2f + sizeWidth + 4f;

            Rect foldoutRect = new Rect(position.x + FoldoutIndent, position.y, position.width - rightWidth - FoldoutIndent, EditorGUIUtility.singleLineHeight);
            Rect minusRect = new Rect(position.xMax - rightWidth, position.y, buttonWidth, EditorGUIUtility.singleLineHeight);
            Rect plusRect = new Rect(minusRect.xMax + 2f, position.y, buttonWidth, EditorGUIUtility.singleLineHeight);
            Rect sizeRect = new Rect(plusRect.xMax + 2f, position.y, sizeWidth, EditorGUIUtility.singleLineHeight);

            bool newExpanded = EditorGUI.Foldout(foldoutRect, expanded, label, true);

            if (newExpanded != expanded)
                SetParameterFoldout(key, newExpanded);

            if (!newExpanded)
                return current;

            float totalHeight = GetValueHeight(type, current, key);
            Rect boxRect = new Rect(position.x, position.y, position.width, totalHeight);
            GUI.Box(boxRect, GUIContent.none, EditorStyles.helpBox);

            if (current == null)
            {
                current = CreateCollection(type);
                count = 0;
            }

            using (new EditorGUI.DisabledScope(count <= 0))
            {
                if (GUI.Button(minusRect, "-"))
                    count--;
            }

            if (GUI.Button(plusRect, "+"))
                count++;

            int newCount = Mathf.Max(0, EditorGUI.IntField(sizeRect, count));

            if (newCount != GetCollectionCount(current))
                current = ResizeCollection(current, type, newCount);

            count = GetCollectionCount(current);

            float y = position.y + EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            Type elementType = GetCollectionElementType(type);

            for (int i = 0; i < count; i++)
            {
                string elementKey = $"{key}.Element{i}";
                object element = GetCollectionElement(current, type, i);

                float height = GetValueHeight(elementType, element, elementKey);
                Rect elementRect = new Rect(position.x + FoldoutIndent * 2f, y, position.width - FoldoutIndent * 2f - BoxPadding, height);

                object newElement = DrawValue(elementRect, $"Element {i}", elementType, element, elementKey);

                if (!Equals(element, newElement))
                    SetCollectionElement(current, type, i, newElement);

                y += height + EditorGUIUtility.standardVerticalSpacing;
            }

            return current;
        }

        private static object DrawSerializableObject(Rect position, string label, Type type, object current, string key)
        {
            bool expanded = GetParameterFoldout(key);

            Rect foldoutRect = new Rect(position.x + FoldoutIndent, position.y, position.width - FoldoutIndent, EditorGUIUtility.singleLineHeight);
            bool newExpanded = EditorGUI.Foldout(foldoutRect, expanded, label, true);

            if (newExpanded != expanded)
                SetParameterFoldout(key, newExpanded);

            if (!newExpanded)
                return current;

            float totalHeight = GetValueHeight(type, current, key);
            Rect boxRect = new Rect(position.x, position.y, position.width, totalHeight);
            GUI.Box(boxRect, GUIContent.none, EditorStyles.helpBox);

            if (current == null)
            {
                try
                {
                    current = Activator.CreateInstance(type, true);
                }
                catch
                {
                    Rect errorRect = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight, position.width, EditorGUIUtility.singleLineHeight);
                    EditorGUI.LabelField(errorRect, "Cannot create instance");
                    return current;
                }
            }

            if (current == null)
                return current;

            float y = position.y + EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            foreach (FieldInfo field in GetSerializableFields(type))
            {
                string fieldKey = $"{key}.{field.Name}";
                float height = GetValueHeight(field.FieldType, field.GetValue(current), fieldKey);

                Rect fieldRect = new Rect(position.x + FoldoutIndent * 2f, y, position.width - FoldoutIndent * 2f - BoxPadding, height);

                object oldValue = field.GetValue(current);
                object newValue = DrawValue(fieldRect, ObjectNames.NicifyVariableName(field.Name), field.FieldType, oldValue, fieldKey);

                if (!Equals(oldValue, newValue))
                    field.SetValue(current, newValue);

                y += height + EditorGUIUtility.standardVerticalSpacing;
            }

            return current;
        }

        private static object DrawSimpleField(Rect position, string label, Type type, object current)
        {
            if (type == typeof(int))
                return EditorGUI.IntField(position, label, current != null ? (int)current : 0);

            if (type == typeof(float))
                return EditorGUI.FloatField(position, label, current != null ? (float)current : 0f);

            if (type == typeof(bool))
                return EditorGUI.Toggle(position, label, current != null && (bool)current);

            if (type == typeof(string))
                return EditorGUI.TextField(position, label, current as string ?? "");

            if (type == typeof(long))
                return EditorGUI.LongField(position, label, current != null ? (long)current : 0L);

            if (type == typeof(double))
                return EditorGUI.DoubleField(position, label, current != null ? (double)current : 0d);

            if (type == typeof(Vector2))
                return EditorGUI.Vector2Field(position, label, current != null ? (Vector2)current : Vector2.zero);

            if (type == typeof(Vector3))
                return EditorGUI.Vector3Field(position, label, current != null ? (Vector3)current : Vector3.zero);

            if (type == typeof(Vector4))
                return EditorGUI.Vector4Field(position, label, current != null ? (Vector4)current : Vector4.zero);

            if (type == typeof(Vector2Int))
                return EditorGUI.Vector2IntField(position, label, current != null ? (Vector2Int)current : Vector2Int.zero);

            if (type == typeof(Vector3Int))
                return EditorGUI.Vector3IntField(position, label, current != null ? (Vector3Int)current : Vector3Int.zero);

            if (type == typeof(Color))
                return EditorGUI.ColorField(position, label, current != null ? (Color)current : Color.white);

            if (type == typeof(Rect))
                return EditorGUI.RectField(position, label, current != null ? (Rect)current : default);

            if (type == typeof(RectInt))
                return EditorGUI.RectIntField(position, label, current != null ? (RectInt)current : default);

            if (type == typeof(Bounds))
                return EditorGUI.BoundsField(position, label, current != null ? (Bounds)current : default);

            if (type == typeof(BoundsInt))
                return EditorGUI.BoundsIntField(position, label, current != null ? (BoundsInt)current : default);

            if (type == typeof(AnimationCurve))
                return EditorGUI.CurveField(position, label, current as AnimationCurve ?? new AnimationCurve());

            if (type == typeof(Quaternion))
            {
                Quaternion value = current != null ? (Quaternion)current : Quaternion.identity;
                Vector4 vector = new Vector4(value.x, value.y, value.z, value.w);
                vector = EditorGUI.Vector4Field(position, label, vector);
                return new Quaternion(vector.x, vector.y, vector.z, vector.w);
            }

            if (type.IsEnum)
            {
                Enum value = current as Enum ?? (Enum)Activator.CreateInstance(type);

                return Attribute.IsDefined(type, typeof(FlagsAttribute))
                    ? EditorGUI.EnumFlagsField(position, label, value)
                    : EditorGUI.EnumPopup(position, label, value);
            }

            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return EditorGUI.ObjectField(position, label, current as UnityEngine.Object, type, true);

            EditorGUI.LabelField(position, $"{label} (unsupported: {type.Name})");
            return current;
        }

        #endregion

        #region Collections

        private static bool IsCollectionType(Type type)
        {
            return type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>));
        }

        private static Type GetCollectionElementType(Type type)
        {
            return type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
        }

        private static int GetCollectionCount(object collection)
        {
            if (collection == null)
                return 0;

            if (collection is Array array)
                return array.Length;

            if (collection is System.Collections.IList list)
                return list.Count;

            return 0;
        }

        private static object GetCollectionElement(object collection, Type type, int index)
        {
            if (collection is Array array)
                return array.GetValue(index);

            if (collection is System.Collections.IList list)
                return list[index];

            return null;
        }

        private static void SetCollectionElement(object collection, Type type, int index, object value)
        {
            if (collection is Array array)
                array.SetValue(value, index);
            else if (collection is System.Collections.IList list)
                list[index] = value;
        }

        private static object CreateCollection(Type type)
        {
            if (type.IsArray)
                return Array.CreateInstance(type.GetElementType(), 0);

            return Activator.CreateInstance(type);
        }

        private static object ResizeCollection(object collection, Type type, int size)
        {
            Type elementType = GetCollectionElementType(type);
            int oldCount = GetCollectionCount(collection);

            if (type.IsArray)
            {
                Array oldArray = collection as Array;
                Array newArray = Array.CreateInstance(elementType, size);

                if (oldArray != null)
                {
                    for (int i = 0; i < Mathf.Min(oldCount, size); i++)
                        newArray.SetValue(oldArray.GetValue(i), i);
                }

                for (int i = oldCount; i < size; i++)
                    newArray.SetValue(CreateDefaultValue(elementType), i);

                return newArray;
            }

            System.Collections.IList list = collection as System.Collections.IList;

            if (list == null)
                list = (System.Collections.IList)CreateCollection(type);

            while (list.Count > size)
                list.RemoveAt(list.Count - 1);

            while (list.Count < size)
                list.Add(CreateDefaultValue(elementType));

            return list;
        }

        private static object CreateDefaultValue(Type type)
        {
            if (type == typeof(string))
                return "";

            if (type.IsValueType)
                return Activator.CreateInstance(type);

            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return null;

            if (IsCollectionType(type))
                return CreateCollection(type);

            if (IsSerializableType(type))
            {
                try
                {
                    return Activator.CreateInstance(type, true);
                }
                catch
                {
                    return null;
                }
            }

            return null;
        }

        #endregion

        #region Serialization

        private static bool IsExpandableType(Type type)
        {
            return IsCollectionType(type) || IsSerializableType(type);
        }

        private static bool IsSerializableType(Type type)
        {
            return IsSerializableType(type, new HashSet<Type>());
        }

        private static bool IsSerializableType(Type type, HashSet<Type> visited)
        {
            if (type == null || type.IsPointer || type.IsInterface || type.IsAbstract)
                return false;

            if (type == typeof(string) || type.IsPrimitive || type.IsEnum)
                return false;

            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return false;

            if (IsSimpleFieldType(type))
                return false;

            if (IsCollectionType(type))
                return IsSupportedFieldType(GetCollectionElementType(type), visited);

            if (!type.IsDefined(typeof(SerializableAttribute), false))
                return false;

            if (!visited.Add(type))
                return false;

            FieldInfo[] fields = GetSerializableFields(type);

            foreach (FieldInfo field in fields)
            {
                if (!IsSupportedFieldType(field.FieldType, visited))
                {
                    visited.Remove(type);
                    return false;
                }
            }

            visited.Remove(type);
            return true;
        }

        private static bool IsSupportedFieldType(Type type, HashSet<Type> visited)
        {
            if (IsSimpleFieldType(type))
                return true;

            if (type == typeof(string) || type.IsPrimitive || type.IsEnum)
                return type != typeof(decimal);

            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
                return true;

            if (IsCollectionType(type))
                return IsSupportedFieldType(GetCollectionElementType(type), visited);

            return IsSerializableType(type, visited);
        }

        private static bool IsSimpleFieldType(Type type)
        {
            return type == typeof(Vector2) ||
                   type == typeof(Vector3) ||
                   type == typeof(Vector4) ||
                   type == typeof(Vector2Int) ||
                   type == typeof(Vector3Int) ||
                   type == typeof(Color) ||
                   type == typeof(Rect) ||
                   type == typeof(RectInt) ||
                   type == typeof(Bounds) ||
                   type == typeof(BoundsInt) ||
                   type == typeof(Quaternion) ||
                   type == typeof(AnimationCurve);
        }

        private static FieldInfo[] GetSerializableFields(Type type)
        {
            List<FieldInfo> fields = new();

            while (type != null && type != typeof(object))
            {
                FieldInfo[] declaredFields = type.GetFields(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly);

                foreach (FieldInfo field in declaredFields)
                {
                    if (field.IsStatic || field.IsInitOnly || field.IsLiteral || field.IsNotSerialized)
                        continue;

                    if (!field.IsPublic &&
                        !Attribute.IsDefined(field, typeof(SerializeField)) &&
                        !Attribute.IsDefined(field, typeof(SerializeReference)))
                        continue;

                    fields.Add(field);
                }

                type = type.BaseType;
            }

            return fields.ToArray();
        }

        #endregion

        #region Foldouts

        private static bool GetParameterFoldout(string key) => SessionState.GetBool(key, false);

        private static void SetParameterFoldout(string key, bool value) => SessionState.SetBool(key, value);

        private static string GetParameterFoldoutKey(UnityEngine.Object rootObject, MethodInfo method, string path)
        {
            return $"InspectorButton.Parameters.{rootObject?.GetInstanceID()}.{path}.{method.MetadataToken}";
        }

        private static string GetParameterKey(UnityEngine.Object rootObject, MethodInfo method, string path, int index)
        {
            return $"{GetParameterFoldoutKey(rootObject, method, path)}.Parameter{index}";
        }

        #endregion

        #region Utilities

        private static void WarnIfMissingCompatibility(Type type, UnityEngine.Object rootObject)
        {
            if (type.GetCustomAttribute<InspectorButtonCompatibilityAttribute>() != null)
                return;

            MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (MethodInfo method in methods)
            {
                if (method.GetCustomAttribute<InspectorButtonAttribute>() == null)
                    continue;

                if (compatibilityWarnings.Add(type))
                    Debug.LogError($"{ObjectNames.NicifyVariableName(type.Name)} is missing [InspectorButtonCompatibility]. [InspectorButton] only works on non-MonoBehaviour targets when they have the [InspectorButtonCompatibility] attribute.", rootObject);

                return;
            }
        }

        private static Type GetPropertyType(SerializedProperty property)
        {
            Type type = property.serializedObject.targetObject.GetType();
            string[] parts = property.propertyPath.Split('.');

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];

                if (part == "Array" && i + 1 < parts.Length && parts[i + 1].StartsWith("data["))
                    return null;

                FieldInfo field = GetField(type, part);

                if (field == null)
                    return null;

                type = field.FieldType;
            }

            return type;
        }

        private static FieldInfo GetField(Type type, string fieldName)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

                if (field != null)
                    return field;

                type = type.BaseType;
            }

            return null;
        }

        private static bool IsMarked(Type type) => type.GetCustomAttribute<InspectorButtonCompatibilityAttribute>() != null;

        private static object GetValue(object obj, string path)
        {
            if (obj == null)
                return null;

            string[] parts = path.Split('.');

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];

                if (part == "Array" && i + 1 < parts.Length && parts[i + 1].StartsWith("data["))
                    return null;

                FieldInfo field = GetField(obj.GetType(), part);

                if (field == null)
                    return null;

                obj = field.GetValue(obj);

                if (obj == null)
                    return null;
            }

            return obj;
        }

        private static void SerializedObjectUpdate(UnityEngine.Object obj)
        {
            EditorUtility.SetDirty(obj);
        }

        #endregion
    }
}