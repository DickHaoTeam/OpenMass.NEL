using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Game.Launcher.Java.Option;

public class JavaGameOption(EnumGameVersion version, string fileName)
{
    private readonly Dictionary<string, string> _options = [];

    public JavaGameOptionKey Key { get; } = new JavaGameOptionKey(version);

    public string Language
    {
        get
        {
            return GetString(Key.Language);
        }
        set
        {
            SetString(Key.Language, value);
        }
    }

    public Size WindowSize
    {
        get
        {
            return GetSize(Key.WindowWidth, Key.WindowHeight);
        }
        set
        {
            SetSize(Key.WindowWidth, Key.WindowHeight, value);
        }
    }

    public JavaGuiScale GuiScale
    {
        get
        {
            return GetEnum(Key.GuiScale, JavaGuiScale.Auto);
        }
        set
        {
            SetEnum(Key.GuiScale, value);
        }
    }

    public JavaNarrator Narrator
    {
        get
        {
            return GetEnum(Key.Narrator, JavaNarrator.Off);
        }
        set
        {
            SetEnum(Key.Narrator, value);
        }
    }

    public bool OnboardAccessibility
    {
        get
        {
            return GetBool(Key.OnboardAccessibility);
        }
        set
        {
            SetBool(Key.OnboardAccessibility, value);
        }
    }

    public bool AutoJump
    {
        get
        {
            return GetBool(Key.AutoJump);
        }
        set
        {
            SetBool(Key.AutoJump, value);
        }
    }

    public string[] ResourcePacks
    {
        get
        {
            return GetArray<string>(Key.ResourcePacks);
        }
        set
        {
            SetArray(Key.ResourcePacks, value);
        }
    }

    public static JavaGameOption Open(EnumGameVersion version, string fileName)
 => new JavaGameOption(version, fileName).Load();

    public JavaGameOption Load()
    {
        if (!File.Exists(fileName))
        {
            return this;
        }
        var array = File.ReadAllLines(fileName);
        for (var i = 0; i < array.Length; i++)
        {
            var array2 = array[i].Split(":");
            if (array2.Length >= 2)
            {
                _options[array2[0]] = array2[1];
            }
        }
        return this;
    }

    public void Overwrite(JavaGameOption options)
    {
        foreach (KeyValuePair<string, string> option in options._options)
        {
            _options[option.Key] = option.Value;
        }
        Save();
    }

    private void Save()
    {
        FileHelper.WriteAllLines(fileName, _options.ToList().ConvertAll((KeyValuePair<string, string> kvp) => kvp.Key + ":" + kvp.Value), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public bool HasKey(string key)
 => _options.ContainsKey(key);

    public T[] GetArray<T>(string key) where T : class
 => JsonHelper.Deserialize<T[]>(GetString(key, "[]")) ?? [];

    public void SetArray<T>(string key, T[] value) where T : class
    {
        SetString(key, JsonHelper.Serialize(value));
    }

    public string GetString(string key, string defaultValue = "")
 => _options.GetValueOrDefault(key, defaultValue);

    public void SetString(string key, string value)
    {
        _options[key] = value;
        Save();
    }

    public int GetInt(string key, int defaultValue = 0)
    {
        if (int.TryParse(GetString(key, defaultValue.ToString()), out var result))
        {
            return result;
        }
        return defaultValue;
    }

    public void SetInt(string key, int value)
    {
        SetString(key, value.ToString());
    }

    public Size GetSize(string widthKey, string heightKey, int defaultWidth = 1740, int defaultHeight = 1080)
    {
        var width = GetInt(widthKey, defaultWidth);
        var height = GetInt(heightKey, defaultHeight);
        return new Size(width, height);
    }

    public void SetSize(string widthKey, string heightKey, Size value)
    {
        SetInt(widthKey, value.Width);
        SetInt(heightKey, value.Height);
    }

    public T GetEnum<T>(string key, T defaultValue = default) where T : struct
 => Enum.Parse<T>(GetInt(key, Convert.ToInt32(defaultValue)).ToString());

    public void SetEnum<T>(string key, T value) where T : struct
    {
        SetInt(key, Convert.ToInt32(value));
    }

    public bool GetBool(string key, bool defaultValue = false)
 => GetString(key, defaultValue.ToString()).ToLowerInvariant() == "true";

    public void SetBool(string key, bool value)
    {
        SetString(key, value.ToString().ToLowerInvariant());
    }
}
