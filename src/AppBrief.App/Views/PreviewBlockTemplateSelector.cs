using System.Windows;
using System.Windows.Controls;
using AppBrief.Documents.Preview;

namespace AppBrief.App.Views;

/// <summary>
/// Chooses the preview template for a block: cover, heading, table, caption or paragraph (FR-UI-03).
/// </summary>
public sealed class PreviewBlockTemplateSelector : DataTemplateSelector
{
    /// <summary>Gets or sets the cover template.</summary>
    public DataTemplate? CoverTemplate { get; set; }

    /// <summary>Gets or sets the heading template.</summary>
    public DataTemplate? HeadingTemplate { get; set; }

    /// <summary>Gets or sets the table template.</summary>
    public DataTemplate? TableTemplate { get; set; }

    /// <summary>Gets or sets the caption template.</summary>
    public DataTemplate? CaptionTemplate { get; set; }

    /// <summary>Gets or sets the paragraph template.</summary>
    public DataTemplate? ParagraphTemplate { get; set; }

    /// <inheritdoc />
    public override DataTemplate? SelectTemplate(object item, DependencyObject container) => item switch
    {
        PreviewBlock { Kind: "cover" } => CoverTemplate,
        PreviewBlock { Kind: "heading" } => HeadingTemplate,
        PreviewBlock { Kind: "table" } => TableTemplate,
        PreviewBlock { Kind: "caption" } => CaptionTemplate,
        _ => ParagraphTemplate
    };
}
