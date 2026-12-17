# REPOConfig
Edit mod configs in-game! Now [Community Maintained](https://github.com/REPOModding/REPOConfig).

## REPOConfig's Config options:

| Option | Description |
|---|---|
| Show Mod Icons | Display Mod icons on the Mod list. Default value is `True` |
| Show Mods Without Configs | Display Mods without any or REPOConfig compatible Configs in the Mod list. Default value is `True` |
| Mod Name Scroll Speed | How fast a Mods cutoff name should scroll. Default value is `0.25` |

## Credits

- [Nickklmao](https://github.com/IsThatTheRealNick) for the Original work on REPOConfig.

### For Developers
<details><summary>Click To Expand</summary><br>

The currently supported `ConfigEntry` types are `bool`, `int`, `float`, `string`, and `KeyCode`
- `string` types currently **require** `AcceptableValueList<string>`. *(See "Setting Up Options" below)*

**Setting Up Ranges:**
1. Create a `ConfigEntry<float>` or `ConfigEntry<int>`
2. Bind it using `AcceptableValueRange<float>` or `AcceptableValueRange<int>`:
```
floatEntry = Config.Bind("General", "Float Entry", 2f, new ConfigDescription("", new AcceptableValueRange<float>(2.5f, 10.5f)));
intEntry = Config.Bind("General", "Int Entry", 2, new ConfigDescription("", new AcceptableValueRange<int>(0, 100)));
```

**Setting Up Options:**
1. Create a `ConfigEntry<string>`
2. Bind it using `AcceptableValueList<string>`:
```
gamemodeEntry = Config.Bind("General", "Gamemode", "Survival", new ConfigDescription("", new AcceptableValueList<string>("Creative", "Survival", "Adventure Mode")));
```

**Setting A Step Value** *(Case-Sensitive)*
1. Create a `ConfigEntry<int>` or `ConfigEntry<float>`
2. Bind it with a tag `REPOConfigStep=<value>` (use `.` for decimals):
```
floatEntry = Config.Bind("General", "Float Entry", 2f, new ConfigDescription("", new AcceptableValueRange<float>(0f, 10f), "REPOConfigStep=0.5"));
```


**Using An Input Field** *(Case-Sensitive)*
1. Create a `ConfigEntry<int>` or `ConfigEntry<float>`
2. Bind it with a tag `REPOConfigInput` to show a text box instead of a slider:
```
intEntry = Config.Bind("General", "Int Entry", 25, new ConfigDescription("", new AcceptableValueRange<int>(0, 100), "REPOConfigInput"));
```
- Values outside the `AcceptableValueRange` are not saved.

**Adding A Toggle/Hold Option To A Keybind** *(Case-Sensitive)*
1. Create a `ConfigEntry<KeyCode>` and a `ConfigEntry<bool>` in the same section
2. Bind the `bool` right after the keybind with a tag `REPOConfigToggleHold` (`true` = Toggle, `false` = Hold):
```
sprintKey = Config.Bind("Controls", "Sprint Key", KeyCode.LeftShift);
sprintToggle = Config.Bind("Controls", "Sprint Toggle", false, new ConfigDescription("", null, "REPOConfigToggleHold"));
```
- The `bool`'s name is not shown, it sits directly under the keybind.

**Hiding A Setting** *(Case-Sensitive)*
1. Create a `ConfigEntry`
2. Bind it with a tag `HideFromREPOConfig`:
```
floatEntry = Config.Bind("General", "Float Entry", 2f, new ConfigDescription("", null, "HideFromREPOConfig"));
```
</details>

## Note
- Some mods may not have immediate support