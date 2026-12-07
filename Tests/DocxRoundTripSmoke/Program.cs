using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using SchoolDesk.Controls;
using SchoolDesk.Models;
using SchoolDesk.Services;

namespace SchoolDesk.DocxRoundTripSmoke;

internal static class Program
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace M = "http://schemas.openxmlformats.org/officeDocument/2006/math";
    private static readonly XNamespace Wps = "http://schemas.microsoft.com/office/word/2010/wordprocessingShape";

    [STAThread]
    private static int Main()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Startup += async (_, _) =>
        {
            try
            {
                await VerifyRoundTripAsync();
                await VerifySdeskRoundTripAsync();
                VerifySchedulePersistence();
                VerifyGradePersistence();
                VerifyAppearancePersistence();
                VerifyDocumentStorageSettings();
                VerifyRichTextSearch();
                Console.WriteLine("SchoolDesk Markup, legacy DOCX, page layout, rich-text search, timetable, gradebook, and appearance smoke checks passed.");
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                Environment.ExitCode = 1;
            }
            finally
            {
                application.Shutdown();
            }
        };
        return application.Run();
    }

    private static void VerifySchedulePersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), $"SchoolDesk-schedule-{Guid.NewGuid():N}.json");
        var monday = new ScheduleEntry
        {
            Day = DayOfWeek.Monday,
            Week = "AB",
            Start = new TimeOnly(8, 10),
            End = new TimeOnly(9, 5),
            Title = "Chinois LV2",
            Room = "s.104",
            Teacher = "Tornier.Y",
            Kind = ScheduleKind.Lesson
        };
        var transitionLesson = new ScheduleEntry
        {
            Day = DayOfWeek.Monday,
            Week = "AB",
            Start = new TimeOnly(9, 10),
            End = new TimeOnly(10, 5),
            Title = "Technologie",
            Room = "s.T5 · Vilpois C",
            Kind = ScheduleKind.Lesson
        };
        try
        {
            ScheduleRepository.SaveEntries(path, [monday, transitionLesson]);
            var repository = new ScheduleRepository(path);
            Assert(repository.HasEntries && repository.ForDay(DayOfWeek.Monday, "A").Count == 2,
                "The schedule was not saved and reloaded.");
            Assert(repository.ForDay(DayOfWeek.Monday, "B").Count == 2,
                "An A/B shared lesson was not returned for both weeks.");
            var scheduler = new SchedulerService(repository, new WeekResolver());
            var result = scheduler.Evaluate(
                new DateTime(2026, 11, 16, 9, 7, 0),
                new WeekConfiguration { ReferenceDate = new DateOnly(2026, 11, 11), ReferenceWeek = "A" });
            Assert(result.State == ScheduleState.Transition && result.Remaining == TimeSpan.FromMinutes(3),
                "The five-minute between-class transition was not calculated.");

            var overlap = new ScheduleEntry
            {
                Day = DayOfWeek.Monday,
                Week = "A",
                Start = new TimeOnly(9, 0),
                End = new TimeOnly(9, 30),
                Title = "Chevauchement",
                Kind = ScheduleKind.Lesson
            };
            try
            {
                ScheduleRepository.SaveEntries(path, [monday, transitionLesson, overlap]);
                throw new InvalidDataException("A colliding timetable slot was accepted.");
            }
            catch (InvalidDataException exception) when (exception.Message.Contains("Chevauchement", StringComparison.Ordinal))
            {
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }
    }

    private static void VerifyGradePersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), $"SchoolDesk-grades-{Guid.NewGuid():N}.json");
        GradeEntry[] grades =
        [
            new GradeEntry
            {
                Subject = "Mathématiques",
                Title = "Contrôle",
                Score = 15,
                MaximumScore = 20,
                Coefficient = 1,
                Date = new DateTime(2026, 11, 12)
            },
            new GradeEntry
            {
                Subject = "Mathématiques",
                Title = "Exercices",
                Score = 8,
                MaximumScore = 10,
                Coefficient = 2,
                Date = new DateTime(2026, 11, 19)
            }
        ];
        try
        {
            var service = new GradeService(path);
            service.Save(grades);
            var restored = service.Load();
            Assert(restored.Count == 2, "The gradebook did not save and reload every grade.");
            Assert(Math.Abs(GradeService.CalculateAverage(restored)!.Value - (47d / 3d)) < 0.001,
                "The weighted grade average was calculated incorrectly.");

            try
            {
                service.Save([new GradeEntry
                {
                    Subject = "Mathématiques",
                    Title = "Note impossible",
                    Score = 21,
                    MaximumScore = 20,
                    Coefficient = 1
                }]);
                throw new InvalidDataException("A grade above its maximum score was accepted.");
            }
            catch (InvalidDataException exception) when (exception.Message.Contains("barème", StringComparison.Ordinal))
            {
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }
    }

    private static void VerifyAppearancePersistence()
    {
        var path = Path.Combine(Path.GetTempPath(), $"SchoolDesk-appearance-{Guid.NewGuid():N}.json");
        try
        {
            var service = new AppearanceService(path);
            service.Save(new AppearancePreferences { Theme = "Light", Accent = "Mint" });
            var loaded = new AppearanceService(path).Load();
            Assert(loaded.Theme == "Light" && loaded.Accent == "Mint",
                "The theme and accent preferences were not persisted.");
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }
    }

    private static void VerifyDocumentStorageSettings()
    {
        var root = Path.Combine(Path.GetTempPath(), $"SchoolDesk-documents-{Guid.NewGuid():N}");
        var settings = Path.Combine(Path.GetTempPath(), $"SchoolDesk-document-settings-{Guid.NewGuid():N}.json");
        try
        {
            var service = new DocumentService(settings);
            Assert(!service.IsConfigured, "An unconfigured document location was treated as configured.");
            try
            {
                _ = service.Root;
                throw new InvalidDataException("A missing document location silently selected a default.");
            }
            catch (InvalidOperationException exception) when (exception.Message.Contains("Choisis un dossier", StringComparison.Ordinal))
            {
            }

            service.ConfigureRoot(root);
            var restored = new DocumentService(settings);
            Assert(restored.IsConfigured && restored.Root == Path.GetFullPath(root),
                "The selected document location was not persisted.");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
            if (File.Exists(settings)) File.Delete(settings);
            if (File.Exists(settings + ".tmp")) File.Delete(settings + ".tmp");
        }
    }

    private static void VerifyRichTextSearch()
    {
        var document = new FlowDocument();
        var formatted = new Paragraph();
        formatted.Inlines.Add(new Run("School"));
        formatted.Inlines.Add(new Bold(new Run("Desk")));
        document.Blocks.Add(formatted);
        document.Blocks.Add(new Paragraph(new Run("schooldesk SchoolDesk")));

        var matches = RichTextSearchService.FindAll(document, "SchoolDesk");
        Assert(matches.Count == 3 &&
               matches.All(match => string.Equals(
                   new TextRange(match.Start, match.End).Text, "SchoolDesk", StringComparison.CurrentCultureIgnoreCase)),
            "Rich-text search did not find matches across formatting runs.");
        Assert(RichTextSearchService.FindAll(document, "SchoolDesk", StringComparison.CurrentCulture).Count == 2,
            "Case-sensitive rich-text search did not respect letter casing.");
        Assert(RichTextSearchService.FindAll(document, "").Count == 0,
            "An empty search query returned matches.");
    }

    private static async Task VerifyRoundTripAsync()
    {
        foreach (var name in new[]
        {
            "app-mark", "dashboard", "calendar", "document", "new-document", "open-folder", "save",
            "undo", "redo", "bold", "italic", "underline", "strike", "text-color", "highlight",
            "align-left", "align-center", "align-right", "align-justify", "list-bullets", "list-numbered",
            "image", "table", "shapes", "equation", "search", "delete", "grades", "notes", "settings",
            "chevron-left", "chevron-right", "panel-collapse", "panel-expand", "close", "minimize", "maximize"
        })
            _ = new SvgIcon { Icon = name };

        var firstPath = Path.Combine(Path.GetTempPath(), $"SchoolDesk-docx-{Guid.NewGuid():N}.docx");
        var secondPath = Path.Combine(Path.GetTempPath(), $"SchoolDesk-docx-roundtrip-{Guid.NewGuid():N}.docx");
        try
        {
            var document = new FlowDocument { PageWidth = 793.7, PageHeight = 1122.5, PagePadding = new Thickness(96) };
            document.Blocks.Add(new Paragraph(new Run("Document de test"))
            {
                Tag = "Title",
                FontSize = 40,
                FontWeight = FontWeights.Bold
            });
            document.Blocks.Add(new Paragraph(new Run("Titre de section"))
            {
                Tag = "Heading1",
                FontSize = 32,
                FontWeight = FontWeights.Bold
            });
            document.Blocks.Add(new Paragraph(new Run("Sous-section"))
            {
                Tag = "Heading2",
                FontSize = 26.67,
                FontWeight = FontWeights.Bold
            });
            document.Blocks.Add(new Paragraph(new Run("Petit titre"))
            {
                Tag = "Heading3",
                FontSize = 21.33,
                FontWeight = FontWeights.SemiBold
            });
            document.Blocks.Add(new Paragraph(new Run("Surlignage orange")
            {
                Background = new SolidColorBrush(Color.FromRgb(255, 165, 0)),
                FontSize = 16
            }));
            var imageParagraph = new Paragraph();
            imageParagraph.Inlines.Add(new InlineUIContainer(new Image
            {
                Source = CreateTestImage(),
                Width = 48,
                Height = 32,
                ToolTip = "Image de test"
            }));
            document.Blocks.Add(imageParagraph);
            var nativeObjectsParagraph = new Paragraph();
            nativeObjectsParagraph.Inlines.Add(new InlineUIContainer(new DocxShapeElement("ellipse")));
            nativeObjectsParagraph.Inlines.Add(new Run(" "));
            nativeObjectsParagraph.Inlines.Add(new InlineUIContainer(new EquationInlineElement("1/2+x^2+\\sqrt{y}")));
            document.Blocks.Add(nativeObjectsParagraph);
            document.Blocks.Add(CreateTestTable());

            var service = new DocxService();
            await service.ExportAsync(document, firstPath);
            VerifyPackage(firstPath, expectedImages: 1, expectedHeadings: ["Title", "Heading1", "Heading2", "Heading3"]);
            VerifyNativeObjects(firstPath);

            var imported = await service.ImportAsync(firstPath);
            Assert(!imported.ContainsUnsupportedImages, "An exported image was unexpectedly marked unsupported.");
            Assert(!imported.ContainsUnsupportedBlocks, "A supported document block was unexpectedly marked unsupported.");
            Assert(imported.Document.Blocks.OfType<Paragraph>().Any(paragraph => paragraph.Tag?.ToString() == "Title"),
                "The Title style was not retained.");
            Assert(imported.Document.Blocks.OfType<Paragraph>().Any(paragraph => paragraph.Tag?.ToString() == "Heading1"),
                "The Heading 1 style was not retained.");
            Assert(imported.Document.Blocks.OfType<Paragraph>().Any(paragraph => paragraph.Tag?.ToString() == "Heading2"),
                "The Heading 2 style was not retained.");
            Assert(imported.Document.Blocks.OfType<Paragraph>().Any(paragraph => paragraph.Tag?.ToString() == "Heading3"),
                "The Heading 3 style was not retained.");
            var highlighted = imported.Document.Blocks.OfType<Paragraph>()
                .SelectMany(paragraph => paragraph.Inlines)
                .OfType<Run>()
                .Single(run => run.Text == "Surlignage orange");
            Assert(highlighted.Background is SolidColorBrush { Color: var highlightColor } &&
                   highlightColor == Color.FromRgb(255, 165, 0),
                "The custom text highlight color was not retained.");
            Assert(imported.Document.Blocks.OfType<Paragraph>()
                .SelectMany(paragraph => paragraph.Inlines)
                .OfType<InlineUIContainer>()
                .Any(container => container.Child is Image { Source: BitmapSource }),
                "The embedded image was not imported.");
            var nativeInlines = imported.Document.Blocks.OfType<Paragraph>()
                .SelectMany(paragraph => paragraph.Inlines)
                .OfType<InlineUIContainer>()
                .ToList();
            Assert(nativeInlines.Any(container => container.Child is DocxShapeElement { Preset: "ellipse" }),
                "The native vector shape was not imported as an editable object.");
            var equation = nativeInlines.Select(container => container.Child)
                .OfType<EquationInlineElement>()
                .SingleOrDefault();
            Assert(equation is not null &&
                   equation.Formula.Contains("\\frac{1}{2}", StringComparison.Ordinal) &&
                   equation.Formula.Contains("x^{2}", StringComparison.Ordinal) &&
                   equation.Formula.Contains("\\sqrt{y}", StringComparison.Ordinal),
                "The structured fraction, exponent, or radical was not imported.");
            var table = imported.Document.Blocks.OfType<Table>().SingleOrDefault();
            Assert(table is not null && table.RowGroups[0].Rows.Count == 2 && table.RowGroups[0].Rows[0].Cells.Count == 2,
                "The simple table was not retained.");

            await service.ExportAsync(imported.Document, secondPath);
            VerifyPackage(secondPath, expectedImages: 1, expectedHeadings: ["Title", "Heading1", "Heading2", "Heading3"]);
            VerifyNativeObjects(secondPath);
        }
        finally
        {
            if (File.Exists(firstPath)) File.Delete(firstPath);
            if (File.Exists(secondPath)) File.Delete(secondPath);
        }
    }

    private static async Task VerifySdeskRoundTripAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"SchoolDesk-native-{Guid.NewGuid():N}.sdesk");
        try
        {
            var document = new FlowDocument
            {
                PageWidth = 1122.5,
                PageHeight = 793.7,
                PagePadding = new Thickness(48, 56, 48, 56)
            };
            document.Blocks.Add(new Paragraph(new Run("Document natif"))
            {
                Tag = "Title",
                FontSize = 40,
                FontWeight = FontWeights.Bold,
                BreakPageBefore = true
            });
            document.Blocks.Add(new Paragraph(new Run("Texte en gras")
            {
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.DarkBlue
            }));
            var objects = new Paragraph();
            objects.Inlines.Add(new InlineUIContainer(new Image
            {
                Source = CreateTestImage(),
                Width = 48,
                Height = 32,
                ToolTip = "Image intégrée"
            }));
            objects.Inlines.Add(new Run(" "));
            objects.Inlines.Add(new InlineUIContainer(new EquationInlineElement("\\frac{1}{2}+x^2")));
            objects.Inlines.Add(new Run(" "));
            objects.Inlines.Add(new InlineUIContainer(new DocxShapeElement("ellipse")));
            document.Blocks.Add(objects);
            var linkParagraph = new Paragraph();
            linkParagraph.Inlines.Add(new Hyperlink(new Run("SchoolDesk"))
            {
                NavigateUri = new Uri("https://schooldesk.example")
            });
            document.Blocks.Add(linkParagraph);
            document.Blocks.Add(CreateTestTable());

            var service = new SdeskFormatService();
            await service.ExportAsync(document, path, "Document natif", "Mathématiques", "Cours");

            var markup = XDocument.Load(path);
            Assert(markup.Root?.Name == "schooldesk-document" &&
                   (string?)markup.Root.Attribute("version") == "1" &&
                   (string?)markup.Root.Attribute("subject") == "Mathématiques",
                "The native SchoolDesk document header or metadata is missing.");
            Assert(markup.Descendants("paragraph").Any(paragraph =>
                       (string?)paragraph.Attribute("style") == "Title") &&
                   markup.Descendants("equation").Any(equation =>
                       (string?)equation.Attribute("formula") == "\\frac{1}{2}+x^2") &&
                   markup.Descendants("image").Any() &&
                   markup.Descendants("shape").Any() &&
                   markup.Descendants("table").Any(),
                "The native markup did not retain the document's structured content.");

            var imported = await service.ImportAsync(path);
            Assert(imported.Title == "Document natif" &&
                   imported.Subject == "Mathématiques" &&
                   imported.Category == "Cours",
                "The native document metadata did not survive a round trip.");
            Assert(imported.Document.Blocks.OfType<Paragraph>()
                    .Any(paragraph => paragraph.Tag?.ToString() == "Title" && paragraph.BreakPageBefore),
                "The native title style or page-break setting was not restored.");
            Assert(Math.Abs(imported.Document.PageWidth - 1122.5) < 0.1 &&
                   Math.Abs(imported.Document.PageHeight - 793.7) < 0.1 &&
                   imported.Document.PagePadding == new Thickness(48, 56, 48, 56),
                "The page layout settings did not survive a native round trip.");
            Assert(imported.Document.Blocks.OfType<Paragraph>()
                    .SelectMany(paragraph => paragraph.Inlines)
                    .OfType<Hyperlink>()
                    .Any(link => link.NavigateUri is { Scheme: "https", Host: "schooldesk.example" }),
                "The hyperlink did not survive a native round trip.");
            var nativeObjects = imported.Document.Blocks.OfType<Paragraph>()
                .SelectMany(paragraph => paragraph.Inlines)
                .OfType<InlineUIContainer>()
                .Select(container => container.Child)
                .ToList();
            Assert(nativeObjects.Any(child => child is Image { Source: BitmapSource, ToolTip: "Image intégrée" }) &&
                   nativeObjects.Any(child => child is EquationInlineElement { Formula: "\\frac{1}{2}+x^2" }) &&
                   nativeObjects.Any(child => child is DocxShapeElement { Preset: "ellipse" }),
                "The native image, equation, or vector shape was not restored.");
            Assert(imported.Document.Blocks.OfType<Table>().Single().RowGroups[0].Rows.Count == 2,
                "The native table was not restored.");

            await File.WriteAllTextAsync(path,
                "<schooldesk-document version=\"99\"><body><flow-document /></body></schooldesk-document>");
            try
            {
                await service.ImportAsync(path);
                throw new InvalidDataException("An unsupported native format version was accepted.");
            }
            catch (InvalidDataException exception) when (exception.Message.Contains("pas un document SchoolDesk", StringComparison.Ordinal))
            {
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }
    }

    private static void VerifyNativeObjects(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        using var stream = archive.GetEntry("word/document.xml")!.Open();
        var document = XDocument.Load(stream);
        var math = document.Descendants(M + "oMath").SingleOrDefault();
        Assert(math is not null &&
               math.Descendants(M + "f").Any() &&
               math.Descendants(M + "sSup").Any() &&
               math.Descendants(M + "rad").Any(),
            "The equation was not serialized as native OMML structures.");
        Assert(document.Descendants(Wps + "wsp").Any() &&
               document.Descendants(Wps + "wsp").Single().Descendants()
                   .Any(element => element.Name.LocalName == "prstGeom"),
            "The shape was not serialized as a native vector object.");
    }

    private static BitmapSource CreateTestImage()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
            context.DrawRectangle(Brushes.CornflowerBlue, null, new Rect(0, 0, 48, 32));
        var bitmap = new RenderTargetBitmap(48, 32, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static Table CreateTestTable()
    {
        var table = new Table { CellSpacing = 0 };
        table.Columns.Add(new TableColumn());
        table.Columns.Add(new TableColumn());
        var group = new TableRowGroup();
        for (var index = 0; index < 2; index++)
        {
            var row = new TableRow();
            for (var column = 0; column < 2; column++)
            {
                var cell = new TableCell
                {
                    Background = index == 0 ? new SolidColorBrush(Color.FromRgb(231, 237, 247)) : Brushes.White
                };
                cell.Blocks.Add(new Paragraph(new Run($"Cell {index}-{column}")));
                row.Cells.Add(cell);
            }
            group.Rows.Add(row);
        }
        table.RowGroups.Add(group);
        return table;
    }

    private static void VerifyPackage(string path, int expectedImages, IReadOnlyCollection<string> expectedHeadings)
    {
        using var zip = ZipFile.OpenRead(path);
        var documentEntry = zip.GetEntry("word/document.xml");
        var stylesEntry = zip.GetEntry("word/styles.xml");
        var relationshipsEntry = zip.GetEntry("word/_rels/document.xml.rels");
        Assert(documentEntry is not null && stylesEntry is not null && relationshipsEntry is not null,
            "The DOCX package is missing its document, styles, or relationship part.");

        using var documentStream = documentEntry!.Open();
        var document = XDocument.Load(documentStream);
        var styles = XDocument.Load(stylesEntry!.Open());
        var relationships = XDocument.Load(relationshipsEntry!.Open());
        var imageParts = zip.Entries.Count(entry => entry.FullName.StartsWith("word/media/", StringComparison.Ordinal));
        Assert(imageParts == expectedImages, $"Expected {expectedImages} embedded image(s), found {imageParts}.");
        Assert(document.Descendants(W + "tbl").Any(), "The DOCX has no table.");
        Assert(document.Descendants(W + "pgSz").Any(size =>
            (string?)size.Attribute(W + "w") == "11906" && (string?)size.Attribute(W + "h") == "16838"),
            "The document is not using the expected A4 page size.");
        foreach (var heading in expectedHeadings)
        {
            Assert(styles.Descendants(W + "style").Any(style => (string?)style.Attribute(W + "styleId") == heading),
                $"The Word style {heading} is missing.");
            Assert(document.Descendants(W + "pStyle").Any(style => (string?)style.Attribute(W + "val") == heading),
                $"The document does not use the {heading} style.");
        }
        Assert(relationships.Descendants().Count(relationship =>
            ((string?)relationship.Attribute("Type"))?.EndsWith("/image", StringComparison.Ordinal) == true) == expectedImages,
            "Image relationships do not match the embedded media.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidDataException(message);
    }
}
