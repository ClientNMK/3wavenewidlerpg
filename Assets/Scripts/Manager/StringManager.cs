using System;
using System.Collections.Generic;
using UnityEngine;

// 키 → 현재 언어 문자열. 데이터가 없으면 키를 그대로 반환
public class StringManager : Singleton<StringManager>
{
    const string LanguagePrefsKey = "LanguageType";

    List<UILocalizeText> localizeTextList = new();
    public Action OnChangeLanguage = null;

    SystemLanguage? languageType = null;
    public SystemLanguage GetLanguageType() => languageType ??= (SystemLanguage)PlayerPrefs.GetInt(LanguagePrefsKey, (int)Application.systemLanguage);

    public string GetStringText(string _key, params object[] _values)
    {
        if (string.IsNullOrEmpty(_key))
            return _key;

        StringData data = DataManager.Instance.StringData.GetData(_key);
        if (data == null)
            return _key;

        string text = GetLanguageType() switch
        {
            SystemLanguage.Korean => data.Kr,
            SystemLanguage.Japanese => data.Jp,
            SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => data.Cn,
            _ => data.En,
        };
        if (string.IsNullOrEmpty(text))
            return _key;

        return _values.Length > 0 ? string.Format(text, _values) : text;
    }

    public void ChangeLanguage(SystemLanguage _language)
    {
        languageType = _language;
        PlayerPrefs.SetInt(LanguagePrefsKey, (int)_language);
        PlayerPrefs.Save();

        foreach (UILocalizeText localizeText in localizeTextList)
            localizeText.Refresh();
        OnChangeLanguage?.Invoke();
    }

    public void AddUILocalizeText(UILocalizeText _localizeText)
    {
        localizeTextList.Add(_localizeText);
    }
    public void ReleaseLocalizeText(UILocalizeText _localizeText)
    {
        localizeTextList.Remove(_localizeText);
    }
}
