using System.Text;
using Markdig;
using Markdig.Extensions.CustomContainers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace Toolbelt.Blazor.MD2Razor.Internals;

/// <summary>
/// Writes the body of the BuildRenderTree method that renders code blocks with the specified component.
/// </summary>
internal class CodeBlockComponentWriter
{
    private readonly MarkdownPipeline _pipeline;

    private readonly string _componentType;

    /// <summary>
    /// The code blocks to render with the component.
    /// </summary>
    private readonly HashSet<CodeBlock> _targets = [];

    /// <summary>
    /// The container blocks that contain any of the target code blocks.
    /// </summary>
    private readonly HashSet<ContainerBlock> _ancestors = [];

    private readonly StringWriter _htmlWriter = new();

    private readonly HtmlRenderer _htmlRenderer;

    private readonly StringBuilder _sourceBuilder;

    private int _sequence;

    public CodeBlockComponentWriter(MarkdownPipeline pipeline, string componentType, MarkdownDocument markdownDoc, StringBuilder sourceBuilder, int sequence)
    {
        this._pipeline = pipeline;
        this._componentType = componentType;
        this._sourceBuilder = sourceBuilder;
        this._sequence = sequence;
        this._htmlRenderer = new HtmlRenderer(this._htmlWriter);
        pipeline.Setup(this._htmlRenderer);
        this.CollectTargets(markdownDoc);
    }

    /// <summary>
    /// Gets whether the document has any code block to render with the component.
    /// </summary>
    public bool HasTargets => this._targets.Count > 0;

    private void CollectTargets(MarkdownDocument markdownDoc)
    {
        foreach (var codeBlock in markdownDoc.Descendants<CodeBlock>())
        {
            if (!this.IsRenderedAsPreCode(codeBlock)) continue;

            var ancestors = new List<ContainerBlock>();
            var parent = codeBlock.Parent;
            while (parent is not null and not MarkdownDocument && TryGetElementName(parent, out _))
            {
                ancestors.Add(parent);
                parent = parent.Parent;
            }
            // A code block inside a container we cannot open as an element stays as Markdig renders it.
            if (parent is not MarkdownDocument) continue;

            this._targets.Add(codeBlock);
            foreach (var ancestor in ancestors) this._ancestors.Add(ancestor);
        }
    }

    /// <summary>
    /// Returns whether Markdig renders the code block as a plain "&lt;pre&gt;&lt;code&gt;" element.
    /// </summary>
    private bool IsRenderedAsPreCode(CodeBlock codeBlock)
    {
        // Diagram blocks such as mermaid are rendered differently, and they must not be replaced.
        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        this._pipeline.Setup(renderer);
        renderer.Render(codeBlock);
        return writer.ToString().TrimStart().StartsWith("<pre><code", StringComparison.Ordinal);
    }

    /// <summary>
    /// Writes the statements of the BuildRenderTree method body, and returns the next sequence number.
    /// </summary>
    public int Write(MarkdownDocument markdownDoc)
    {
        this.WriteChildren(markdownDoc);
        this.FlushMarkup();
        return this._sequence;
    }

    private void WriteChildren(ContainerBlock container)
    {
        foreach (var block in container)
        {
            if (block is CodeBlock codeBlock && this._targets.Contains(codeBlock))
            {
                this.FlushMarkup();
                this.WriteComponent(codeBlock);
            }
            else if (block is ContainerBlock childContainer && this._ancestors.Contains(childContainer))
            {
                this.FlushMarkup();
                this.WriteElement(childContainer);
            }
            else
            {
                this._htmlRenderer.Render(block);
            }
        }
    }

    private void WriteElement(ContainerBlock container)
    {
        TryGetElementName(container, out var elementName);
        this.AppendLine($"__builder.OpenElement({this._sequence++}, {ToLiteral(elementName)});");
        foreach (var attribute in GetElementAttributes(container))
        {
            this.AppendLine($"__builder.AddAttribute({this._sequence++}, {ToLiteral(attribute.Key)}, {ToLiteral(attribute.Value)});");
        }

        // Follow the paragraph handling of Markdig's list and quote renderers.
        var savedImplicitParagraph = this._htmlRenderer.ImplicitParagraph;
        if (container is ListItemBlock { Parent: ListBlock list }) this._htmlRenderer.ImplicitParagraph = !list.IsLoose;
        else if (container is QuoteBlock) this._htmlRenderer.ImplicitParagraph = false;

        this.WriteChildren(container);
        this.FlushMarkup();
        this._htmlRenderer.ImplicitParagraph = savedImplicitParagraph;

        this.AppendLine("__builder.CloseElement();");
    }

