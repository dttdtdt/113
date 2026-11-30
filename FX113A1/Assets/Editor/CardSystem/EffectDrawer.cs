using System;
using System.Linq;
using GameSystem.CardSystem.Effect.Condition;
using GameSystem.CardSystem.Effect.EffectTemplate;
using GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameSystem.CardSystem.Editor
{
    [CustomPropertyDrawer(typeof(IEffect), true)]
    [CustomPropertyDrawer(typeof(InstantEffect), true)]
    [CustomPropertyDrawer(typeof(TriggeredEffect), true)]
    public sealed class EffectDrawer : PropertyDrawer
    {
        private static float LineHeight => EditorGUIUtility.singleLineHeight;
        private static float Spacing => EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var height = LineHeight;
            if (!property.isExpanded || !property.hasVisibleChildren) return height;
            var child = property.Copy();
            var end = property.GetEndProperty();
            if (child.NextVisible(true))
                do
                {
                    if (SerializedProperty.EqualContents(child, end)) break;
                    height += Spacing + EditorGUI.GetPropertyHeight(child, true);
                } while (child.NextVisible(false));
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            try
            {
                var header = new Rect(position.x, position.y, position.width, LineHeight);
                if (property.propertyType == SerializedPropertyType.ManagedReference)
                {
                    var buttonWidth = Mathf.Min(230, position.width * 0.62f);
                    var labelRect = new Rect(header.x, header.y, header.width - buttonWidth - 4, header.height);
                    DrawFoldout(labelRect, property, label);
                    var button = new Rect(header.xMax - buttonWidth, header.y, buttonWidth, header.height);
                    var current = property.managedReferenceValue?.GetType();
                    var title = property.hasMultipleDifferentValues ? "— 多种类型 —"
                        : current == null ? "选择效果类型" : TypeLabel(current);
                    var indent = EditorGUI.indentLevel;
                    EditorGUI.indentLevel = 0;
                    try
                    {
                        if (EditorGUI.DropdownButton(button, new GUIContent(title), FocusType.Keyboard))
                            ShowTypeMenu(property, current, button);
                    }
                    finally { EditorGUI.indentLevel = indent; }
                }
                else
                {
                    // Buff 的 TriggeredEffect 是固定内联类型，只为其内部 Effect 提供类型选择。
                    DrawFoldout(header, property, label);
                }

                if (!property.isExpanded || !property.hasVisibleChildren) return;
                var child = property.Copy();
                var end = property.GetEndProperty();
                var y = position.y + LineHeight;
                EditorGUI.indentLevel++;
                try
                {
                    if (child.NextVisible(true))
                        do
                        {
                            if (SerializedProperty.EqualContents(child, end)) break;
                            var height = EditorGUI.GetPropertyHeight(child, true);
                            y += Spacing;
                            EditorGUI.PropertyField(new Rect(position.x, y, position.width, height), child, true);
                            y += height;
                        } while (child.NextVisible(false));
                }
                finally { EditorGUI.indentLevel--; }
            }
            finally { EditorGUI.EndProperty(); }
        }

        private static void DrawFoldout(Rect rect, SerializedProperty property, GUIContent label)
        {
            if (property.hasVisibleChildren)
                property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, label, true);
            else EditorGUI.LabelField(rect, label);
        }

        private static void ShowTypeMenu(SerializedProperty property, Type current, Rect position)
        {
            // 回调重新取得属性，避免列表重排或 Inspector 重建后继续使用过期的 SerializedProperty。
            var targets = property.serializedObject.targetObjects;
            var path = property.propertyPath;
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("未配置（清空）"), current == null && !property.hasMultipleDifferentValues,
                () => ReplaceType(targets, path, null));
            menu.AddSeparator("");
            foreach (var type in GetSelectableTypes(DeclaredType(property)))
            {
                var selectedType = type;
                menu.AddItem(new GUIContent(TypeLabel(type)), current == type && !property.hasMultipleDifferentValues,
                    () => ReplaceType(targets, path, selectedType));
            }
            menu.DropDown(position);
        }

        public static Type[] GetSelectableTypes(Type declaredType)
            => TypeCache.GetTypesDerivedFrom<IEffect>()
                .Where(type => declaredType != null && declaredType.IsAssignableFrom(type) && CanCreate(type))
                .OrderBy(type => type.FullName, StringComparer.Ordinal).ToArray();

        // 独立的编辑操作也供 EditMode 验证类型约束与 Undo；不暴露运行时配置修改接口。
        public static void ReplaceType(Object[] targets, string path, Type type)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (type != null && !CanCreate(type)) throw new ArgumentException("Effect type cannot be created.", nameof(type));
            Undo.IncrementCurrentGroup();
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Change effect type");
            try
            {
                foreach (var target in targets)
                {
                    if (target == null) continue;
                    using var serialized = new SerializedObject(target);
                    serialized.Update();
                    var property = serialized.FindProperty(path);
                    if (property == null || property.propertyType != SerializedPropertyType.ManagedReference)
                        throw new ArgumentException("Expected a managed-reference effect property.", nameof(path));
                    var declaredType = DeclaredType(property);
                    if (type != null && (declaredType == null || !declaredType.IsAssignableFrom(type)))
                        throw new ArgumentException("Effect type is not compatible with this field.", nameof(type));
                    if (property.managedReferenceValue?.GetType() == type) continue;
                    property.managedReferenceValue = type == null ? null : Create(type);
                    property.isExpanded = type != null;
                    serialized.ApplyModifiedProperties();
                }
            }
            finally { Undo.CollapseUndoOperations(undoGroup); }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        private static bool CanCreate(Type type)
            => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters
                && type.IsDefined(typeof(SerializableAttribute), false)
                && typeof(IEffect).IsAssignableFrom(type)
                && (type == typeof(TriggeredEffect) || type.GetConstructor(Type.EmptyTypes) != null);

        private static object Create(Type type)
            => type == typeof(TriggeredEffect)
                ? new TriggeredEffect(new TriggerCondition(), null)
                : Activator.CreateInstance(type);

        private static Type DeclaredType(SerializedProperty property)
        {
            var name = property.managedReferenceFieldTypename;
            var separator = name.IndexOf(' ');
            return separator < 0 ? null : Type.GetType(name.Substring(separator + 1) + ", " + name.Substring(0, separator));
        }

        private static string TypeLabel(Type type)
        {
            if (type == typeof(DamageEffect)) return "伤害（DamageEffect）";
            if (type == typeof(DrawEffect)) return "抽牌（DrawEffect）";
            if (type == typeof(GenerateCardEffect)) return "生成卡牌（GenerateCardEffect）";
            if (type == typeof(ApplyBuffEffect)) return "施加 Buff（ApplyBuffEffect）";
            if (type == typeof(TriggeredEffect)) return "扳机效果（TriggeredEffect）";
            return type.FullName;
        }
    }
}
