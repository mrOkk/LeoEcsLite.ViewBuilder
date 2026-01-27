using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using EntityBuilder.Metadata;

namespace EntityBuilder
{
    [CustomPropertyDrawer(typeof(ComponentBuilder))]
    public class BuilderDrawer : PropertyDrawer
    {
        private static object _targetObject;
        private static HashSet<Type> _existingTypes;
        private static List<Type> _authoringTypes;
        private SerializedProperty _parentProperty;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            _existingTypes ??= new HashSet<Type>();
            _authoringTypes ??= new List<Type>();

            var value = property.managedReferenceValue;
            var viewObject = property.serializedObject.targetObject;

            if (viewObject == null)
            {
                base.OnGUI(position, property, label);
                return;
            }

            if (viewObject != _targetObject)
            {
                _existingTypes.Clear();
                _targetObject = viewObject;

                // Get array of ComponentBuilder 1 step higher by property path

                var parentPropertyPath = property.propertyPath.Substring(0, property.propertyPath.LastIndexOf('.'));
                var parentProperty = property.serializedObject.FindProperty(parentPropertyPath);

                if (parentProperty != null && parentProperty.isArray)
                {
                    _parentProperty = parentProperty;
                }
            }

            if (_parentProperty is { isArray: true })
            {
                var isLastNull = _parentProperty.arraySize > 0
                    && _parentProperty
                        .GetArrayElementAtIndex(_parentProperty.arraySize - 1)
                        .managedReferenceValue == null;
                var countCorrection = isLastNull ? -1 : 0;

                if (_parentProperty.arraySize + countCorrection != _existingTypes.Count)
                {
                    _existingTypes.Clear();

                    for (var i = 0; i < _parentProperty.arraySize; i++)
                    {
                        var elementProperty = _parentProperty.GetArrayElementAtIndex(i);
                        var elementValue = elementProperty.managedReferenceValue;
                        if (elementValue != null)
                        {
                            _existingTypes.Add(elementValue.GetType());
                        }
                    }
                }
            }

            if (value == null)
            {
                // button to select authoring
                if (GUI.Button(position, "Select Builder"))
                {
                    _authoringTypes.Clear();
                    // var assembly = typeof(ComponentBuilder).Assembly;
                    // CollectTypes(assembly);
                    var targetAssembly = viewObject.GetType().Assembly;
                    CollectTypes(targetAssembly);

                    var menu = new GenericMenu();
                    foreach (var type in _authoringTypes)
                    {
                        menu.AddItem(new GUIContent(type.Name), false, () =>
                        {
                            property.managedReferenceValue = Activator.CreateInstance(type);
                            property.serializedObject.ApplyModifiedProperties();
                        });
                    }

                    menu.ShowAsContext();
                }
            }
            else
            {
                // display selected authoring
                // var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
                // EditorGUI.LabelField(rect, value.GetType().Name);

                var propertyType = value.GetType();
                EditorGUI.PropertyField(position, property, new GUIContent(propertyType.Name), true);
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return property.managedReferenceValue == null ? EditorGUIUtility.singleLineHeight : EditorGUI.GetPropertyHeight(property, label);
        }

        private void CollectTypes(Assembly assembly)
        {
            var types = assembly.GetTypes();
            foreach (var type in types)
            {
                if (CheckType(type))
                {
                    _authoringTypes.Add(type);
                }
            }
        }

        private bool CheckType(Type type)
        {
            return type != typeof(DefaultNonGenericBuilder)
                && type != typeof(DefaultBuilder<>)
                && !_existingTypes.Contains(type)
                && type.IsSubclassOf(typeof(ComponentBuilder));
        }
    }
}