    private void WriteComponent(CodeBlock codeBlock)
    {
        var fencedCodeBlock = codeBlock as FencedCodeBlock;
        var language = fencedCodeBlock?.Info ?? "";
        var arguments = fencedCodeBlock?.Arguments ?? "";
        var code = codeBlock.Lines.ToString().Replace("\r\n", "\n").Replace('\r', '\n');
        var attributes = GetAttributes(codeBlock.TryGetAttributes(), excludeClass: language == "" ? null : "language-" + language);

        this.AppendLine($"__builder.OpenComponent<{this._componentType}>({this._sequence++});");
        this.AppendLine($"__builder.AddComponentParameter({this._sequence++}, nameof({this._componentType}.Code), {ToLiteral(code)});");
        this.AppendLine($"__builder.AddComponentParameter({this._sequence++}, nameof({this._componentType}.Language), {ToLiteral(language)});");
        if (arguments != "")
        {
            this.AppendLine($"__builder.AddComponentParameter({this._sequence++}, nameof({this._componentType}.Arguments), {ToLiteral(arguments)});");
        }
        if (attributes.Count > 0)
        {
            var entries = string.Join(", ", attributes.Select(a => $"[{ToLiteral(a.Key)}] = {ToLiteral(a.Value)}"));
            this.AppendLine($"__builder.AddComponentParameter({this._sequence++}, nameof({this._componentType}.AdditionalAttributes), new global::System.Collections.Generic.Dictionary<string, object> {{ {entries} }});");
        }
        this.AppendLine("__builder.CloseComponent();");
    }

    private void FlushMarkup()
    {
        var markup = this._htmlWriter.ToString();
        this._htmlWriter.GetStringBuilder().Clear();
        if (string.IsNullOrWhiteSpace(markup)) return;
        this.AppendLine($"__builder.AddMarkupContent({this._sequence++}, @\"{markup.Replace("\"", "\"\"")}\");");
    }

    private void AppendLine(string statement) => this._sourceBuilder.Append("        ").AppendLine(statement);

    /// <summary>
    /// Gets the element name that Markdig renders for the container block, for the containers this writer can open as an element.
    /// </summary>
    private static bool TryGetElementName(ContainerBlock container, out string elementName)
    {
        elementName = container switch
        {
            QuoteBlock => "blockquote",
            ListBlock list => list.IsOrdered ? "ol" : "ul",
            ListItemBlock => "li",
            CustomContainer => "div",
            _ => ""
        };
        return elementName != "";
    }

    private static List<KeyValuePair<string, string>> GetElementAttributes(ContainerBlock container)
    {
        var attributes = new List<KeyValuePair<string, string>>();
        // Same as Markdig's list renderer.
        if (container is ListBlock { IsOrdered: true } list)
        {
            if (list.BulletType != '1') attributes.Add(new("type", list.BulletType.ToString()));
            if (list.OrderedStart is not null && list.OrderedStart != "1") attributes.Add(new("start", list.OrderedStart));
        }
        attributes.AddRange(GetAttributes(container.TryGetAttributes(), excludeClass: null));
        return attributes;
    }

    /// <summary>
    /// Converts the Markdig attributes into name and value pairs, joining all classes into one "class" entry.
    /// </summary>
    private static List<KeyValuePair<string, string>> GetAttributes(HtmlAttributes? htmlAttributes, string? excludeClass)
    {
        var attributes = new List<KeyValuePair<string, string>>();
        if (htmlAttributes is null) return attributes;

        if (!string.IsNullOrEmpty(htmlAttributes.Id)) attributes.Add(new("id", htmlAttributes.Id!));

        var classes = (htmlAttributes.Classes ?? []).Where(c => c != excludeClass).ToList();
        var properties = htmlAttributes.Properties ?? [];
        // Markdig keeps {class="..."} apart from {.foo}, so merge them into one "class" entry.
        classes.AddRange(properties.Where(p => p.Key == "class" && !string.IsNullOrEmpty(p.Value)).Select(p => p.Value!));
        if (classes.Count > 0) attributes.Add(new("class", string.Join(" ", classes)));

        // Blazor drops attributes whose value is null, but Markdig renders them as name="".
        attributes.AddRange(properties.Where(p => p.Key != "class").Select(p => new KeyValuePair<string, string>(p.Key, p.Value ?? "")));
        return attributes;
    }

    /// <summary>
    /// Converts the text into a C# regular string literal.
    /// </summary>
    private static string ToLiteral(string text)
    {
        var builder = new StringBuilder(text.Length + 2);
        builder.Append('"');
        foreach (var c in text)
        {
            switch (c)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                case '\0': builder.Append("\\0"); break;
                default:
                    if (char.IsControl(c) || c == (char)0x2028 || c == (char)0x2029) builder.Append("\\u").Append(((int)c).ToString("x4"));
                    else builder.Append(c);
                    break;
            }
        }
        builder.Append('"');
        return builder.ToString();
    }
}
