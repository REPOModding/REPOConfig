using System;
using System.Globalization;
using BepInEx.Configuration;
using MenuLib;
using TMPro;
using UnityEngine;

namespace REPOConfig.Strategies;

internal abstract class ConfigEntryStrategy<T> : IConfigEntryStrategy
{
    public Type TargetType { get; } = typeof(T);
    protected ConfigEntryStore ConfigEntryStore { get; }

    protected ConfigEntryStrategy(ConfigEntryStore configEntryStore)
    {
        ConfigEntryStore = configEntryStore;
    }
        
    public RectTransform Execute(Transform scrollView, string modName, ConfigEntryBase entry)
    {
        return Execute(scrollView, modName, (ConfigEntry<T>)entry);
    }
        
    protected abstract RectTransform Execute(Transform scrollView, string modName, ConfigEntry<T> entry);

    protected delegate bool TryParseValue(string text, out T value);

    protected RectTransform HandleInputEntry(Transform scrollView, string modName, ConfigEntry<T> entry, TryParseValue tryParse)
    {
        var repoInputField = MenuAPI.CreateREPOInputField(modName, text =>
        {
            if (!tryParse(text, out var value) || entry.Description.AcceptableValues?.IsValid(value) == false)
            {
                ConfigEntryStore.ChangedEntryValues.Remove(entry);
                return;
            }

            if (ConfigEntryStore.OriginalEntryValues.TryGetValue(entry, out var originalValue) && Equals(value, originalValue))
            {
                ConfigEntryStore.ChangedEntryValues.Remove(entry);
                return;
            }

            ConfigEntryStore.ChangedEntryValues[entry] = value;
        }, scrollView, Vector2.zero, false, Convert.ToString(entry.DefaultValue, CultureInfo.CurrentCulture), Convert.ToString(entry.Value, CultureInfo.CurrentCulture));
        repoInputField.labelTMP.fontStyle = repoInputField.inputStringSystem.inputTMP.fontStyle = FontStyles.Normal;

        return repoInputField.rectTransform;
    }
}
    
internal interface IConfigEntryStrategy
{
    Type TargetType { get; }

    RectTransform Execute(Transform scrollView, string modName, ConfigEntryBase entry);
}