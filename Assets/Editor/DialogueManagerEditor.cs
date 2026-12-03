using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueManager))]
public class DialogueManagerEditor : Editor
{
    // 折りたたみ状態（Inspectorの折りたたみを保持）
    private bool showBasicUI = true;
    private bool showEffectUI = false;
    private bool showFlowUI = false;
    private bool showDialogueData = true;

    private int selectedTab = 0;
    private readonly string[] tabLabels = { "導入 (Intro)", "幕間 (Interlude)", "エンディング (Ending)" };

    // 各イベント要素の折りたたみや行追加用
    private SerializedProperty sharedEmoteSpritesProp;
    private SerializedProperty introEventsProp;
    private SerializedProperty interludeEventsProp;
    private SerializedProperty endingEventsProp;

    private void OnEnable()
    {
        sharedEmoteSpritesProp = serializedObject.FindProperty("sharedEmoteSprites");
        introEventsProp = serializedObject.FindProperty("introDialogueEvents");
        interludeEventsProp = serializedObject.FindProperty("interludeDialogueEvents");
        endingEventsProp = serializedObject.FindProperty("endingDialogueEvents");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeaderBox();

        // 1. 基本UI・キャラ・名前枠・背景
        showBasicUI = EditorGUILayout.BeginFoldoutHeaderGroup(showBasicUI, "基本UI・キャラクター・名前ウィンドウ・背景");
        if (showBasicUI)
        {
            EditorGUI.indentLevel++;
            DrawProperty("dialogueUI");
            DrawProperty("backgroundImage");
            DrawProperty("dialogueText");
            DrawProperty("NameText");
            DrawProperty("nextArrow");
            DrawProperty("LCharacterImage");
            DrawProperty("LChNameText");
            DrawProperty("RCharacterImage");
            DrawProperty("RChNameText");
            DrawProperty("nameWindowBackground");
            DrawProperty("leftCharNameWindowSprite");
            DrawProperty("rightCharNameWindowSprite");
            DrawProperty("inactiveColor");
            DrawProperty("activeColor");
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        EditorGUILayout.Space(4);

        // 2. ポップアップ・エモート演出UI
        showEffectUI = EditorGUILayout.BeginFoldoutHeaderGroup(showEffectUI, "演出UI（アイテムポップアップ・エモート）");
        if (showEffectUI)
        {
            EditorGUI.indentLevel++;
            DrawProperty("itemPopupPanel");
            DrawProperty("itemPopupImage");
            DrawProperty("leftEmoteImage");
            DrawProperty("rightEmoteImage");

            if (sharedEmoteSpritesProp != null)
            {
                EditorGUILayout.Space(4);
                sharedEmoteSpritesProp.isExpanded = EditorGUILayout.Foldout(
                    sharedEmoteSpritesProp.isExpanded,
                    $"共有エモート一覧 (要素数: {sharedEmoteSpritesProp.arraySize})",
                    true,
                    EditorStyles.foldout);

                if (sharedEmoteSpritesProp.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    int nextSize = EditorGUILayout.DelayedIntField("Size", sharedEmoteSpritesProp.arraySize);
                    if (nextSize >= 0 && nextSize != sharedEmoteSpritesProp.arraySize)
                    {
                        sharedEmoteSpritesProp.arraySize = nextSize;
                    }

                    for (int i = 0; i < sharedEmoteSpritesProp.arraySize; i++)
                    {
                        SerializedProperty elementProp = sharedEmoteSpritesProp.GetArrayElementAtIndex(i);
                        EditorGUILayout.PropertyField(elementProp, new GUIContent($"Element {i}"));
                    }
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        EditorGUILayout.Space(4);

        // 3. オート・スキップ・バックログ
        showFlowUI = EditorGUILayout.BeginFoldoutHeaderGroup(showFlowUI, "進行機能（オート・スキップ・バックログ）");
        if (showFlowUI)
        {
            EditorGUI.indentLevel++;
            DrawProperty("autoPlayDelay");
            DrawProperty("autoToggle"); // ★ 追加
            DrawProperty("skipToggle"); // ★ 追加
            DrawProperty("toggleGroup");
            DrawProperty("logPanel");
            DrawProperty("logContentContainer");
            DrawProperty("logItemPrefab");
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        EditorGUILayout.Space(8);

        // 4. 会話データ（タブ切り替え）
        showDialogueData = EditorGUILayout.BeginFoldoutHeaderGroup(showDialogueData, "会話データ編集");
        if (showDialogueData)
        {
            selectedTab = GUILayout.Toolbar(selectedTab, tabLabels);
            EditorGUILayout.Space(6);

            SerializedProperty targetArrayProp = selectedTab switch
            {
                1 => interludeEventsProp,
                2 => endingEventsProp,
                _ => introEventsProp
            };

            DrawDialogueEventList(targetArrayProp, tabLabels[selectedTab]);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawHeaderBox()
    {
        EditorGUILayout.HelpBox(
            "会話シーンのインスペクター整理用エディタです。\n" +
            "「会話データ編集」では導入・幕間・エンディングをタブで切り替え、1セリフごとにまとめて編集できます。",
            MessageType.Info);
    }

    private void DrawProperty(string propertyName)
    {
        SerializedProperty prop = serializedObject.FindProperty(propertyName);
        if (prop != null)
        {
            EditorGUILayout.PropertyField(prop);
        }
    }

    private void DrawDialogueEventList(SerializedProperty eventsProp, string label)
    {
        if (eventsProp == null) return;

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"{label} イベント数: {eventsProp.arraySize}", EditorStyles.boldLabel);
        if (GUILayout.Button("+ イベント追加", GUILayout.Width(110)))
        {
            eventsProp.arraySize++;
            InitializeNewEvent(eventsProp.GetArrayElementAtIndex(eventsProp.arraySize - 1));
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        for (int eIdx = 0; eIdx < eventsProp.arraySize; eIdx++)
        {
            SerializedProperty evProp = eventsProp.GetArrayElementAtIndex(eIdx);

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            evProp.isExpanded = EditorGUILayout.Foldout(evProp.isExpanded, $"イベント #{eIdx + 1}", true, EditorStyles.foldout);

            if (GUILayout.Button("削除", GUILayout.Width(50)))
            {
                eventsProp.DeleteArrayElementAtIndex(eIdx);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            EditorGUILayout.EndHorizontal();

            if (evProp.isExpanded)
            {
                DrawSingleDialogueEvent(evProp);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);
        }
    }

    private void InitializeNewEvent(SerializedProperty evProp)
    {
        ResizeAllEventArrays(evProp, 1);

        SerializedProperty emoteIndices = evProp.FindPropertyRelative("emoteIndices");
        if (emoteIndices != null && emoteIndices.arraySize > 0)
        {
            emoteIndices.GetArrayElementAtIndex(0).intValue = -1;
        }
    }

    private void DrawSingleDialogueEvent(SerializedProperty evProp)
    {
        SerializedProperty eventBgProp = evProp.FindPropertyRelative("eventBackground");
        SerializedProperty bgSpritesProp = evProp.FindPropertyRelative("backgroundSprites");
        SerializedProperty sentencesProp = evProp.FindPropertyRelative("sentences");
        SerializedProperty charSpritesProp = evProp.FindPropertyRelative("characterSprites");
        SerializedProperty isLeftProp = evProp.FindPropertyRelative("isLCharacter");
        SerializedProperty popupItemsProp = evProp.FindPropertyRelative("popupItemSprites");
        SerializedProperty showEmoteProp = evProp.FindPropertyRelative("showEmote");
        SerializedProperty emoteLeftProp = evProp.FindPropertyRelative("emoteOnLeftChar");
        SerializedProperty emoteIndicesProp = evProp.FindPropertyRelative("emoteIndices");

        if (sentencesProp == null) return;

        // イベント共通の背景設定
        if (eventBgProp != null)
        {
            EditorGUILayout.PropertyField(eventBgProp, new GUIContent("イベント共通背景（任意）"));
        }

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"セリフ数: {sentencesProp.arraySize}", EditorStyles.miniBoldLabel);
        if (GUILayout.Button("+ セリフ行を追加", GUILayout.Width(120)))
        {
            int newIndex = sentencesProp.arraySize;
            ResizeAllEventArrays(evProp, newIndex + 1);

            SerializedProperty newEmoteIndex = emoteIndicesProp.GetArrayElementAtIndex(newIndex);
            if (newEmoteIndex != null) newEmoteIndex.intValue = -1;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        for (int i = 0; i < sentencesProp.arraySize; i++)
        {
            EditorGUILayout.BeginVertical("helpbox");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"行 {i + 1}", EditorStyles.boldLabel);

            if (GUILayout.Button("行削除", GUILayout.Width(55)))
            {
                RemoveSentenceAt(evProp, i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            EditorGUILayout.EndHorizontal();

            // セリフ本文
            SerializedProperty sentenceItem = sentencesProp.GetArrayElementAtIndex(i);
            EditorGUILayout.LabelField("セリフ");
            sentenceItem.stringValue = EditorGUILayout.TextArea(sentenceItem.stringValue, GUILayout.MinHeight(42));

            // 話者左右 & キャラ画像
            SerializedProperty isLeftItem = GetSafeElement(isLeftProp, i);
            SerializedProperty charSpriteItem = GetSafeElement(charSpritesProp, i);

            EditorGUILayout.BeginHorizontal();
            if (isLeftItem != null)
            {
                isLeftItem.boolValue = EditorGUILayout.ToggleLeft("左キャラ（true:左 / false:右）", isLeftItem.boolValue, GUILayout.Width(210));
            }
            if (charSpriteItem != null)
            {
                EditorGUILayout.PropertyField(charSpriteItem, GUIContent.none);
            }
            EditorGUILayout.EndHorizontal();

            // 行ごとの背景切り替え（Noneなら前の背景を維持）
            SerializedProperty bgItem = GetSafeElement(bgSpritesProp, i);
            if (bgItem != null)
            {
                EditorGUILayout.PropertyField(bgItem, new GUIContent("背景切替（Noneで維持）"));
            }

            // ポップアップアイテム
            SerializedProperty popupItem = GetSafeElement(popupItemsProp, i);
            if (popupItem != null)
            {
                EditorGUILayout.PropertyField(popupItem, new GUIContent("ポップアップ画像"));
            }

            // エモート設定
            SerializedProperty showEmoteItem = GetSafeElement(showEmoteProp, i);
            SerializedProperty emoteLeftItem = GetSafeElement(emoteLeftProp, i);
            SerializedProperty emoteIndexItem = GetSafeElement(emoteIndicesProp, i);

            if (showEmoteItem != null)
            {
                showEmoteItem.boolValue = EditorGUILayout.ToggleLeft("エモートを表示", showEmoteItem.boolValue);

                if (showEmoteItem.boolValue)
                {
                    EditorGUI.indentLevel++;
                    if (emoteLeftItem != null)
                    {
                        EditorGUILayout.PropertyField(emoteLeftItem, new GUIContent("左キャラに出す"));
                    }
                    if (emoteIndexItem != null)
                    {
                        DrawEmoteSelector(emoteIndexItem);
                    }
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(3);
        }
    }

    private void DrawEmoteSelector(SerializedProperty emoteIndexProp)
    {
        int masterCount = sharedEmoteSpritesProp != null ? sharedEmoteSpritesProp.arraySize : 0;
        if (masterCount <= 0)
        {
            EditorGUILayout.PropertyField(emoteIndexProp, new GUIContent("エモート番号"));
            return;
        }

        string[] options = new string[masterCount + 1];
        options[0] = "-1 (非表示)";
        for (int i = 0; i < masterCount; i++)
        {
            Sprite sp = sharedEmoteSpritesProp.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
            string spriteName = sp != null ? sp.name : "(None)";
            options[i + 1] = $"{i}: {spriteName}";
        }

        int currentIndex = emoteIndexProp.intValue;
        int popupIndex = (currentIndex >= 0 && currentIndex < masterCount) ? currentIndex + 1 : 0;

        int nextPopupIndex = EditorGUILayout.Popup("エモート種類", popupIndex, options);
        emoteIndexProp.intValue = (nextPopupIndex == 0) ? -1 : (nextPopupIndex - 1);
    }

    private void ResizeAllEventArrays(SerializedProperty evProp, int newSize)
    {
        SetArraySize(evProp, "sentences", newSize);
        SetArraySize(evProp, "characterSprites", newSize);
        SetArraySize(evProp, "isLCharacter", newSize);
        SetArraySize(evProp, "backgroundSprites", newSize);
        SetArraySize(evProp, "popupItemSprites", newSize);
        SetArraySize(evProp, "showEmote", newSize);
        SetArraySize(evProp, "emoteOnLeftChar", newSize);
        SetArraySize(evProp, "emoteIndices", newSize);
    }

    private void SetArraySize(SerializedProperty evProp, string relativeName, int size)
    {
        SerializedProperty prop = evProp.FindPropertyRelative(relativeName);
        if (prop != null)
        {
            prop.arraySize = size;
        }
    }

    private void RemoveSentenceAt(SerializedProperty evProp, int index)
    {
        RemoveElementAt(evProp, "sentences", index);
        RemoveElementAt(evProp, "characterSprites", index);
        RemoveElementAt(evProp, "isLCharacter", index);
        RemoveElementAt(evProp, "backgroundSprites", index);
        RemoveElementAt(evProp, "popupItemSprites", index);
        RemoveElementAt(evProp, "showEmote", index);
        RemoveElementAt(evProp, "emoteOnLeftChar", index);
        RemoveElementAt(evProp, "emoteIndices", index);
    }

    private void RemoveElementAt(SerializedProperty evProp, string relativeName, int index)
    {
        SerializedProperty prop = evProp.FindPropertyRelative(relativeName);
        if (prop != null && index >= 0 && index < prop.arraySize)
        {
            prop.DeleteArrayElementAtIndex(index);
        }
    }

    private SerializedProperty GetSafeElement(SerializedProperty arrayProp, int index)
    {
        if (arrayProp == null || index < 0 || index >= arrayProp.arraySize) return null;
        return arrayProp.GetArrayElementAtIndex(index);
    }
}