# SchoolDesk Markup (`.sdesk`)

SchoolDesk saves editable documents in its own UTF-8 XML format. Files are plain text: metadata, document structure, and formatting can be inspected with a text editor. Images are embedded as Base64 PNG data, so a document has no companion asset folder.

## Syntax

Every file has a versioned root, descriptive metadata, and a flow-document body:

```xml
<?xml version="1.0" encoding="utf-8"?>
<!-- SchoolDesk Markup v1 -->
<schooldesk-document version="1" title="Notes de cours"
                     subject="Mathématiques" category="Cours">
  <body>
    <flow-document page-width="793.7" page-height="1122.5"
                   page-padding="48 56 48 56" font-family="Segoe UI" font-size="16">
      <paragraph style="Heading1" alignment="Left" margin="0 18 0 9">
        <text font-family="Segoe UI" font-size="32" font-weight="700"
              font-style="Normal" foreground="#FF000000" background="#00FFFFFF"
              decorations="">Fractions</text>
      </paragraph>
      <paragraph style="Normal">
        <text>Une fraction : </text>
        <inline-object baseline="Center">
          <equation formula="\frac{a}{b}" />
        </inline-object>
      </paragraph>
    </flow-document>
  </body>
</schooldesk-document>
```

### Elements

- `<flow-document>` stores page width, height, margins, and the document's default typeface; these settings are used by the editor's page-layout controls.
- `<paragraph>` carries a block style, alignment, spacing, page-break behavior, and inline content. Built-in styles are `Normal`, `Title`, `Heading1`, `Heading2`, and `Heading3`.
- `<text>` stores text and inline font, color, and decoration attributes. `<bold>`, `<italic>`, `<underline>`, `<span>`, and `<link target="…">` group inline content; `<line-break />` creates a line break.
- Paragraph and section `break-page-before` attributes preserve explicit page breaks.
- `<section>` and `<list><item>…</item></list>` represent collapsible heading sections and lists.
- `<table><column … /><row-group><row><cell>…</cell></row></row-group></table>` stores tables and their cell content.
- `<inline-object>` can contain an `<equation formula="…"/>`, a vector `<shape … />`, or an embedded `<image encoding="base64-png">…</image>`. `block-object` holds the same object types as a block.

Numbers use invariant decimal notation; thickness values are four space-separated sides in device-independent units. Colors use WPF hexadecimal color notation. Unknown versions or unsupported elements are rejected rather than silently discarded.

## Compatibility

New documents and all saves use `.sdesk`. An older `.docx` may be imported as source content; saving it creates a new `.sdesk` file and leaves the original Word file untouched.
