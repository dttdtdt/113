using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Card.So;
using UnityEditor;
using UnityEngine;

namespace GameSystem.CardSystem.Editor
{
    [CustomEditor(typeof(CardSo), true), CanEditMultipleObjects]
    public sealed class CardSoEditor : UnityEditor.Editor
    {
        private SerializedProperty _cardId;
        private bool _needsValidation = true;
        private readonly List<(string message, MessageType type)> _messages = new();

        private void OnEnable()
        {
            _cardId = serializedObject.FindProperty("cardId");
            EditorApplication.projectChanged += RequestValidation;
            Undo.undoRedoPerformed += RequestValidation;
        }

        private void OnDisable()
        {
            EditorApplication.projectChanged -= RequestValidation;
            Undo.undoRedoPerformed -= RequestValidation;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                EditorGUILayout.PropertyField(_cardId);
            if (EditorGUI.EndChangeCheck()) _needsValidation = true;

            // 继续使用原字段和效果 PropertyDrawer，不改变其他配置的编辑方式。
            DrawPropertiesExcluding(serializedObject, "m_Script", "cardId");
            serializedObject.ApplyModifiedProperties();

            if (_needsValidation) ValidateIds();
            foreach (var entry in _messages) EditorGUILayout.HelpBox(entry.message, entry.type);
            if (_messages.Count == 0)
                EditorGUILayout.HelpBox("Card Id 已配置，未发现与项目内其他卡牌重复。", MessageType.Info);
            if (GUILayout.Button("重新检查 Card Id")) RequestValidation();
        }

        private void RequestValidation()
        {
            _needsValidation = true;
            Repaint();
        }

        private void ValidateIds()
        {
            _needsValidation = false;
            _messages.Clear();
            // 仅在选中、修改 ID、项目变更或主动检查时扫描，不在每次重绘中扫描。
            // CardCatalog 尚未接入，当前按项目资产范围提示重复，不修改或自动分配 ID。
            var cardsById = new Dictionary<string, List<CardSo>>(StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:CardSo", new[] { "Assets" }))
            {
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                {
                    if (!(asset is CardSo card) || string.IsNullOrWhiteSpace(card.CardId)) continue;
                    if (!cardsById.TryGetValue(card.CardId, out var cards))
                        cardsById.Add(card.CardId, cards = new List<CardSo>());
                    cards.Add(card);
                }
            }

            foreach (var selected in targets)
            {
                var card = (CardSo)selected;
                var id = card.CardId;
                if (string.IsNullOrWhiteSpace(id))
                {
                    _messages.Add(($"{card.name}：请配置固定 Card Id，例如 1001_1。", MessageType.Warning));
                    continue;
                }
                if (!string.Equals(id, id.Trim(), StringComparison.Ordinal))
                    _messages.Add(($"{card.name}：Card Id 首尾存在空白，请手动移除。", MessageType.Warning));
                if (!cardsById.TryGetValue(id, out var matches)) continue;
                foreach (var other in matches)
                    if (other != card)
                        _messages.Add(($"Card Id「{id}」重复：{card.name} 与 {other.name}\n" +
                            AssetDatabase.GetAssetPath(other), MessageType.Error));
            }
        }
    }
}
