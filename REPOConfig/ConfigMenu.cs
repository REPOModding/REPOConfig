using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using MenuLib;
using MenuLib.MonoBehaviors;
using REPOConfig.Extensions;
using REPOConfig.Strategies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace REPOConfig;

internal sealed class ConfigMenu
{
    private static readonly ConfigEntryStore configEntryStore = new();
    
    private static readonly IDictionary<Type, IConfigEntryStrategy> configEntryStrategies = CreateStrategiesDictionary();

    internal static REPOButton lastClickedModButton;

    private static readonly List<REPOButton> currentModButtons = []; 
    
    private static bool hasPopupMenuOpened;

    private const float MAX_BUTTON_WIDTH = 250f;

    private static Dictionary<Type, IConfigEntryStrategy> CreateStrategiesDictionary()
    {
        List<IConfigEntryStrategy> strategies =
        [
            new StringConfigEntryStrategy(configEntryStore),
            new BooleanConfigEntryStrategy(configEntryStore),
            new IntConfigEntryStrategy(configEntryStore),
            new FloatConfigEntryStrategy(configEntryStore),
            new KeyCodeConfigEntryStrategy(configEntryStore)
        ];
        
        return strategies.ToDictionary(s => s.TargetType, s => s);
    }

    internal static void Initialize()
    {
        //Main Menu Button is created in 'Entry.MenuPageMain_StartHook'
        
        MenuAPI.AddElementToLobbyMenu(parent => {
            var repoButton = MenuAPI.CreateREPOButton("Mods", CreateModMenu, parent, new Vector2(152f, 60f));
            repoButton.labelTMP.fontSize = 28;
        });
        MenuAPI.AddElementToEscapeMenu(parent => MenuAPI.CreateREPOButton("Mods", CreateModMenu, parent, new Vector2(126f, 65f)));
    }
    
    internal static void CreateModMenu()
    {
        configEntryStore.ChangedEntryValues.Clear();
        
        lastClickedModButton = null;
        
        var repoPopupPage = MenuAPI.CreateREPOPopupPage("Mods", REPOPopupPage.PresetSide.Left, false, true);
        repoPopupPage.scrollView.scrollSpeed = 3f;
        repoPopupPage.maskPadding = repoPopupPage.maskPadding with { top = 35 }; 
        repoPopupPage.onEscapePressed += () => {
            if (hasPopupMenuOpened)
                return false;

            if (configEntryStore.ChangedEntryValues.Count == 0)
                return true;
            
            MenuAPI.OpenPopup("Unsaved Changes", Color.red, "You have unsaved changes, are you sure you want to exit?", () => {
                repoPopupPage.ClosePage(true);
                configEntryStore.ChangedEntryValues.Clear();
                hasPopupMenuOpened = false;
            }, () => hasPopupMenuOpened = false);

            hasPopupMenuOpened = true;
            return false;
        };

        repoPopupPage.AddElement(parent =>
        {
            var searchField = MenuAPI.CreateREPOInputField("Mod Search", s =>
            {
                var searchTerm = string.IsNullOrEmpty(s) ? null : s.ToLower().Trim();
                
                foreach (var modButton in currentModButtons)
                    modButton.repoScrollViewElement.visibility = searchTerm == null || modButton.labelTMP.text.ToLower().Contains(searchTerm);
                
                repoPopupPage.scrollView.SetScrollPosition(0);
                
            }, parent, new Vector2(83f, 272f));
            
            searchField.transform.localScale = Vector3.one * .95f;
        });

        CreateModList(repoPopupPage);
        
        repoPopupPage.AddElement(parent => MenuAPI.CreateREPOButton("Back", () => {
            if (configEntryStore.ChangedEntryValues.Count == 0 || hasPopupMenuOpened)
            {
                repoPopupPage.ClosePage(true);
                return;
            }
            
            MenuAPI.OpenPopup("Unsaved Changes", Color.red, "You have unsaved changes, are you sure you want to exit?",
                () =>
                {
                    repoPopupPage.ClosePage(true);
                    configEntryStore.ChangedEntryValues.Clear();
                    hasPopupMenuOpened = false;
                }, () => hasPopupMenuOpened = false);
            
            hasPopupMenuOpened = true;
        }, parent, new Vector2(66f, 18f)));

        repoPopupPage.OpenPage(false);
    }

