using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Mass.Domain.Value;

public abstract class ConfigValue
{
    public string Id { get; set; } = "base";

    public string Key { get; set; } = string.Empty;

    public required ValueIcon Icon { get; set; }

    public required string DisplayName { get; set; }

    public string? Description { get; set; }

    public ConfigValue Load(Dictionary<string, object> config)
    {
        foreach (var item in config)
        {
            var value = GetValue(item.Key);
            if (value == null) continue;
            var value2 = item.Value;
            try
            {
                if (value is not ExpanderValue expanderValue)
                {
                    if (value is not BoolValue boolValue)
                    {
                        if (value is FloatValue floatValue)
                        {
                            floatValue.Value = (float)value2;
                        }
                        else if (value is not IntegerValue integerValue)
                        {
                            if (value is ListValue listValue)
                                listValue.Value = (string)value2;
                            else if (value is TextValue textValue) textValue.Value = (string)value2;
                        }
                        else
                        {
                            integerValue.Value = (int)value2;
                        }
                    }
                    else
                    {
                        boolValue.Value = (bool)value2;
                    }
                }
                else
                {
                    expanderValue.IsExpanded = (bool)value2;
                }
            }
            catch (InvalidCastException)
            {
            }
        }

        return this;
    }

    public ConfigValue SetId(string id)
    {
        GetValues().ForEach(v => { v.Id = id; });
        return this;
    }

    public ConfigValue? GetValue(string key)
        => GetValues().FirstOrDefault(i => i.Key == key);

    public List<ConfigValue> GetValues()
    {
        List<ConfigValue> list = [];
        list.Add(this);
        if (this is SectionValue sectionValue)
            list.AddRange(sectionValue.Items.Select(c => c.GetValues()).SelectMany(c => c));
        if (this is ExpanderValue expanderValue)
            list.AddRange(expanderValue.Items.Select(c => c.GetValues()).SelectMany(c => c));
        return list;
    }

    public static List<ConfigValue> Get(Type type)
    {
        List<ConfigValue> list = [];
        var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public);
        foreach (var propertyInfo in properties)
        {
            var customAttribute = propertyInfo.GetCustomAttribute<ConfigValueAttribute>();
            if (customAttribute == null || propertyInfo.PropertyType is null) continue;
            if (propertyInfo.PropertyType == typeof(bool))
            {
                var customAttribute2 = propertyInfo.GetCustomAttribute<BoolValueAttribute>();
                if (customAttribute2 != null)
                    list.Add(new BoolValue
                    {
                        Icon = customAttribute.Icon,
                        Key = customAttribute.Key,
                        DisplayName = customAttribute.DisplayName,
                        Description = customAttribute.Description,
                        Value = customAttribute2.DefaultValue
                    });
            }
            else if (propertyInfo.PropertyType == typeof(float))
            {
                var customAttribute3 = propertyInfo.GetCustomAttribute<FloatValueAttribute>();
                if (customAttribute3 != null)
                    list.Add(new FloatValue
                    {
                        Icon = customAttribute.Icon,
                        Key = customAttribute.Key,
                        DisplayName = customAttribute.DisplayName,
                        Description = customAttribute.Description,
                        Min = customAttribute3.MinValue,
                        Max = customAttribute3.MaxValue,
                        Value = customAttribute3.DefaultValue,
                        Unit = customAttribute3.Unit
                    });
            }
            else if (!(propertyInfo.PropertyType == typeof(int)))
            {
                if (!(propertyInfo.PropertyType == typeof(string))) continue;
                var customAttribute4 = propertyInfo.GetCustomAttribute<TextValueAttribute>();
                if (customAttribute4 == null)
                {
                    var customAttribute5 = propertyInfo.GetCustomAttribute<ListValueAttribute>();
                    if (customAttribute5 != null)
                        list.Add(new ListValue
                        {
                            Icon = customAttribute.Icon,
                            Key = customAttribute.Key,
                            DisplayName = customAttribute.DisplayName,
                            Description = customAttribute.Description,
                            Options = [.. customAttribute5.Values],
                            Value = customAttribute5.DefaultValue
                        });
                }
                else
                {
                    list.Add(new TextValue
                    {
                        Icon = customAttribute.Icon,
                        Key = customAttribute.Key,
                        DisplayName = customAttribute.DisplayName,
                        Description = customAttribute.Description,
                        Placeholder = customAttribute4.Placeholder,
                        Value = customAttribute4.DefaultValue
                    });
                }
            }
            else
            {
                var customAttribute6 = propertyInfo.GetCustomAttribute<IntegerValueAttribute>();
                if (customAttribute6 != null)
                    list.Add(new IntegerValue
                    {
                        Icon = customAttribute.Icon,
                        Key = customAttribute.Key,
                        DisplayName = customAttribute.DisplayName,
                        Description = customAttribute.Description,
                        Min = customAttribute6.MinValue,
                        Max = customAttribute6.MaxValue,
                        Value = customAttribute6.DefaultValue,
                        Unit = customAttribute6.Unit
                    });
            }
        }

