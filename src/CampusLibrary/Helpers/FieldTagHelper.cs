using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CampusLibrary.Helpers;

/// <summary>
/// &lt;field for="Title" label="Title" /&gt; renders a label, the input, a hint and the validation message
/// (from the server-side model validation). Types: text, email, password, number, url, search, color, textarea, select.
/// </summary>
[HtmlTargetElement("field", Attributes = "for")]
public class FieldTagHelper : TagHelper
{
    [HtmlAttributeName("for")] public ModelExpression For { get; set; } = null!;
    [HtmlAttributeName("label")] public string Label { get; set; } = "";
    [HtmlAttributeName("type")] public string Type { get; set; } = "text";
    [HtmlAttributeName("hint")] public string? Hint { get; set; }
    [HtmlAttributeName("placeholder")] public string? Placeholder { get; set; }
    [HtmlAttributeName("autocomplete")] public string? Autocomplete { get; set; }
    [HtmlAttributeName("rows")] public int Rows { get; set; } = 4;
    [HtmlAttributeName("min")] public string? Min { get; set; }
    [HtmlAttributeName("max")] public string? Max { get; set; }
    [HtmlAttributeName("required")] public bool Required { get; set; }
    [HtmlAttributeName("items")] public IEnumerable<SelectListItem>? Items { get; set; }

    [ViewContext, HtmlAttributeNotBound] public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var enc = HtmlEncoder.Default;
        var name = For.Name;
        var id = name.Replace('.', '_');
        ViewContext.ViewData.ModelState.TryGetValue(name, out var entry);
        var error = entry?.Errors.FirstOrDefault()?.ErrorMessage;
        var value = Type == "password" ? "" : entry?.AttemptedValue ?? For.Model?.ToString() ?? "";

        var h = new System.Text.StringBuilder();
        h.Append("<div class=\"field").Append(error != null ? " has-error" : "").Append("\">");
        h.Append("<label for=\"").Append(enc.Encode(id)).Append("\">").Append(enc.Encode(Label));
        if (Required) h.Append("<span class=\"req\" title=\"required\">*</span>");
        h.Append("</label>");

        var req = Required ? " required" : "";
        switch (Type)
        {
            case "textarea":
                h.Append($"<textarea id=\"{enc.Encode(id)}\" name=\"{enc.Encode(name)}\" rows=\"{Rows}\" placeholder=\"{enc.Encode(Placeholder ?? "")}\"{req}>")
                 .Append(enc.Encode(value)).Append("</textarea>");
                break;
            case "select":
                h.Append($"<select id=\"{enc.Encode(id)}\" name=\"{enc.Encode(name)}\"{req}>");
                var none = value == "" || value == "0";
                h.Append("<option value=\"\"").Append(none ? " selected" : "").Append(">Choose...</option>");
                foreach (var item in Items ?? Enumerable.Empty<SelectListItem>())
                {
                    var selected = !none && item.Value == value ? " selected" : "";
                    h.Append($"<option value=\"{enc.Encode(item.Value ?? "")}\"{selected}>{enc.Encode(item.Text)}</option>");
                }
                h.Append("</select>");
                break;
            default:
                h.Append($"<input id=\"{enc.Encode(id)}\" name=\"{enc.Encode(name)}\" type=\"{enc.Encode(Type)}\" value=\"{enc.Encode(value)}\"");
                if (Placeholder != null) h.Append($" placeholder=\"{enc.Encode(Placeholder)}\"");
                h.Append($" autocomplete=\"{enc.Encode(Autocomplete ?? "off")}\"");
                if (Min != null) h.Append($" min=\"{enc.Encode(Min)}\"");
                if (Max != null) h.Append($" max=\"{enc.Encode(Max)}\"");
                if (Type == "color") h.Append(" class=\"color-input\"");
                h.Append(req).Append(">");
                break;
        }

        if (error != null) h.Append("<p class=\"err\" role=\"alert\">").Append(enc.Encode(error)).Append("</p>");
        else if (!string.IsNullOrEmpty(Hint)) h.Append("<p class=\"hint\">").Append(enc.Encode(Hint)).Append("</p>");
        h.Append("</div>");

        output.TagName = null;
        output.Content.SetHtmlContent(h.ToString());
    }
}
