using System;
using System.Globalization;
using BepInEx.Configuration;
using MenuLib;
using REPOConfig.Extensions;
using TMPro;
using UnityEngine;

namespace REPOConfig.Strategies;

internal class IntConfigEntryStrategy : ConfigEntryStrategy<int>
{
    internal IntConfigEntryStrategy(ConfigEntryStore configEntryStore) : base(configEntryStore)
    {
    }

    protected override RectTransform Execute(Transform scrollView, string modName, ConfigEntry<int> entry)
    {
        if (entry.HasTag(ConfigEntryBaseExtensions.INPUT_TAG))
            return HandleInputEntry(scrollView, modName, entry, TryParseInt);

        int min;
        int max;

        if (entry.Description.AcceptableValues is AcceptableValueRange<int> acceptableValueRange)
        {
            min = acceptableValueRange.MinValue;
            max = acceptableValueRange.MaxValue;
        }
        else
        {
            var absoluteDefaultValue = Math.Abs(entry.Value);

            min = absoluteDefaultValue switch
            {
                0 => -(max = 100),
                <= 100 => -(max = absoluteDefaultValue * 3),
                _ => -(max = absoluteDefaultValue * 2)
            };
        }

        var repoSlider = MenuAPI.CreateREPOSlider(modName, string.Empty, i => //description
        {
            if (ConfigEntryStore.OriginalEntryValues.TryGetValue(entry, out var originalValue) && i == (int)originalValue)
            {
                ConfigEntryStore.ChangedEntryValues.Remove(entry);
                return;
            }

            ConfigEntryStore.ChangedEntryValues[entry] = i;
        }, scrollView, defaultValue: entry.Value, min: min, max: max);
        repoSlider.descriptionTMP.fontStyle = repoSlider.labelTMP.fontStyle = FontStyles.Normal;

        if (entry.TryGetTagValue(ConfigEntryBaseExtensions.STEP_TAG, out var stepValue) && int.TryParse(stepValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var step) && step > 0)
            repoSlider.precisionDecimal = step;

        /*if (description.Length <= 43)
            return repoSlider.rectTransform;*/

        /*repoSlider.descriptionTMP.maxVisibleCharacters = repoSlider.repoTextScroller.maxCharacters = 43;
        repoSlider.repoTextScroller.scrollingSpeedInSecondsPerCharacter = Entry.descriptionScrollSpeed.Value;

        repoSlider.repoTextScroller.endWaitTime = repoSlider.repoTextScroller.initialWaitTime = 5f;
        repoSlider.repoTextScroller.startWaitTime = 3f;

        repoSlider.descriptionTMP.alignment = TextAlignmentOptions.Left;
        modPage.StartCoroutine(repoSlider.repoTextScroller.Animate());*/

        return repoSlider.rectTransform;
    }

    private static bool TryParseInt(string text, out int value)
    {
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}