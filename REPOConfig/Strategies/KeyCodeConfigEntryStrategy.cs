using BepInEx.Configuration;
using MenuLib;
using TMPro;
using UnityEngine;

namespace REPOConfig.Strategies;

internal class KeyCodeConfigEntryStrategy : ConfigEntryStrategy<KeyCode>
{
    internal KeyCodeConfigEntryStrategy(ConfigEntryStore configEntryStore) : base(configEntryStore)
    {
    }

    protected override RectTransform Execute(Transform scrollView, string modName, ConfigEntry<KeyCode> entry)
    {
        var repoKeybind = MenuAPI.CreateREPOKeybind(modName, keyCode =>
        {
            if (ConfigEntryStore.OriginalEntryValues.TryGetValue(entry, out var originalValue) && keyCode == (KeyCode) originalValue)
            {
                ConfigEntryStore.ChangedEntryValues.Remove(entry);
                return;
            }

            ConfigEntryStore.ChangedEntryValues[entry] = keyCode;
        }, scrollView, defaultValue: entry.Value);
        repoKeybind.labelTMP.fontStyle = FontStyles.Normal;

        return repoKeybind.rectTransform;
    }
}