using System;

namespace Mass.WinUI.Models.Messages;

public record NavigationMessage(Type TargetType, bool GoBack = true);
