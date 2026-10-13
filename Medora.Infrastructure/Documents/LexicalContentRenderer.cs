using System.Text.Json;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Medora.Infrastructure.Documents;

/// <summary>
/// Desenha o corpo do prontuário no PDF. 
/// </summary>
internal static class LexicalContentRenderer
{
    private const int FormatBold = 1;
    private const int FormatItalic = 2;
    private const int FormatStrikethrough = 4;
    private const int FormatUnderline = 8;

    private const float IndentStep = 16f;
    private const float MarkerWidth = 18f;

    public static void Render(ColumnDescriptor column, string contentJson)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(contentJson);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException(
                "O conteúdo do prontuário não é um JSON válido; esperava-se o EditorState do Lexical.",
                nameof(contentJson), ex);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("root", out var root) ||
                root.ValueKind != JsonValueKind.Object)
                throw new ArgumentException(
                    "O conteúdo do prontuário não tem a chave \"root\": não é um EditorState do Lexical.",
                    nameof(contentJson));

            foreach (var block in Children(root))
                RenderBlock(column, block, depth: 0);
        }
    }

    private static void RenderBlock(ColumnDescriptor column, JsonElement node, int depth)
    {
        switch (TypeOf(node))
        {
            case "heading":
                RenderHeading(column, node, depth);
                break;

            case "list":
                RenderList(column, node, depth);
                break;

            default:
                RenderParagraph(column, node, depth);
                break;
        }
    }

    private static void RenderHeading(ColumnDescriptor column, JsonElement node, int depth)
    {
        var size = Tag(node) switch
        {
            "h1" => 15f,
            "h2" => 13f,
            _ => 11f
        };

        Indent(column, depth).PaddingTop(4).Text(text =>
        {
            text.DefaultTextStyle(style => style.FontSize(size).Bold());
            RenderInline(text, node);
        });
    }

    private static void RenderParagraph(ColumnDescriptor column, JsonElement node, int depth)
    {
        if (!Children(node).Any())
        {
            column.Item().Height(8);
            return;
        }

        Indent(column, depth).Text(text => RenderInline(text, node));
    }

    private static void RenderList(ColumnDescriptor column, JsonElement node, int depth)
    {
        var ordered = Property(node, "listType") == "number";
        var number = node.TryGetProperty("start", out var start) && start.ValueKind == JsonValueKind.Number
            ? start.GetInt32()
            : 1;

        foreach (var item in Children(node))
        {
            if (TypeOf(item) != "listitem")
            {
                RenderBlock(column, item, depth);
                continue;
            }

            var sublists = Children(item).Where(child => TypeOf(child) == "list").ToList();

            if (sublists.Count == Children(item).Count())
            {
                foreach (var sublist in sublists)
                    RenderList(column, sublist, depth + 1);

                continue;
            }

            var marker = ordered ? $"{number}." : "•";
            number++;

            Indent(column, depth).Row(row =>
            {
                row.ConstantItem(MarkerWidth).Text(marker);
                row.RelativeItem().Text(text => RenderInline(text, item));
            });

            foreach (var sublist in sublists)
                RenderList(column, sublist, depth + 1);
        }
    }

    private static void RenderInline(TextDescriptor text, JsonElement node)
    {
        foreach (var child in Children(node))
        {
            if (TypeOf(child) == "linebreak")
            {
                text.Line(string.Empty);
                continue;
            }

            if (TypeOf(child) != "text")
            {
                RenderInline(text, child);
                continue;
            }

            var content = Property(child, "text");
            if (string.IsNullOrEmpty(content))
                continue;

            var span = text.Span(content);
            var format = child.TryGetProperty("format", out var f) && f.ValueKind == JsonValueKind.Number
                ? f.GetInt32()
                : 0;

            if ((format & FormatBold) != 0) span = span.Bold();
            if ((format & FormatItalic) != 0) span = span.Italic();
            if ((format & FormatUnderline) != 0) span = span.Underline();
            if ((format & FormatStrikethrough) != 0) span.Strikethrough();
        }
    }

    private static IContainer Indent(ColumnDescriptor column, int depth) =>
        depth == 0 ? column.Item() : column.Item().PaddingLeft(depth * IndentStep);

    private static IEnumerable<JsonElement> Children(JsonElement node) =>
        node.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array
            ? children.EnumerateArray()
            : [];

    private static string TypeOf(JsonElement node) => Property(node, "type");

    private static string Tag(JsonElement node) => Property(node, "tag");

    private static string Property(JsonElement node, string name) =>
        node.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
}