    private static void CreateModList(REPOPopupPage mainModPage)
    {
        currentModButtons.Clear();
        foreach (var pluginInfo in Chainloader.PluginInfos.Values.OrderBy(p => p.Metadata.Name)) {
            List<ConfigEntryBase> configEntryBases = new(pluginInfo.Instance.Config.Count);
            foreach (var (_, configEntryBase) in pluginInfo.Instance.Config) {
                if (configEntryBase.HasTag(ConfigEntryBaseExtensions.HIDE_TAG) || configEntryBase.HasTag(ConfigEntryBaseExtensions.LEGACY_HIDE_TAG))
                    continue;

                configEntryBases.Add(configEntryBase);
            }

            if (!Entry.showModsWithoutConfigs.Value && configEntryBases.Count == 0) continue;

            string modName = FixNaming(pluginInfo.Metadata.Name);
            mainModPage.AddElementToScrollView(parent => MakeModListButton(modName, parent, pluginInfo.Metadata.GUID, configEntryBases));
        }
    }

    private static RectTransform MakeModListButton(string modName, Transform parent, string guid, List<ConfigEntryBase> configEntryBases) {
        var modButton = MenuAPI.CreateREPOButton(modName, null, parent);
        modButton.labelTMP.fontStyle = FontStyles.Normal;

        if (Entry.showModIcons.Value) {
            float modButtonHeight = modButton.rectTransform.sizeDelta.y; // approx 56 px
            modButton.labelTMP.margin = modButton.labelTMP.margin with { x = modButtonHeight + 6f }; // spacing for icon

            if (TryGetModIcon(guid, out Sprite sprite)) {
                GameObject icon = new("ModIcon");
                icon.transform.parent = modButton.transform;
                icon.transform.SetAsFirstSibling();

                var image = icon.AddComponent<Image>();
                image.sprite = sprite;

                var rectTransform = icon.GetComponent<RectTransform>();
                rectTransform.anchorMax = new Vector2(0, 0.5f);
                rectTransform.anchorMin = new Vector2(0, 0.5f);
                rectTransform.pivot = new Vector2(0, 0.5f);
                rectTransform.anchoredPosition = new Vector2(0, 0);
                rectTransform.sizeDelta = new(modButtonHeight, modButtonHeight - 2);
            }
        }

        var labelSize = modButton.GetLabelSize();

        if (labelSize.x > MAX_BUTTON_WIDTH) {
            modButton.overrideButtonSize = labelSize with { x = MAX_BUTTON_WIDTH };

            var repoTextScroller = modButton.labelTMP.gameObject.AddComponent<REPOTextScroller>();
            repoTextScroller.maxWidth = MAX_BUTTON_WIDTH - modButton.labelTMP.margin.x - modButton.labelTMP.margin.z;
            repoTextScroller.scrollingSpeedInSecondsPerCharacter = Entry.modNameScrollSpeed.Value;
            repoTextScroller.initialWaitTime = 1.25f;
            repoTextScroller.startWaitTime = repoTextScroller.endWaitTime = 1;
            MenuManager.instance.StartCoroutine(repoTextScroller.Animate());
        }

        if (configEntryBases.Count == 0)
            modButton.menuButton.enabled = false;
        else
            modButton.onClick = () => ModButtonClick(modButton, modName, configEntryBases);

        currentModButtons.Add(modButton);
        return modButton.rectTransform;
    }

