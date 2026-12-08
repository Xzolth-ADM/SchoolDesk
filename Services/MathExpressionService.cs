using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using SchoolDesk.Controls;

namespace SchoolDesk.Services;

public abstract record MathNode;
public sealed record MathText(string Value) : MathNode;
public sealed record MathSequence(IReadOnlyList<MathNode> Items) : MathNode;
public sealed record MathFraction(MathNode Numerator, MathNode Denominator) : MathNode;
public sealed record MathGroup(MathNode Content) : MathNode;
public sealed record MathScript(MathNode Base, MathNode? Subscript, MathNode? Superscript) : MathNode;
public sealed record MathRadical(MathNode Content) : MathNode;

public static class MathExpressionService
{
    public static readonly XNamespace Namespace =
        "http://schemas.openxmlformats.org/officeDocument/2006/math";

    private static readonly IReadOnlyDictionary<string, string> Symbols = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["alpha"] = "α", ["beta"] = "β", ["gamma"] = "γ", ["delta"] = "δ",
        ["theta"] = "θ", ["lambda"] = "λ", ["mu"] = "μ", ["pi"] = "π",
        ["sigma"] = "σ", ["phi"] = "φ", ["omega"] = "ω", ["infty"] = "∞",
        ["times"] = "×", ["cdot"] = "·", ["div"] = "÷", ["pm"] = "±",
        ["neq"] = "≠", ["le"] = "≤", ["ge"] = "≥", ["rightarrow"] = "→"
    };

    public static MathNode Parse(string notation)
    {
        if (string.IsNullOrWhiteSpace(notation))
            throw new FormatException("Saisis une formule avant de l’insérer.");
        var parser = new Parser(notation);
        var expression = parser.Parse();
        return expression;
    }

    public static FrameworkElement CreateVisual(string notation) => CreateVisual(Parse(notation));

    public static XElement ToOmml(string notation) =>
        new(Namespace + "oMath", WriteChildren(Parse(notation)));

    public static string FromOmml(XElement math)
    {
        var root = math.Name == Namespace + "oMathPara"
            ? math.Element(Namespace + "oMath") ?? math
            : math;
        return ReadNode(root);
    }

    public static bool IsSupportedOmml(XElement math) =>
        math.DescendantsAndSelf().All(element => element.Name.Namespace != Namespace ||
            element.Name.LocalName is "oMath" or "oMathPara" or "r" or "rPr" or "t" or "f" or "fPr" or "type" or
                "num" or "den" or "sSup" or "sSub" or "sSubSup" or "e" or "sup" or "sub" or
                "rad" or "radPr" or "degHide" or "deg" or "d" or "dPr" or "begChr" or "endChr" or "sepChr" or
                "sty" or "scr" or "nor" or "ctrlPr");

    private static IEnumerable<XElement> WriteChildren(MathNode node) =>
        node is MathSequence sequence ? sequence.Items.Select(WriteNode) : [WriteNode(node)];

    private static XElement MakeExpression(MathNode node) => new(Namespace + "e", WriteChildren(node));

    private static XElement WriteNode(MathNode node) => node switch
    {
        MathText text => new XElement(Namespace + "r",
            new XElement(Namespace + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text.Value)),
        MathFraction fraction => new XElement(Namespace + "f",
            new XElement(Namespace + "fPr", new XElement(Namespace + "type", new XAttribute(Namespace + "val", "bar"))),
            new XElement(Namespace + "num", MakeExpression(fraction.Numerator)),
            new XElement(Namespace + "den", MakeExpression(fraction.Denominator))),
        MathGroup group => new XElement(Namespace + "d",
            new XElement(Namespace + "dPr",
                new XElement(Namespace + "begChr", new XAttribute(Namespace + "val", "(")),
                new XElement(Namespace + "endChr", new XAttribute(Namespace + "val", ")"))),
            MakeExpression(group.Content)),
        MathScript script when script.Subscript is not null && script.Superscript is not null =>
            new XElement(Namespace + "sSubSup",
                MakeExpression(script.Base),
                new XElement(Namespace + "sub", MakeExpression(script.Subscript)),
                new XElement(Namespace + "sup", MakeExpression(script.Superscript))),
        MathScript script when script.Subscript is not null =>
            new XElement(Namespace + "sSub",
                MakeExpression(script.Base),
                new XElement(Namespace + "sub", MakeExpression(script.Subscript))),
        MathScript script =>
            new XElement(Namespace + "sSup",
                MakeExpression(script.Base),
                new XElement(Namespace + "sup", MakeExpression(script.Superscript!))),
        MathRadical radical => new XElement(Namespace + "rad",
            new XElement(Namespace + "radPr", new XElement(Namespace + "degHide", new XAttribute(Namespace + "val", "1"))),
            new XElement(Namespace + "deg"),
            MakeExpression(radical.Content)),
        _ => throw new InvalidOperationException("Type de formule non pris en charge.")
    };

    private static string ReadNode(XElement element)
    {
        if (element.Name == Namespace + "r")
            return string.Concat(element.Elements(Namespace + "t").Select(text => text.Value));
        if (element.Name == Namespace + "t")
            return element.Value;
        if (element.Name == Namespace + "f")
            return $"\\frac{{{ReadNode(element.Element(Namespace + "num") ?? new XElement(Namespace + "e"))}}}" +
                   $"{{{ReadNode(element.Element(Namespace + "den") ?? new XElement(Namespace + "e"))}}}";
        if (element.Name == Namespace + "sSup")
            return $"{ReadNode(element.Element(Namespace + "e") ?? new XElement(Namespace + "e"))}^" +
                   $"{{{ReadNode(element.Element(Namespace + "sup") ?? new XElement(Namespace + "e"))}}}";
        if (element.Name == Namespace + "sSub")
            return $"{ReadNode(element.Element(Namespace + "e") ?? new XElement(Namespace + "e"))}_" +
                   $"{{{ReadNode(element.Element(Namespace + "sub") ?? new XElement(Namespace + "e"))}}}";
        if (element.Name == Namespace + "sSubSup")
            return $"{ReadNode(element.Element(Namespace + "e") ?? new XElement(Namespace + "e"))}_" +
                   $"{{{ReadNode(element.Element(Namespace + "sub") ?? new XElement(Namespace + "e"))}}}^" +
                   $"{{{ReadNode(element.Element(Namespace + "sup") ?? new XElement(Namespace + "e"))}}}";
        if (element.Name == Namespace + "rad")
            return $"\\sqrt{{{ReadNode(element.Element(Namespace + "e") ?? new XElement(Namespace + "e"))}}}";
        if (element.Name == Namespace + "d")
            return $"({ReadNode(element.Element(Namespace + "e") ?? new XElement(Namespace + "e"))})";
        return string.Concat(element.Elements().Where(child => child.Name.LocalName is not
            ("fPr" or "rPr" or "sSubPr" or "sSupPr" or "radPr" or "dPr"))
            .Select(ReadNode));
    }

    private static FrameworkElement CreateVisual(MathNode node) => node switch
    {
        MathText text => new TextBlock
        {
            Text = text.Value,
            FontFamily = new FontFamily("Cambria Math"),
            FontSize = 20,
            Foreground = Brushes.Black,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = text.Value is "+" or "-" or "=" or "<" or ">" or "≤" or "≥" or "≠"
                ? new Thickness(2, 0, 2, 0)
                : new Thickness(0)
        },
        MathSequence sequence => MakeSequence(sequence.Items),
        MathFraction fraction => MakeFraction(fraction),
        MathGroup group => MakeSequence([new MathText("("), group.Content, new MathText(")")]),
        MathScript script => MakeScript(script),
        MathRadical radical => MakeRadical(radical),
        _ => new TextBlock()
    };

    private static FrameworkElement MakeSequence(IReadOnlyList<MathNode> nodes)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var node in nodes)
            panel.Children.Add(CreateVisual(node));
        return panel;
    }

    private static FrameworkElement MakeFraction(MathFraction fraction)
    {
        var grid = new Grid { MinWidth = 26, VerticalAlignment = VerticalAlignment.Center };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var numerator = CreateVisual(fraction.Numerator);
        numerator.HorizontalAlignment = HorizontalAlignment.Center;
        numerator.Margin = new Thickness(3, 0, 3, 2);
        Grid.SetRow(numerator, 0);
        var rule = new Border { Background = Brushes.Black, Height = 1 };
        Grid.SetRow(rule, 1);
        var denominator = CreateVisual(fraction.Denominator);
        denominator.HorizontalAlignment = HorizontalAlignment.Center;
        denominator.Margin = new Thickness(3, 2, 3, 0);
        Grid.SetRow(denominator, 2);
        grid.Children.Add(numerator);
        grid.Children.Add(rule);
        grid.Children.Add(denominator);
        return grid;
    }

    private static FrameworkElement MakeScript(MathScript script)
    {
        var grid = new Grid { VerticalAlignment = VerticalAlignment.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var baseline = CreateVisual(script.Base);
        Grid.SetRowSpan(baseline, 2);
        baseline.VerticalAlignment = VerticalAlignment.Center;
        var index = 0;
        if (script.Superscript is not null)
        {
            var superscript = CreateVisual(script.Superscript);
            superscript.LayoutTransform = new ScaleTransform(.68, .68);
            Grid.SetColumn(superscript, 1);
            Grid.SetRow(superscript, 0);
            grid.Children.Add(superscript);
            index = 1;
        }
        if (script.Subscript is not null)
        {
            var subscript = CreateVisual(script.Subscript);
            subscript.LayoutTransform = new ScaleTransform(.68, .68);
            Grid.SetColumn(subscript, 1);
            Grid.SetRow(subscript, index);
            grid.Children.Add(subscript);
        }
        grid.Children.Insert(0, baseline);
        return grid;
    }

    private static FrameworkElement MakeRadical(MathRadical radical)
    {
        var content = new Border
        {
            Child = CreateVisual(radical.Content),
            Margin = new Thickness(1, 2, 3, 0),
            BorderThickness = new Thickness(0, 1, 0, 0),
            BorderBrush = Brushes.Black
        };
        var grid = new Grid { VerticalAlignment = VerticalAlignment.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var radicalSign = new TextBlock
        {
            Text = "√",
            FontFamily = new FontFamily("Cambria Math"),
            FontSize = 24,
            Foreground = Brushes.Black,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(content, 1);
        grid.Children.Add(radicalSign);
        grid.Children.Add(content);
        return grid;
    }

    private sealed class Parser(string source)
    {
        private int _position;

        public MathNode Parse()
        {
            var node = ParseExpression(null);
            SkipWhitespace();
            if (_position != source.Length)
                throw Error("Il y a un caractère inattendu dans la formule.");
            return node;
        }

        private MathNode ParseExpression(char? stopAt)
        {
            var items = new List<MathNode>();
            while (_position < source.Length)
            {
                SkipWhitespace();
                if (_position >= source.Length || stopAt == source[_position])
                    break;
                var current = source[_position];
                if (current is '+' or '-' or '=' or '<' or '>' or ',' or '×' or '÷' or '±' or '≤' or '≥' or '≠')
                {
                    items.Add(new MathText(current.ToString()));
                    _position++;
                    continue;
                }
                items.Add(ParseTerm());
            }
            if (items.Count == 0)
                throw Error("Une fraction ou un groupe ne peut pas être vide.");
            return items.Count == 1 ? items[0] : new MathSequence(items);
        }

        private MathNode ParseTerm()
        {
            var node = ParseScript();
            while (_position < source.Length && source[_position] == '/')
            {
                _position++;
                if (_position >= source.Length || source[_position] is ')' or '}')
                    throw Error("Il manque le dénominateur après « / ».");
                node = new MathFraction(node, ParseScript());
            }
            return node;
        }

        private MathNode ParseScript()
        {
            var node = ParseAtom();
            MathNode? subscript = null;
            MathNode? superscript = null;
            while (_position < source.Length && source[_position] is '_' or '^')
            {
                var marker = source[_position++];
                var script = ParseScriptValue();
                if (marker == '_' && subscript is not null || marker == '^' && superscript is not null)
                    throw Error("Un exposant ou un indice est déjà défini.");
                if (marker == '_') subscript = script;
                else superscript = script;
            }
            return subscript is null && superscript is null ? node : new MathScript(node, subscript, superscript);
        }

        private MathNode ParseScriptValue() =>
            _position < source.Length && source[_position] == '{' ? ParseDelimitedGroup('{', '}') : ParseAtom();

        private MathNode ParseAtom()
        {
            if (_position >= source.Length)
                throw Error("Expression incomplète.");
            var current = source[_position];
            if (current == '(')
            {
                _position++;
                var content = ParseExpression(')');
                Require(')');
                return new MathGroup(content);
            }
            if (current == '{')
                return ParseDelimitedGroup('{', '}');
            if (current == '\\')
                return ParseCommand();
            if (current == '√')
            {
                _position++;
                return new MathRadical(ParseScriptValue());
            }
            if (char.IsLetterOrDigit(current))
            {
                var start = _position++;
                while (_position < source.Length && char.IsLetterOrDigit(source[_position]))
                    _position++;
                return new MathText(source[start.._position]);
            }
            if ("+-=<>×÷±≤≥≠.,:;|".Contains(current))
            {
                _position++;
                return new MathText(current.ToString());
            }
            throw Error($"Le symbole « {current} » n’est pas pris en charge.");
        }

        private MathNode ParseCommand()
        {
            _position++;
            var start = _position;
            while (_position < source.Length && char.IsLetter(source[_position]))
                _position++;
            if (start == _position)
                throw Error("Commande mathématique incomplète.");
            var command = source[start.._position];
            if (command == "frac")
                return new MathFraction(ParseCommandGroup(), ParseCommandGroup());
            if (command == "sqrt")
                return new MathRadical(ParseCommandGroup());
            if (Symbols.TryGetValue(command, out var symbol))
                return new MathText(symbol);
            throw Error($"La commande « \\{command} » n’est pas prise en charge.");
        }

        private MathNode ParseCommandGroup()
        {
            SkipWhitespace();
            if (_position >= source.Length || source[_position] != '{')
                throw Error("Utilise des accolades autour des arguments de \\frac et \\sqrt.");
            return ParseDelimitedGroup('{', '}');
        }

        private MathNode ParseDelimitedGroup(char opening, char closing)
        {
            Require(opening);
            var content = ParseExpression(closing);
            Require(closing);
            return content;
        }

        private void Require(char expected)
        {
            if (_position >= source.Length || source[_position] != expected)
                throw Error($"Il manque « {expected} ».");
            _position++;
        }

        private void SkipWhitespace()
        {
            while (_position < source.Length && char.IsWhiteSpace(source[_position]))
                _position++;
        }

        private FormatException Error(string message) => new($"{message} (position {_position + 1}).");
    }
}
