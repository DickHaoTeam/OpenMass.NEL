using System;
using System.Collections.Generic;
using CommunityToolkit.WinUI.Controls;
using FluentIcons.Common;
using FluentIcons.WinUI;
using Mass.Domain.Value;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Mass.WinUI.Helpers;

public static class ConfigValueRenderer
{
    private static UIElement CreateSettingsCard(ConfigValue value)
    {
        switch (value)
        {
            case BoolValue boolValue:
                {
                    var settingsCard = new SettingsCard
                    {
                        Header = boolValue.DisplayName
                    };
                    SetupInformation(settingsCard);
                    var toggle = new ToggleSwitch
                    {
                        IsOn = boolValue.Value
                    };
                    toggle.Toggled += (_, _) =>
                    {
                        boolValue.Value = toggle.IsOn;
                        ValueHelper.UpdateSectionValue(boolValue.Id, boolValue.Key, boolValue.Value);
                    };
                    settingsCard.Content = toggle;
                    return settingsCard;
                }
            case IntegerValue integerValue:
                return CreateSliderCard(integerValue.DisplayName, integerValue.Min, integerValue.Max, integerValue.Value,
                    integerValue.Unit, newValue =>
                    {
                        integerValue.Value = newValue;
                        ValueHelper.UpdateSectionValue(integerValue.Id, integerValue.Key, integerValue.Value);
                    });
            case FloatValue floatValue:
                return CreateSliderCard(floatValue.DisplayName, floatValue.Min, floatValue.Max, floatValue.Value,
                    floatValue.Unit, newValue =>
                    {
                        floatValue.Value = newValue;
                        ValueHelper.UpdateSectionValue(floatValue.Id, floatValue.Key, floatValue.Value);
                    });
            case TextValue textValue:
                {
                    var settingsCard = new SettingsCard
                    {
                        Header = textValue.DisplayName
                    };
                    SetupInformation(settingsCard);
                    var textbox = new TextBox
                    {
                        Text = textValue.Value,
                        PlaceholderText = textValue.Placeholder
                    };
                    textbox.TextChanged += (_, _) =>
                    {
                        textValue.Value = textbox.Text;
                        ValueHelper.UpdateSectionValue(textValue.Id, textValue.Key, textValue.Value);
                    };
                    settingsCard.Content = textbox;
                    return settingsCard;
                }
            case ListValue listValue:
                {
                    var settingsCard = new SettingsCard
                    {
                        Header = listValue.DisplayName
                    };
                    SetupInformation(settingsCard);
                    var combo = new ComboBox
                    {
                        ItemsSource = listValue.Options,
                        SelectedItem = listValue.Value
                    };
                    combo.SelectionChanged += (_, _) =>
                    {
                        if (combo.SelectedItem is string value3) listValue.Value = value3;
                        ValueHelper.UpdateSectionValue(listValue.Id, listValue.Key, listValue.Value);
                    };
                    settingsCard.Content = combo;
                    return settingsCard;
                }
            case ExpanderValue expanderValue:
                {
                    var expander = new SettingsExpander
                    {
                        Header = expanderValue.DisplayName
                    };
                    if (!string.IsNullOrEmpty(value.Description)) expander.Description = value.Description;
                    expander.HeaderIcon = GetIcon();
                    expander.IsExpanded = expanderValue.IsExpanded;
                    expander.Collapsed += ExpandedOrCollapsed;
                    expander.Expanded += ExpandedOrCollapsed;
                    if (expanderValue.Item != null) expander.Header = CreateSettingsCard(expanderValue.Item);
                    foreach (var item2 in expanderValue.Items) expander.Items.Add(CreateSettingsCard(item2));
                    return expander;

                    void ExpandedOrCollapsed(object? sender, EventArgs e)
                    {
                        expanderValue.IsExpanded = expander.IsExpanded;
                        ValueHelper.UpdateSectionValue(expanderValue.Id, expanderValue.Key, expanderValue.IsExpanded);
                    }
                }
            case SectionValue sectionValue:
                {
                    var stackPanel = new StackPanel
                    {
                        Spacing = 4.0
                    };
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = sectionValue.DisplayName,
                        Style = (Style)App.Current.Resources["BodyStrongTextBlockStyle"],
                        Margin = new Thickness(1.0, 30.0, 0.0, 6.0)
                    });
                    foreach (var item in sectionValue.Items)
                        stackPanel.Children.Add(CreateSettingsCard(item));
                    return stackPanel;
                }
            default:
                return new SettingsCard
                {
                    Header = value.DisplayName
                };
        }

        SettingsCard CreateSliderCard<T>(string header, T min, T max, T v, string? unit, Action<T> onValueChanged)
            where T : struct, IComparable, IFormattable
        {
            var header2 = header + (string.IsNullOrEmpty(unit) ? string.Empty : "（" + unit + "）");
            var suffix = string.IsNullOrEmpty(unit) ? string.Empty : " " + unit;
            var settingsCard4 = new SettingsCard
            {
                Header = header2
            };
            SetupInformation(settingsCard4);
            var stackPanel2 = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10.0
            };
            var valueText = new TextBlock
            {
                Text = v + suffix,
                VerticalAlignment = VerticalAlignment.Center
            };
            var slider = new Slider
            {
                Minimum = Convert.ToDouble(min),
                Maximum = Convert.ToDouble(max),
                Value = Convert.ToDouble(v),
                Width = 200.0
            };
            slider.ValueChanged += (_, _) =>
            {
                if (typeof(T) == typeof(int))
                    valueText.Text = $"{(int)slider.Value}{suffix}";
                else
                    valueText.Text = $"{slider.Value:0.##}{suffix}";
            };
            slider.AddHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)((_, _) =>
            {
                var obj = typeof(T) == typeof(int) ? (T)(object)(int)slider.Value : (T)(object)(float)slider.Value;
                onValueChanged(obj);
            }), true);
            stackPanel2.Children.Add(valueText);
            stackPanel2.Children.Add(slider);
            settingsCard4.Content = stackPanel2;
            return settingsCard4;
        }

        FluentIcon GetIcon()
        {
            return new FluentIcon
            {
                Icon = (Icon)value.Icon,
                IconSize = IconSize.Size24,
                RenderTransform = new ScaleTransform
                {
                    ScaleX = 1.15,
                    ScaleY = 1.15
                }
            };
        }

        void SetupInformation(SettingsCard card)
        {
            if (!string.IsNullOrEmpty(value.Description)) card.Description = value.Description;
            card.HeaderIcon = GetIcon();
        }
    }

    public static void RenderToPanel(IList<ConfigValue> items, Panel panel)
    {
        panel.Children.Clear();
        foreach (var item2 in items)
            panel.Children.Add(CreateSettingsCard(item2));
    }
}
