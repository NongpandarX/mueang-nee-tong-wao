using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class DialectText
{
    public string central, isan, north, south;

    public string Get(int dialect)
    {
        string value = dialect switch { 0 => isan, 1 => north, 2 => south, _ => central };
        return string.IsNullOrWhiteSpace(value) ? central : value;
    }
}

[Serializable]
public sealed class VillageWord
{
    public string id;
    public DialectText term, example;
    public string meaning;
}

[Serializable]
public sealed class VillageChoice
{
    public DialectText label;
    public string next, unlock, action;
    public int buyQuantity;
}

[Serializable]
public sealed class VillageLine
{
    public string id;
    public DialectText text;
    public VillageChoice[] choices;
}

[Serializable]
public sealed class VillageLanguage
{
    public static readonly string[] Dialects = { "อีสาน", "เหนือ", "ใต้", "ไทยกลาง" };
    public VillageWord[] words = Array.Empty<VillageWord>();
    public VillageLine[] lines = Array.Empty<VillageLine>();

    private const string DialectKey = "Village.Dialect";
    public int Dialect => Mathf.Clamp(PlayerPrefs.GetInt(DialectKey), 0, Dialects.Length - 1);
    public string Name => Dialects[Dialect];

    public static VillageLanguage Load()
    {
        var asset = Resources.Load<TextAsset>("VillageLanguage");
        var language = asset != null ? JsonUtility.FromJson<VillageLanguage>(asset.text) : new VillageLanguage();
        var chapter = Resources.Load<TextAsset>("FirstMeal");
        if (chapter != null)
        {
            var additions = JsonUtility.FromJson<VillageLanguage>(chapter.text);
            var allWords = new List<VillageWord>(language.words);
            allWords.AddRange(additions.words);
            language.words = allWords.ToArray();
            var allLines = new List<VillageLine>(language.lines);
            allLines.AddRange(additions.lines);
            language.lines = allLines.ToArray();
        }
        return language;
    }

    public void NextDialect()
    {
        PlayerPrefs.SetInt(DialectKey, (Dialect + 1) % Dialects.Length);
        PlayerPrefs.Save();
    }

    public VillageLine FindLine(string id) => Array.Find(lines, line => line.id == id);
    public string Text(string id) => FindLine(id)?.text?.Get(Dialect);

    private string WordKey(string id) => "Village.Word." + Dialect + "." + id;
    public bool IsUnlocked(string id) => PlayerPrefs.GetInt(WordKey(id)) == 1;

    public VillageWord Unlock(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || IsUnlocked(id)) return null;
        var word = Array.Find(words, entry => entry.id == id);
        if (word == null) return null;
        PlayerPrefs.SetInt(WordKey(id), 1);
        PlayerPrefs.Save();
        return word;
    }
}
