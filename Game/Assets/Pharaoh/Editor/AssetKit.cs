using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Pharaoh.EditorTools
{
    /// <summary>Saves assets and fills private fields from editor scripts.</summary>
    public static class AssetKit
    {
        public const string Root = "Assets/Pharaoh/";

        /// <summary>Overwrites an asset but keeps its GUID, so references stay valid.</summary>
        public static T Save<T>(T asset, string path) where T : Object
        {
            path = Root + path;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            asset.name = existing.name;
            EditorUtility.CopySerialized(asset, existing);
            Object.DestroyImmediate(asset);
            return existing;
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + path);
            return asset != null ? asset : throw new FileNotFoundException(Root + path);
        }

        public static void Set(Object target, params (string field, object value)[] values)
        {
            using var serialized = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field)
                    ?? throw new ArgumentException($"{target.GetType().Name} has no field {field}");
                Assign(property, value);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.ManagedReference:
                    property.managedReferenceValue = value;
                    break;
                case SerializedPropertyType.ObjectReference:
                    if (value is not Object reference || reference == null)
                        throw new ArgumentException($"{property.propertyPath} was given an empty reference");
                    property.objectReferenceValue = reference;
                    break;
                case SerializedPropertyType.Enum:
                    property.intValue = Convert.ToInt32(value);
                    break;
                case SerializedPropertyType.String:
                    property.stringValue = (string)value;
                    break;
                default:
                    if (property.isArray)
                    {
                        var list = (IList)value;
                        property.arraySize = list.Count;
                        for (int i = 0; i < list.Count; i++) Assign(property.GetArrayElementAtIndex(i), list[i]);
                    }
                    else
                    {
                        property.boxedValue = value;
                    }

                    break;
            }
        }
    }
}