    private static void ModButtonClick(REPOButton modButton, string modName, List<ConfigEntryBase> configEntryBases) {
        if (lastClickedModButton == modButton)
            return;
                    
        if (configEntryStore.ChangedEntryValues.Count == 0) {
            OpenPage();
            return;
        }
                    
        MenuAPI.OpenPopup("Unsaved Changes", Color.red, "You have unsaved changes, are you sure you want to exit?",
            () =>
            {
                configEntryStore.ChangedEntryValues.Clear();
                OpenPage();
                hasPopupMenuOpened = false;
            }, () => hasPopupMenuOpened = false);
                    
        hasPopupMenuOpened = true;
        return;

        void OpenPage()
        {
            MenuAPI.CloseAllPagesAddedOnTop();
                        
            var modPage = MenuAPI.CreateREPOPopupPage(modName, REPOPopupPage.PresetSide.Right, false, false, spacing: 5f);
            modPage.scrollView.scrollSpeed = 3f;
            modPage.onEscapePressed = () =>  !hasPopupMenuOpened && configEntryStore.ChangedEntryValues.Count == 0;
                        
            modPage.AddElement(mainPageParent => {
                MenuAPI.CreateREPOButton("Save Changes", () =>
                {
                    var cachedEntries = configEntryStore.ChangedEntryValues.ToArray();
                    configEntryStore.ChangedEntryValues.Clear();

                    foreach (var (key, value) in cachedEntries)
                    {
                        key.BoxedValue = value;
                        configEntryStore.OriginalEntryValues[key] = value;
                    }
                                
                }, mainPageParent, new Vector2(370f, 18f));
            });
                        
            modPage.AddElement(mainPageParent => {
                MenuAPI.CreateREPOButton("Revert", () =>
                {
                    if (configEntryStore.ChangedEntryValues.Count == 0)
                        return;
                                
                    configEntryStore.ChangedEntryValues.Clear();
                    OpenPage();
                }, mainPageParent, new Vector2(585f, 18f));
            });
                        
            modPage.AddElementToScrollView(scrollView => {
                var resetButton = MenuAPI.CreateREPOButton("Reset To Default", () => {
                    MenuAPI.OpenPopup($"Reset {modName}'{(modName.ToLower().EndsWith('s') ? string.Empty : "s")} settings?", Color.red, "Are you sure you want to reset all settings back to default?", ResetToDefault);
                                
                    return;

                    void ResetToDefault()
                    {
                        foreach (var configEntryBase in configEntryBases)
                            configEntryBase.BoxedValue = configEntryBase.DefaultValue;

                        configEntryStore.ChangedEntryValues.Clear();
                        OpenPage();
                    }
                }, scrollView);

                resetButton.rectTransform.localPosition = new Vector2((modPage.maskRectTransform.rect.width - resetButton.GetLabelSize().x) * .5f, 0);
                        
                return resetButton.rectTransform;
            });
                    
            modPage.AddElementToScrollView(scrollView => MenuAPI.CreateREPOSpacer(scrollView, size: new Vector2(0, 10)).rectTransform);
                    
            CreateModEntries(modPage, configEntryBases);
                        
            modPage.OpenPage(true);
                        
            lastClickedModButton = modButton;
        }
    }

    private static void CreateModEntries(REPOPopupPage modPage, IEnumerable<ConfigEntryBase> configEntryBases)
    {
        var sectionGroups = configEntryBases.GroupBy(entry => entry.Definition.Section);

        foreach (var group in sectionGroups)
        {
            modPage.AddElementToScrollView(scrollView =>
            {
                var repoLabel = MenuAPI.CreateREPOLabel(FixNaming(group.Key), scrollView);
                repoLabel.labelTMP.fontStyle = FontStyles.Bold;
                return repoLabel.rectTransform;
            });

            Type previousSettingType = null;

            foreach (var entry in group)
            {
                var modName = FixNaming(entry.Definition.Key);
                //var description = Entry.showDescriptions.Value ? entry.Description.Description.Replace("\n", string.Empty) : string.Empty;

                configEntryStore.OriginalEntryValues.Remove(entry);
                configEntryStore.OriginalEntryValues.Add(entry, entry.BoxedValue);

                if (configEntryStrategies.TryGetValue(entry.SettingType, out var strategy))
                {
                    var topPadding = entry.HasTag(ConfigEntryBaseExtensions.TOGGLE_HOLD_TAG) && previousSettingType == typeof(KeyCode) ? 1f - modPage.scrollView.spacing : 0f;

                    modPage.AddElementToScrollView(scrollView => strategy.Execute(scrollView, modName, entry), topPadding);
                    previousSettingType = entry.SettingType;
                    continue;
                }

                if (entry.SettingType.IsSubclassOf(typeof(Enum)))
                {
                    HandleEnumEntry(modPage, modName, entry);
                    previousSettingType = entry.SettingType;
                }
            }
            
            modPage.AddElementToScrollView(scrollView => MenuAPI.CreateREPOSpacer(scrollView, size: new Vector2(0, 20)).rectTransform);   
        }
    }

