using System.Text;
using System.Windows.Documents;

namespace SchoolDesk.Services;

public sealed record RichTextMatch(TextPointer Start, TextPointer End);

public static class RichTextSearchService
{
    public static IEnumerable<Paragraph> EnumerateParagraphs(FlowDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return EnumerateParagraphs(document.Blocks);
    }

    public static IReadOnlyList<RichTextMatch> FindAll(
        FlowDocument document,
        string query,
        StringComparison comparison = StringComparison.CurrentCultureIgnoreCase)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(query);
        if (query.Length == 0)
            return [];

        var matches = new List<RichTextMatch>();
        foreach (var paragraph in EnumerateParagraphs(document))
        {
            var text = new StringBuilder();
            var starts = new List<TextPointer>();
            var ends = new List<TextPointer>();
            var pointer = paragraph.ContentStart;
            while (pointer.CompareTo(paragraph.ContentEnd) < 0)
            {
                if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
                {
                    var run = pointer.GetTextInRun(LogicalDirection.Forward);
                    for (var index = 0; index < run.Length; index++)
                    {
                        starts.Add(pointer.GetPositionAtOffset(index, LogicalDirection.Forward));
                        ends.Add(pointer.GetPositionAtOffset(index + 1, LogicalDirection.Forward));
                        text.Append(run[index]);
                    }
                }

                var next = pointer.GetNextContextPosition(LogicalDirection.Forward);
                if (next is null || next.CompareTo(pointer) <= 0)
                    break;
                pointer = next;
            }

            var source = text.ToString();
            var offset = 0;
            while ((offset = source.IndexOf(query, offset, comparison)) >= 0)
            {
                matches.Add(new RichTextMatch(starts[offset], ends[offset + query.Length - 1]));
                offset += query.Length;
            }
        }
        return matches;
    }

    private static IEnumerable<Paragraph> EnumerateParagraphs(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case Paragraph paragraph:
                    yield return paragraph;
                    break;
                case Section section:
                    foreach (var nested in EnumerateParagraphs(section.Blocks))
                        yield return nested;
                    break;
                case List list:
                    foreach (var item in list.ListItems)
                        foreach (var nested in EnumerateParagraphs(item.Blocks))
                            yield return nested;
                    break;
                case Table table:
                    foreach (var row in table.RowGroups.SelectMany(group => group.Rows))
                        foreach (var cell in row.Cells)
                            foreach (var nested in EnumerateParagraphs(cell.Blocks))
                                yield return nested;
                    break;
            }
        }
    }
}