        return list;
    }

    public static void InitValue(object? obj)
    {
        if (obj == null) return;
        var properties = obj.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
        foreach (var propertyInfo in properties)
        {
            if (propertyInfo.GetCustomAttribute<ConfigValueAttribute>() == null ||
                propertyInfo.PropertyType is null) continue;
            if (propertyInfo.PropertyType == typeof(bool))
            {
                var customAttribute = propertyInfo.GetCustomAttribute<BoolValueAttribute>();
                if (customAttribute != null) propertyInfo.SetValue(obj, customAttribute.DefaultValue);
            }
            else if (propertyInfo.PropertyType == typeof(float))
            {
                var customAttribute2 = propertyInfo.GetCustomAttribute<FloatValueAttribute>();
                if (customAttribute2 != null) propertyInfo.SetValue(obj, customAttribute2.DefaultValue);
            }
            else if (!(propertyInfo.PropertyType == typeof(int)))
            {
                if (!(propertyInfo.PropertyType == typeof(string))) continue;
                var customAttribute3 = propertyInfo.GetCustomAttribute<TextValueAttribute>();
                if (customAttribute3 != null)
                {
                    propertyInfo.SetValue(obj, customAttribute3.DefaultValue);
                    continue;
                }

                var customAttribute4 = propertyInfo.GetCustomAttribute<ListValueAttribute>();
                if (customAttribute4 != null) propertyInfo.SetValue(obj, customAttribute4.DefaultValue);
            }
            else
            {
                var customAttribute5 = propertyInfo.GetCustomAttribute<IntegerValueAttribute>();
                if (customAttribute5 != null) propertyInfo.SetValue(obj, customAttribute5.DefaultValue);
            }
        }
    }

    public static void SetValue(object? obj, SectionValue section)
    {
        if (obj == null) return;
        var properties = obj.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
        foreach (var propertyInfo in properties)
        {
            var customAttribute = propertyInfo.GetCustomAttribute<ConfigValueAttribute>();
            if (customAttribute == null) continue;
            var value = section.GetValue(customAttribute.Key);
            if (value == null) continue;
            var value2 = value switch
            {
                BoolValue boolValue when propertyInfo.PropertyType == typeof(bool) => (object)boolValue.Value,
                IntegerValue integerValue when propertyInfo.PropertyType == typeof(int) => integerValue.Value,
                FloatValue floatValue when propertyInfo.PropertyType == typeof(float) => floatValue.Value,
                TextValue textValue when propertyInfo.PropertyType == typeof(string) => textValue.Value,
                ListValue listValue when propertyInfo.PropertyType == typeof(string) => listValue.Value,
                _ => null
            };
            propertyInfo.SetValue(obj, value2);
        }
    }
}