    private static void HandleEnumEntry(REPOPopupPage modPage, string modName, ConfigEntryBase entry)
    {
        var enumType = entry.SettingType;
        var values = Enum.GetNames(enumType);

        modPage.AddElementToScrollView(scrollView =>
        {
            var repoSlider = MenuAPI.CreateREPOSlider(modName, string.Empty, i => //description
            {
                var enumValue = Enum.Parse(enumType, values[i]);

                if (configEntryStore.OriginalEntryValues.TryGetValue(entry, out var originalValue) &&
                    enumValue == originalValue)
                {
                    configEntryStore.ChangedEntryValues.Remove(entry);
                    return;
                }

                configEntryStore.ChangedEntryValues[entry] = enumValue;
            }, scrollView, values, entry.BoxedValue.ToString());
            repoSlider.descriptionTMP.fontStyle = repoSlider.labelTMP.fontStyle = FontStyles.Normal;

            /*if (description.Length <= 43)
                return repoSlider.rectTransform;

            repoSlider.descriptionTMP.maxVisibleCharacters = repoSlider.repoTextScroller.maxCharacters = 43;
            repoSlider.repoTextScroller.scrollingSpeedInSecondsPerCharacter = Entry.descriptionScrollSpeed.Value;

            repoSlider.repoTextScroller.endWaitTime = repoSlider.repoTextScroller.initialWaitTime = 5f;
            repoSlider.repoTextScroller.startWaitTime = 3f;

            repoSlider.descriptionTMP.alignment = TextAlignmentOptions.Left;
            modPage.StartCoroutine(repoSlider.repoTextScroller.Animate());*/

            return repoSlider.rectTransform;
        });
    }

    /// <summary>list of mod icons, key is the guid of the mod.</summary>
    private static Dictionary<string, /*(byte[] hash,*/ Sprite /*icon)*/> _modIcons = new(10);

    private static bool TryGetModIcon(string guid, out Sprite sprite) => sprite = GetModIcon(guid);
    private static Sprite GetModIcon(string guid) {
        if (_modIcons.TryGetValue(guid, out var icon)) return icon;
        if (!Chainloader.PluginInfos.TryGetValue(guid, out PluginInfo modInfo)) return null;
        
        string dllDirectory = Path.GetDirectoryName(modInfo.Location);
        if (dllDirectory == null) return null; // mod doesnt have a dll somehow


        string iconDirectory = dllDirectory;
        string pluginFolder = Paths.PluginPath;
        string iconPath = "";
        while (iconDirectory != pluginFolder && !File.Exists(iconPath = Path.Join(iconDirectory, "icon.png")))
            iconDirectory = Path.GetDirectoryName(iconDirectory);


        /* // i decided not to do this because it'd make stuff slower since it'd have to read the file every time even if it doesnt load the sprite, which honestly might be faster than sha1 anyways
        SHA1 sha1 = SHA1.Create();
        sha1.ComputeHash(fileBytes);
        
        if (_modIcons.TryGetValue(guid, out var icon))
            if (icon.hash == sha1.Hash)
                return icon.icon;*/
        if (!File.Exists(iconPath)) return null;
        
        byte[] fileBytes = File.ReadAllBytes(iconPath);
        
        Texture2D texture = new(1, 1);
        texture.LoadImage(fileBytes);
        /*else
            texture.SetPixel(0,0, new Color(0.67f, 0.420f, 0.69f, 0f));*/
            
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );

        _modIcons[guid] = sprite;
        return sprite;
    }

    [Obsolete("REPOConfig doesnt use this anymore", true)]
    private static Dictionary<string, ConfigEntryBase[]> GetModConfigEntries()
    {
        var repoConfigs = new Dictionary<string, ConfigEntryBase[]>();
        
        foreach (var plugin in Chainloader.PluginInfos.Values.OrderBy(p => p.Metadata.Name))
        {
            var configEntries = new List<ConfigEntryBase>();
            
            foreach (var configEntryBase in plugin.Instance.Config.Select(configEntry => configEntry.Value))
            {
                if (configEntryBase.HasTag(ConfigEntryBaseExtensions.HIDE_TAG) || configEntryBase.HasTag(ConfigEntryBaseExtensions.LEGACY_HIDE_TAG))
                    continue;
                
                configEntries.Add(configEntryBase);
            }
            
            if (configEntries.Count > 0)
                repoConfigs.TryAdd(FixNaming(plugin.Metadata.Name), configEntries.ToArray());
        }
        
        return repoConfigs;
    }

    private static string FixNaming(string input)
    {
        input = Regex.Replace(input, "([a-z])([A-Z])", "$1 $2");
        input = Regex.Replace(input, "([A-Z])([A-Z][a-z])", "$1 $2");
        input = Regex.Replace(input, @"\s+", " ");
        input = Regex.Replace(input, @"([A-Z]\.)\s([A-Z]\.)", "$1$2");

        return input.Trim();
    }
}