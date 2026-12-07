using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using SchoolDesk.Services;

namespace SchoolDesk.Controls;

public sealed class EquationInlineElement : Border
{
    public string Formula { get; }

    public EquationInlineElement(string formula)
    {
        Formula = formula;
        Tag = formula;
        Background = Brushes.Transparent;
        Padding = new Thickness(4, 2, 4, 2);
        Child = MathExpressionService.CreateVisual(formula);
        ToolTip = "Équation · double-clique pour modifier";
        Focusable = true;
        AutomationProperties.SetName(this, $"Équation : {formula}");
    }
}
