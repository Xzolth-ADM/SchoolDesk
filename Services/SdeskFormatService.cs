using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;
using SchoolDesk.Controls;

namespace SchoolDesk.Services;

public sealed class SdeskFormatService
{
    private const int CurrentVersion = 1;
    private const long MaximumFileBytes = 96 * 1024 * 1024;
    private const long MaximumImageBytes = 64 * 1024 * 1024;

    public async Task<SdeskDocument> ImportAsync(string path)
    {
        if (new FileInfo(path).Length > MaximumFileBytes)
            throw new InvalidDataException("Le document SchoolDesk dépasse la taille maximale prise en charge.");
        var content = await File.ReadAllTextAsync(path, Encoding.UTF8);

        using var textReader = new StringReader(content);
        using var xmlReader = XmlReader.Create(textReader, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaximumFileBytes
        });
        var root = XDocument.Load(xmlReader).Root;
        if (root?.Name != "schooldesk-document" ||
            ReadInt(root, "version", 0) != CurrentVersion)
            throw new InvalidDataException("Ce fichier n’est pas un document SchoolDesk pris en charge.");

        var body = root.Element("body")
            ?? throw new InvalidDataException("Le document SchoolDesk ne contient pas de corps.");
        var documentElement = body.Element("flow-document")
            ?? throw new InvalidDataException("Le document SchoolDesk ne contient pas de contenu éditable.");
        var document = ReadDocument(documentElement);
        return new SdeskDocument(
            document,
            (string?)root.Attribute("title") ?? Path.GetFileNameWithoutExtension(path),
            (string?)root.Attribute("subject") ?? "Sans matière",
            (string?)root.Attribute("category") ?? "Cours");
    }

    public async Task ExportAsync(
        FlowDocument document,
        string path,
        string title,
        string subject,
        string category)
    {
        var root = new XElement("schooldesk-document",
            new XAttribute("version", CurrentVersion),
            new XAttribute("title", title),
            new XAttribute("subject", subject),
            new XAttribute("category", category),
            new XElement("body", WriteDocument(document)));
        var content = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XComment("SchoolDesk Markup v1 · see FORMAT.md"),
            root);
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))
            ?? throw new IOException("Le dossier du document est introuvable.");
        Directory.CreateDirectory(directory);
        var temporaryPath = path + ".tmp";
        try
        {
            await Task.Run(() =>
            {
                var settings = new XmlWriterSettings
                {
                    Encoding = new UTF8Encoding(false),
                    Indent = true,
                    NewLineChars = "\n",
                    NewLineHandling = NewLineHandling.Replace
                };
                using (var writer = XmlWriter.Create(temporaryPath, settings))
                    content.Save(writer);
                File.Move(temporaryPath, path, true);
            });
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static XElement WriteDocument(FlowDocument document)
    {
        var element = new XElement("flow-document",
            Attr("page-width", document.PageWidth),
            Attr("page-height", document.PageHeight),
            Attr("page-padding", document.PagePadding),
            Attr("column-width", document.ColumnWidth),
            Attr("column-gap", document.ColumnGap),
            new XAttribute("font-family", document.FontFamily.Source),
            Attr("font-size", document.FontSize));
        foreach (var block in document.Blocks)
            element.Add(WriteBlock(block));
        return element;
    }

    private static XElement WriteBlock(Block block)
    {
        switch (block)
        {
            case Paragraph paragraph:
            {
                var element = new XElement("paragraph",
                    TextElementAttributes(paragraph),
                    new XAttribute("style", paragraph.Tag?.ToString() ?? ""),
                    new XAttribute("alignment", paragraph.TextAlignment),
                    Attr("margin", paragraph.Margin),
                    Attr("text-indent", paragraph.TextIndent),
                    Attr("line-height", paragraph.LineHeight),
                    new XAttribute("keep-together", paragraph.KeepTogether),
                    new XAttribute("keep-with-next", paragraph.KeepWithNext),
                    new XAttribute("break-page-before", paragraph.BreakPageBefore));
                foreach (var inline in paragraph.Inlines)
                    element.Add(WriteInline(inline));
                return element;
            }
            case Section section:
            {
                var element = new XElement("section",
                    TextElementAttributes(section),
                    Attr("margin", section.Margin),
                    new XAttribute("break-page-before", section.BreakPageBefore));
                foreach (var child in section.Blocks)
                    element.Add(WriteBlock(child));
                return element;
            }
            case List list:
            {
                var element = new XElement("list",
                    TextElementAttributes(list),
                    new XAttribute("marker-style", list.MarkerStyle),
                    Attr("start-index", list.StartIndex),
                    Attr("marker-offset", list.MarkerOffset),
                    Attr("padding", list.Padding),
                    Attr("margin", list.Margin));
                foreach (var item in list.ListItems)
                {
                    var itemElement = new XElement("item");
                    foreach (var child in item.Blocks)
                        itemElement.Add(WriteBlock(child));
                    element.Add(itemElement);
                }
                return element;
            }
            case Table table:
            {
                var element = new XElement("table",
                    Attr("cell-spacing", table.CellSpacing),
                    Attr("border-thickness", table.BorderThickness),
                    Attr("border-brush", table.BorderBrush),
                    Attr("padding", table.Padding),
                    Attr("margin", table.Margin));
                foreach (var column in table.Columns)
                    element.Add(new XElement("column",
                        Attr("width", column.Width.Value),
                        new XAttribute("width-unit", column.Width.GridUnitType)));
                foreach (var group in table.RowGroups)
                {
                    var groupElement = new XElement("row-group");
                    foreach (var row in group.Rows)
                    {
                        var rowElement = new XElement("row");
                        foreach (var cell in row.Cells)
                        {
                            var cellElement = new XElement("cell",
                                TextElementAttributes(cell),
                                Attr("column-span", cell.ColumnSpan),
                                Attr("row-span", cell.RowSpan),
                                Attr("border-thickness", cell.BorderThickness),
                                Attr("border-brush", cell.BorderBrush),
                                Attr("padding", cell.Padding),
                                new XAttribute("alignment", cell.TextAlignment));
                            foreach (var child in cell.Blocks)
                                cellElement.Add(WriteBlock(child));
                            rowElement.Add(cellElement);
                        }
                        groupElement.Add(rowElement);
                    }
                    element.Add(groupElement);
                }
                return element;
            }
            case BlockUIContainer container:
                return new XElement("block-object", WriteObject(container.Child));
            default:
                throw Unsupported(block.GetType().Name);
        }
    }

    private static XElement WriteInline(Inline inline)
    {
        switch (inline)
        {
            case Run run:
                return new XElement("text", TextElementAttributes(run),
                    InlineAttributes(run), new XText(run.Text));
            case LineBreak:
                return new XElement("line-break");
            case Hyperlink hyperlink:
                return new XElement("link",
                    TextElementAttributes(hyperlink),
                    InlineAttributes(hyperlink),
                    hyperlink.NavigateUri is null ? null : new XAttribute("target", hyperlink.NavigateUri.OriginalString),
                    hyperlink.Inlines.Select(WriteInline));
            case Bold bold:
                return WriteSpan("bold", bold);
            case Italic italic:
                return WriteSpan("italic", italic);
            case Underline underline:
                return WriteSpan("underline", underline);
            case Span span:
                return WriteSpan("span", span);
            case InlineUIContainer container:
                return new XElement("inline-object",
                    new XAttribute("baseline", container.BaselineAlignment),
                    WriteObject(container.Child));
            default:
                throw Unsupported(inline.GetType().Name);
        }
    }

    private static XElement WriteSpan(string name, Span span) =>
        new(name, TextElementAttributes(span), InlineAttributes(span), span.Inlines.Select(WriteInline));

    private static XElement WriteObject(UIElement? element)
    {
        switch (element)
        {
            case EquationInlineElement equation:
                return new XElement("equation", new XAttribute("formula", equation.Formula));
            case DocxShapeElement shape:
                return new XElement("shape",
                    new XAttribute("preset", shape.Preset),
                    Attr("width", shape.Width),
                    Attr("height", shape.Height),
                    new XAttribute("fill", shape.FillColor.ToString()),
                    new XAttribute("stroke", shape.StrokeColor.ToString()),
                    Attr("stroke-width", shape.StrokeWidth));
            case Image { Source: BitmapSource source } image:
            {
                using var buffer = new MemoryStream();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(source));
                encoder.Save(buffer);
                if (buffer.Length > MaximumImageBytes)
                    throw new InvalidDataException("Une image dépasse la taille maximale du format SchoolDesk.");
                return new XElement("image",
                    Attr("width", double.IsFinite(image.Width) ? image.Width : source.Width),
                    Attr("height", double.IsFinite(image.Height) ? image.Height : source.Height),
                    new XAttribute("description", image.ToolTip?.ToString() ?? ""),
                    new XAttribute("encoding", "base64-png"),
                    Convert.ToBase64String(buffer.ToArray()));
            }
            default:
                throw Unsupported(element?.GetType().Name ?? "objet vide");
        }
    }

    private static object[] TextElementAttributes(TextElement element) =>
    [
        new XAttribute("font-family", element.FontFamily.Source),
        Attr("font-size", element.FontSize),
        Attr("font-weight", element.FontWeight.ToOpenTypeWeight()),
        new XAttribute("font-style", element.FontStyle.ToString()),
        Attr("foreground", element.Foreground),
        Attr("background", element.Background)
    ];

    private static object[] InlineAttributes(Inline inline) =>
    [
        new XAttribute("decorations", string.Join(",",
            inline.TextDecorations?.Select(decoration => decoration.Location.ToString()) ?? []))
    ];

    private static FlowDocument ReadDocument(XElement element)
    {
        var document = new FlowDocument
        {
            PageWidth = ReadDouble(element, "page-width", 793.7),
            PageHeight = ReadDouble(element, "page-height", 1122.5),
            PagePadding = ReadThickness(element, "page-padding", new Thickness(96)),
            ColumnWidth = ReadDouble(element, "column-width", double.NaN),
            ColumnGap = ReadDouble(element, "column-gap", 0),
            FontFamily = new FontFamily((string?)element.Attribute("font-family") ?? "Segoe UI"),
            FontSize = ReadDouble(element, "font-size", 16),
            Foreground = Brushes.Black
        };
        foreach (var child in element.Elements())
            document.Blocks.Add(ReadBlock(child));
        if (document.Blocks.Count == 0)
            document.Blocks.Add(new Paragraph());
        return document;
    }

    private static Block ReadBlock(XElement element)
    {
        switch (element.Name.LocalName)
        {
            case "paragraph":
            {
                var paragraph = new Paragraph
                {
                    TextAlignment = ReadEnum(element, "alignment", TextAlignment.Left),
                    Margin = ReadThickness(element, "margin", new Thickness(0, 0, 0, 8)),
                    TextIndent = ReadDouble(element, "text-indent", 0),
                    LineHeight = ReadDouble(element, "line-height", double.NaN),
                    KeepTogether = ReadBool(element, "keep-together"),
                    KeepWithNext = ReadBool(element, "keep-with-next"),
                    BreakPageBefore = ReadBool(element, "break-page-before"),
                    Tag = (string?)element.Attribute("style")
                };
                ApplyTextElementAttributes(paragraph, element);
                foreach (var child in element.Elements())
                    paragraph.Inlines.Add(ReadInline(child));
                return paragraph;
            }
            case "section":
            {
                var section = new Section
                {
                    Margin = ReadThickness(element, "margin", new Thickness(0)),
                    BreakPageBefore = ReadBool(element, "break-page-before")
                };
                ApplyTextElementAttributes(section, element);
                foreach (var child in element.Elements())
                    section.Blocks.Add(ReadBlock(child));
                return section;
            }
            case "list":
            {
                var list = new List
                {
                    MarkerStyle = ReadEnum(element, "marker-style", TextMarkerStyle.Disc),
                    StartIndex = ReadInt(element, "start-index", 1),
                    MarkerOffset = ReadDouble(element, "marker-offset", 0),
                    Padding = ReadThickness(element, "padding", new Thickness(0)),
                    Margin = ReadThickness(element, "margin", new Thickness(0))
                };
                ApplyTextElementAttributes(list, element);
                foreach (var itemElement in element.Elements("item"))
                {
                    var item = new ListItem();
                    foreach (var child in itemElement.Elements())
                        item.Blocks.Add(ReadBlock(child));
                    list.ListItems.Add(item);
                }
                return list;
            }
            case "table":
            {
                var table = new Table
                {
                    CellSpacing = ReadDouble(element, "cell-spacing", 0),
                    BorderThickness = ReadThickness(element, "border-thickness", new Thickness(0)),
                    BorderBrush = ReadBrush(element, "border-brush", Brushes.Gray),
                    Padding = ReadThickness(element, "padding", new Thickness(0)),
                    Margin = ReadThickness(element, "margin", new Thickness(0))
                };
                foreach (var column in element.Elements("column"))
                    table.Columns.Add(new TableColumn
                    {
                        Width = new GridLength(
                            ReadDouble(column, "width", 1),
                            ReadEnum(column, "width-unit", GridUnitType.Auto))
                    });
                foreach (var groupElement in element.Elements("row-group"))
                {
                    var group = new TableRowGroup();
                    foreach (var rowElement in groupElement.Elements("row"))
                    {
                        var row = new TableRow();
                        foreach (var cellElement in rowElement.Elements("cell"))
                        {
                            var cell = new TableCell
                            {
                                ColumnSpan = ReadInt(cellElement, "column-span", 1),
                                RowSpan = ReadInt(cellElement, "row-span", 1),
                                BorderThickness = ReadThickness(cellElement, "border-thickness", new Thickness(.5)),
                                BorderBrush = ReadBrush(cellElement, "border-brush", Brushes.Gray),
                                Padding = ReadThickness(cellElement, "padding", new Thickness(0)),
                                TextAlignment = ReadEnum(cellElement, "alignment", TextAlignment.Left)
                            };
                            ApplyTextElementAttributes(cell, cellElement);
                            foreach (var child in cellElement.Elements())
                                cell.Blocks.Add(ReadBlock(child));
                            row.Cells.Add(cell);
                        }
                        group.Rows.Add(row);
                    }
                    table.RowGroups.Add(group);
                }
                return table;
            }
            case "block-object":
                return new BlockUIContainer(ReadObject(element.Elements().Single()));
            default:
                throw new InvalidDataException($"Le bloc « {element.Name.LocalName} » n’est pas reconnu par SchoolDesk Markup.");
        }
    }

    private static Inline ReadInline(XElement element)
    {
        var inline = element.Name.LocalName switch
        {
            "text" => new Run(element.Value),
            "line-break" => new LineBreak(),
            "bold" => ReadSpan(element, new Bold()),
            "italic" => ReadSpan(element, new Italic()),
            "underline" => ReadSpan(element, new Underline()),
            "span" => ReadSpan(element, new Span()),
            "link" => ReadLink(element),
            "inline-object" => ReadInlineObject(element),
            _ => throw new InvalidDataException($"L’élément « {element.Name.LocalName} » n’est pas reconnu par SchoolDesk Markup.")
        };
        ApplyTextElementAttributes(inline, element);
        ApplyInlineAttributes(inline, element);
        return inline;
    }

    private static Span ReadSpan(XElement element, Span span)
    {
        foreach (var child in element.Elements())
            span.Inlines.Add(ReadInline(child));
        return span;
    }

    private static Hyperlink ReadLink(XElement element)
    {
        var hyperlink = new Hyperlink();
        if (Uri.TryCreate((string?)element.Attribute("target"), UriKind.RelativeOrAbsolute, out var target))
            hyperlink.NavigateUri = target;
        foreach (var child in element.Elements())
            hyperlink.Inlines.Add(ReadInline(child));
        return hyperlink;
    }

    private static Inline ReadInlineObject(XElement element)
    {
        var child = ReadObject(element.Elements().Single());
        return new InlineUIContainer(child)
        {
            BaselineAlignment = ReadEnum(element, "baseline", BaselineAlignment.Center)
        };
    }

    private static UIElement ReadObject(XElement element)
    {
        switch (element.Name.LocalName)
        {
            case "equation":
                return new EquationInlineElement((string?)element.Attribute("formula") ?? element.Value);
            case "shape":
                return new DocxShapeElement(
                    (string?)element.Attribute("preset") ?? "rectangle",
                    ReadDouble(element, "width", 150),
                    ReadDouble(element, "height", 66),
                    ReadColor(element, "fill", Color.FromRgb(62, 53, 89)),
                    ReadColor(element, "stroke", Color.FromRgb(167, 139, 250)),
                    ReadDouble(element, "stroke-width", 2));
            case "image":
            {
                if ((string?)element.Attribute("encoding") != "base64-png")
                    throw new InvalidDataException("L’encodage d’image du document SchoolDesk n’est pas reconnu.");
                byte[] bytes;
                try
                {
                    bytes = Convert.FromBase64String(element.Value);
                }
                catch (FormatException exception)
                {
                    throw new InvalidDataException("Les données d’image du document sont invalides.", exception);
                }
                if (bytes.LongLength > MaximumImageBytes)
                    throw new InvalidDataException("Une image dépasse la taille maximale du format SchoolDesk.");
                if (bytes.Length < 24 ||
                    !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                    throw new InvalidDataException("L’image intégrée n’est pas un PNG valide.");
                var pixelWidth = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
                var pixelHeight = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
                if (pixelWidth <= 0 || pixelHeight <= 0 || (long)pixelWidth * pixelHeight > 50_000_000)
                    throw new InvalidDataException("Les dimensions de l’image intégrée dépassent la limite prise en charge.");
                var bitmap = new BitmapImage();
                using (var stream = new MemoryStream(bytes, writable: false))
                {
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                }
                bitmap.Freeze();
                var image = new Image
                {
                    Source = bitmap,
                    Width = ReadDouble(element, "width", bitmap.Width),
                    Height = ReadDouble(element, "height", bitmap.Height),
                    Stretch = Stretch.Uniform,
                    ToolTip = (string?)element.Attribute("description")
                };
                AutomationProperties.SetName(image, image.ToolTip?.ToString() ?? "Image du document");
                return image;
            }
            default:
                throw new InvalidDataException($"L’objet « {element.Name.LocalName} » n’est pas reconnu par SchoolDesk Markup.");
        }
    }

    private static void ApplyTextElementAttributes(TextElement target, XElement element)
    {
        if (element.Attribute("font-family") is { } family)
            target.FontFamily = new FontFamily(family.Value);
        if (element.Attribute("font-size") is not null)
            target.FontSize = ReadDouble(element, "font-size", target.FontSize);
        if (element.Attribute("font-weight") is not null)
            target.FontWeight = FontWeight.FromOpenTypeWeight(ReadInt(element, "font-weight", 400));
        if (element.Attribute("font-style") is { } fontStyle)
            target.FontStyle = fontStyle.Value switch
            {
                "Italic" => FontStyles.Italic,
                "Oblique" => FontStyles.Oblique,
                _ => FontStyles.Normal
            };
        target.Foreground = ReadBrush(element, "foreground", target.Foreground);
        target.Background = ReadBrush(element, "background", target.Background);
    }

    private static void ApplyInlineAttributes(Inline inline, XElement element)
    {
        if (element.Attribute("decorations") is not { } decorations)
            return;
        var values = decorations.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var collection = new TextDecorationCollection();
        foreach (var value in values)
        {
            if (Enum.TryParse<TextDecorationLocation>(value, out var location))
                collection.Add(location switch
                {
                    TextDecorationLocation.Underline => TextDecorations.Underline[0],
                    TextDecorationLocation.Strikethrough => TextDecorations.Strikethrough[0],
                    TextDecorationLocation.OverLine => TextDecorations.OverLine[0],
                    TextDecorationLocation.Baseline => TextDecorations.Baseline[0],
                    _ => throw new InvalidDataException($"La décoration « {value} » n’est pas prise en charge.")
                });
            else
                throw new InvalidDataException($"La décoration « {value} » n’est pas reconnue.");
        }
        inline.TextDecorations = collection;
    }

    private static object Attr(string name, double value) =>
        new XAttribute(name, value.ToString("R", CultureInfo.InvariantCulture));

    private static object Attr(string name, int value) =>
        new XAttribute(name, value.ToString(CultureInfo.InvariantCulture));

    private static object Attr(string name, Thickness value) =>
        new XAttribute(name, string.Join(" ",
            value.Left.ToString("R", CultureInfo.InvariantCulture),
            value.Top.ToString("R", CultureInfo.InvariantCulture),
            value.Right.ToString("R", CultureInfo.InvariantCulture),
            value.Bottom.ToString("R", CultureInfo.InvariantCulture)));

    private static object Attr(string name, Brush? value)
    {
        if (value is null) return new XAttribute(name, "Transparent");
        if (value is not SolidColorBrush solid)
            throw Unsupported("pinceau non uni");
        return new XAttribute(name, solid.Color.ToString());
    }

    private static double ReadDouble(XElement element, string name, double fallback)
    {
        var attribute = element.Attribute(name);
        if (attribute is null)
            return fallback;
        if (!double.TryParse(attribute.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            (!double.IsFinite(value) && !double.IsNaN(value)))
            throw new InvalidDataException($"La valeur « {attribute.Value} » de l’attribut « {name} » est invalide.");
        return value;
    }

    private static int ReadInt(XElement element, string name, int fallback)
    {
        var attribute = element.Attribute(name);
        if (attribute is null)
            return fallback;
        if (!int.TryParse(attribute.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException($"La valeur « {attribute.Value} » de l’attribut « {name} » est invalide.");
        return value;
    }

    private static bool ReadBool(XElement element, string name)
    {
        var attribute = element.Attribute(name);
        if (attribute is null)
            return false;
        if (!bool.TryParse(attribute.Value, out var value))
            throw new InvalidDataException($"La valeur « {attribute.Value} » de l’attribut « {name} » est invalide.");
        return value;
    }

    private static T ReadEnum<T>(XElement element, string name, T fallback) where T : struct, Enum
    {
        var attribute = element.Attribute(name);
        if (attribute is null)
            return fallback;
        if (!Enum.TryParse(attribute.Value, ignoreCase: true, out T value) || !Enum.IsDefined(value))
            throw new InvalidDataException($"La valeur « {attribute.Value} » de l’attribut « {name} » n’est pas reconnue.");
        return value;
    }

    private static Thickness ReadThickness(XElement element, string name, Thickness fallback)
    {
        var parts = ((string?)element.Attribute(name))?.Split(
            [' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts is null || parts.Length is not (1 or 4) ||
            parts.Any(part => !double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out _)))
            return fallback;
        var values = parts.Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return values.Length == 1
            ? new Thickness(values[0])
            : new Thickness(values[0], values[1], values[2], values[3]);
    }

    private static Brush ReadBrush(XElement element, string name, Brush fallback)
    {
        if (element.Attribute(name) is not { } attribute)
            return fallback;
        try
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(attribute.Value));
            brush.Freeze();
            return brush;
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException($"La couleur « {attribute.Value} » du document est invalide.", exception);
        }
    }

    private static Color ReadColor(XElement element, string name, Color fallback)
    {
        var brush = ReadBrush(element, name, new SolidColorBrush(fallback));
        return brush is SolidColorBrush solid ? solid.Color : fallback;
    }

    private static InvalidDataException Unsupported(string type) =>
        new($"Le contenu « {type} » ne peut pas être enregistré dans SchoolDesk Markup.");
}

public sealed record SdeskDocument(FlowDocument Document, string Title, string Subject, string Category);
