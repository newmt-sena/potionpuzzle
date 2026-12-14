using System;
using System.Collections.Generic;
using UnityEngine;

public static class RecipeDataStore
{
    private const string ClearedAllKey = "RecipeDataStore_HasClearedAllRecipes";
    private const string ProgressSaveKey = "RecipeDataStore_ProgressJson_v1";

    [Serializable]
    public class SavedRecipeData
    {
        public bool isConfirmed;
        public string inputEffect;
        public string inputA;
        public string inputB;
        public string inputColor;
        public string inputScent;
    }

    [Serializable]
    private class PageEntry
    {
        public int index;
        public SavedRecipeData data;
    }

    // ★ 実験ログの1件分データ
    [Serializable]
    public class MixingLog
    {
        public string ingredientA;
        public string ingredientB;
        public MixingResultDatabase.Temperature temp;
        public string resultColor;
        public string scentComment;
        public string tasteComment;
    }

    [Serializable]
    private class SavePayload
    {
        public List<PageEntry> pages = new List<PageEntry>();
        public List<MixingLog> logs = new List<MixingLog>();
    }

    public static Dictionary<int, SavedRecipeData> SavedPages = new Dictionary<int, SavedRecipeData>();
    public static List<MixingLog> MixingLogs = new List<MixingLog>();

    static RecipeDataStore()
    {
        LoadProgress();
    }

    /// <summary>
    /// 一度でも全レシピをクリアしたか（永続化）
    /// </summary>
    public static bool HasClearedAllRecipes
    {
        get => PlayerPrefs.GetInt(ClearedAllKey, 0) == 1;
        private set
        {
            PlayerPrefs.SetInt(ClearedAllKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// 全クリア状態を更新・保存する
    /// </summary>
    public static void SetClearedAllRecipes(bool cleared = true)
    {
        HasClearedAllRecipes = cleared;
    }

    /// <summary>
    /// ページの入力・確定データを保存（未確定でも呼び出す）
    /// </summary>
    public static void SavePageData(int index, bool isConfirmed, string effect, string ingA, string ingB, string color, string scent)
    {
        SavedPages[index] = new SavedRecipeData
        {
            isConfirmed = isConfirmed,
            inputEffect = effect,
            inputA = ingA,
            inputB = ingB,
            inputColor = color,
            inputScent = scent
        };
        SaveProgress();
    }

    public static SavedRecipeData GetPageData(int index)
    {
        return SavedPages.TryGetValue(index, out var data) ? data : null;
    }

    public static void Clear()
    {
        SavedPages.Clear();
        SaveProgress();
    }
    

    public static void AddLog(MixingLog log)
    {
        // リストの先頭（または末尾）に追加
        MixingLogs.Add(log);

        // ★ 5件を超えたら、一番古いログ（最初に入ったもの）を削除する
        if (MixingLogs.Count > 5)
        {
            MixingLogs.RemoveAt(0); // 0番目（最古）を削除
        }

        SaveProgress();
    }

    /// <summary>
    /// すべてのレシピ進捗・調合ログを初期化する（全クリア実績は保持）
    /// </summary>
    public static void ResetAll()
    {
        SavedPages.Clear();
        MixingLogs.Clear();

        if (PlayerPrefs.HasKey(ProgressSaveKey))
        {
            PlayerPrefs.DeleteKey(ProgressSaveKey);
        }
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 保存済みの進捗データ（または調合ログ）があるか判定する
    /// </summary>
    public static bool HasSavedProgress()
    {
        return SavedPages.Count > 0 || MixingLogs.Count > 0;
    }

    public static void SaveProgress()
    {
        var payload = new SavePayload();

        foreach (var pair in SavedPages)
        {
            if (pair.Value != null)
            {
                payload.pages.Add(new PageEntry
                {
                    index = pair.Key,
                    data = pair.Value
                });
            }
        }

        if (MixingLogs != null)
        {
            payload.logs.AddRange(MixingLogs);
        }

        string json = JsonUtility.ToJson(payload);
        PlayerPrefs.SetString(ProgressSaveKey, json);
        PlayerPrefs.Save();
    }

    public static void LoadProgress()
    {
        SavedPages.Clear();
        MixingLogs.Clear();

        if (!PlayerPrefs.HasKey(ProgressSaveKey)) return;

        string json = PlayerPrefs.GetString(ProgressSaveKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        var payload = JsonUtility.FromJson<SavePayload>(json);
        if (payload == null) return;

        if (payload.pages != null)
        {
            foreach (var entry in payload.pages)
            {
                if (entry != null && entry.data != null)
                {
                    SavedPages[entry.index] = entry.data;
                }
            }
        }

        if (payload.logs != null)
        {
            MixingLogs.AddRange(payload.logs);
            while (MixingLogs.Count > 5)
            {
                MixingLogs.RemoveAt(0);
            }
        }
    }



    public static void ClearLogs()
    {
        MixingLogs.Clear();
        SaveProgress();
    }


}