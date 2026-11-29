using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MD2RazorGenerator.Test.Fixtures.ComponentTypes;

public class TestCodeBlock : ComponentBase
{
    [Parameter] public string Code { get; set; } = "";

    [Parameter] public string Language { get; set; } = "";

    [Parameter] public string? Arguments { get; set; }

    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "test-code-block");
        builder.AddAttribute(1, "language", this.Language);
        builder.AddAttribute(2, "arguments", this.Arguments);
        builder.AddMultipleAttributes(3, this.AdditionalAttributes);
        builder.AddContent(4, this.Code);
        builder.CloseElement();
    }
}
