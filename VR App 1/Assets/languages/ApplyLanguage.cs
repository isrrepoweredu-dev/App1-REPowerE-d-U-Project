using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ApplyLanguage : MonoBehaviour
{
    public enum Language
    {
        PT,
        ES,
        DE,
        SLK,
        ENG
    }

    [Serializable]
    public class LocalizedTextEntry
    {
        [Header("Drag the text GameObject here")]
        public GameObject targetObject;

        [Tooltip("Enable this if the text component is inside a child object")]
        public bool searchInChildren = false;

        [Header("Texts for each language")]
        [TextArea(2, 5)] public string pt;
        [TextArea(2, 5)] public string es;
        [TextArea(2, 5)] public string de;
        [TextArea(2, 5)] public string slk;
        [TextArea(2, 5)] public string eng;

        public string GetText(Language language)
        {
            switch (language)
            {
                case Language.PT: return pt;
                case Language.ES: return es;
                case Language.DE: return de;
                case Language.SLK: return slk;
                case Language.ENG: return eng;
                default: return eng;
            }
        }

        public void Apply(Language language)
        {
            if (targetObject == null)
                return;

            string value = GetText(language);

            TMP_Text tmpText = searchInChildren
                ? targetObject.GetComponentInChildren<TMP_Text>(true)
                : targetObject.GetComponent<TMP_Text>();

            if (tmpText != null)
            {
                tmpText.text = value;
                return;
            }

            Text legacyText = searchInChildren
                ? targetObject.GetComponentInChildren<Text>(true)
                : targetObject.GetComponent<Text>();

            if (legacyText != null)
            {
                legacyText.text = value;
                return;
            }

            Debug.LogWarning("No TMP_Text or legacy Text component found on: " + targetObject.name);
        }
    }

    [Header("Optional: assign your 5 buttons here")]
    [SerializeField] private Button ptButton;
    [SerializeField] private Button esButton;
    [SerializeField] private Button deButton;
    [SerializeField] private Button slkButton;
    [SerializeField] private Button engButton;

    [Header("Starting language")]
    [SerializeField] private Language currentLanguage = Language.ENG;

    [Header("All texts to localize")]
    [SerializeField] private List<LocalizedTextEntry> localizedTexts = new List<LocalizedTextEntry>();

    [Header("Optional")]
    [SerializeField] private bool saveLanguagePreference = true;

    private const string LanguagePrefKey = "SelectedLanguage";

    private void Awake()
    {
        if (saveLanguagePreference && PlayerPrefs.HasKey(LanguagePrefKey))
        {
            string savedLanguage = PlayerPrefs.GetString(LanguagePrefKey);

            if (Enum.TryParse(savedLanguage, out Language parsedLanguage))
            {
                currentLanguage = parsedLanguage;
            }
        }

        HookupButtons();
        UpdateLanguageTexts();
    }

    private void HookupButtons()
    {
        if (ptButton != null)
        {
            ptButton.onClick.RemoveListener(SetPT);
            ptButton.onClick.AddListener(SetPT);
        }

        if (esButton != null)
        {
            esButton.onClick.RemoveListener(SetES);
            esButton.onClick.AddListener(SetES);
        }

        if (deButton != null)
        {
            deButton.onClick.RemoveListener(SetDE);
            deButton.onClick.AddListener(SetDE);
        }

        if (slkButton != null)
        {
            slkButton.onClick.RemoveListener(SetSLK);
            slkButton.onClick.AddListener(SetSLK);
        }

        if (engButton != null)
        {
            engButton.onClick.RemoveListener(SetENG);
            engButton.onClick.AddListener(SetENG);
        }
    }

    public void SetLanguage(Language newLanguage)
    {
        currentLanguage = newLanguage;

        if (saveLanguagePreference)
        {
            PlayerPrefs.SetString(LanguagePrefKey, currentLanguage.ToString());
            PlayerPrefs.Save();
        }

        UpdateLanguageTexts();
    }

    public void UpdateLanguageTexts()
    {
        for (int i = 0; i < localizedTexts.Count; i++)
        {
            if (localizedTexts[i] == null)
                continue;

            localizedTexts[i].Apply(currentLanguage);
        }
    }

    public void SetPT() => SetLanguage(Language.PT);
    public void SetES() => SetLanguage(Language.ES);
    public void SetDE() => SetLanguage(Language.DE);
    public void SetSLK() => SetLanguage(Language.SLK);
    public void SetENG() => SetLanguage(Language.ENG);
}

