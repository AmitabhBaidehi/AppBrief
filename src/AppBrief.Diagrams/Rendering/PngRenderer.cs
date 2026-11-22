using AppBrief.Diagrams.Scene;
using AppBrief.Diagrams.Styling;
using SkiaSharp;

namespace AppBrief.Diagrams.Rendering;

/// <summary>
/// Raster PNG renderer converting the exact same DiagramScene into high-resolution PNG bytes (FR-DGM-03).
/// </summary>
public sealed class PngRenderer
{
    private readonly DiagramTheme _theme;

    public PngRenderer(DiagramTheme? theme = null)
    {
        _theme = theme ?? DiagramTheme.Default;
    }

    public byte[] Render(DiagramScene scene, double scale = 2.0)
    {
        ArgumentNullException.ThrowIfNull(scene);

        int imgWidth = (int)Math.Ceiling(scene.TotalWidth * scale);
        int imgHeight = (int)Math.Ceiling(scene.TotalHeight * scale);

        var info = new SKImageInfo(imgWidth, imgHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;

        canvas.Scale((float)scale);

        // Background
        using (var bgPaint = new SKPaint { Color = SKColor.Parse(_theme.BackgroundCream) })
        {
            canvas.DrawRect(0, 0, (float)scene.TotalWidth, (float)scene.TotalHeight, bgPaint);
        }

        // Header Title and Caption
        using (var titlePaint = new SKPaint
        {
            Color = SKColor.Parse(_theme.ForestHeader),
            IsAntialias = true,
            TextSize = (float)_theme.TitleFontSizePt * 1.333f,
            Typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold)
        })
        {
            canvas.DrawText(scene.Title, 32f, 40f, titlePaint);
        }

        if (!string.IsNullOrWhiteSpace(scene.Caption))
        {
            using var captionPaint = new SKPaint
            {
                Color = SKColor.Parse(_theme.TextMuted),
                IsAntialias = true,
                TextSize = (float)_theme.CaptionFontSizePt * 1.333f,
                Typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Normal)
            };
            canvas.DrawText(scene.Caption, 32f, 60f, captionPaint);
        }

        // Draw Groups first (containers)
        if (scene.Groups != null)
        {
            foreach (var group in scene.Groups)
            {
                DrawGroup(canvas, group);
            }
        }

        // Draw Shapes
        foreach (var shape in scene.Shapes)
        {
            DrawShape(canvas, shape);
        }

        // Draw Connectors
        foreach (var conn in scene.Connectors)
        {
            DrawConnector(canvas, conn);
        }

        // Draw Legend
        foreach (var legend in scene.LegendShapes)
        {
            DrawShape(canvas, legend);
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private void DrawShape(SKCanvas canvas, SceneShape shape)
    {
        var rect = new SKRect((float)shape.X, (float)shape.Y, (float)(shape.X + shape.Width), (float)(shape.Y + shape.Height));

        using (var fillPaint = new SKPaint
        {
            Color = SKColor.Parse(shape.FillHex),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rect, (float)shape.CornerRadius, (float)shape.CornerRadius, fillPaint);
        }

        using (var borderPaint = new SKPaint
        {
            Color = SKColor.Parse(shape.BorderHex),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rect, (float)shape.CornerRadius, (float)shape.CornerRadius, borderPaint);
        }

        // Draw text runs
        foreach (var text in shape.TextRuns)
        {
            using var textPaint = new SKPaint
            {
                Color = SKColor.Parse(text.ColorHex),
                IsAntialias = true,
                TextSize = (float)text.FontSizePt * 1.333f,
                Typeface = SKTypeface.FromFamilyName("Inter", text.IsBold ? SKFontStyle.Bold : SKFontStyle.Normal)
            };
            canvas.DrawText(text.Text, (float)text.X, (float)text.Y, textPaint);
        }
    }

    private void DrawGroup(SKCanvas canvas, SceneShape group)
    {
        var rect = new SKRect((float)group.X, (float)group.Y, (float)(group.X + group.Width), (float)(group.Y + group.Height));

        using (var fillPaint = new SKPaint
        {
            Color = SKColor.Parse(group.FillHex),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rect, (float)group.CornerRadius, (float)group.CornerRadius, fillPaint);
        }

        using (var borderPaint = new SKPaint
        {
            Color = SKColor.Parse(group.BorderHex),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            IsAntialias = true
        })
        {
            canvas.DrawRoundRect(rect, (float)group.CornerRadius, (float)group.CornerRadius, borderPaint);
        }

        foreach (var text in group.TextRuns)
        {
            using var textPaint = new SKPaint
            {
                Color = SKColor.Parse(text.ColorHex),
                IsAntialias = true,
                TextSize = (float)text.FontSizePt * 1.333f,
                Typeface = SKTypeface.FromFamilyName("Inter", SKFontStyle.Bold)
            };
            canvas.DrawText(text.Text, (float)text.X, (float)text.Y, textPaint);
        }
    }

    private void DrawConnector(SKCanvas canvas, SceneConnector conn)
    {
        if (conn.Points.Count < 2) return;

        using var path = new SKPath();
        path.MoveTo((float)conn.Points[0].X, (float)conn.Points[0].Y);
        for (int i = 1; i < conn.Points.Count; i++)
        {
            path.LineTo((float)conn.Points[i].X, (float)conn.Points[i].Y);
        }

        using var strokePaint = new SKPaint
        {
            Color = SKColor.Parse(conn.StrokeHex),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1.5f,
            IsAntialias = true
        };

        if (conn.IsDashed)
        {
            strokePaint.PathEffect = SKPathEffect.CreateDash(new float[] { 5, 3 }, 0);
        }

        canvas.DrawPath(path, strokePaint);

        // Draw Arrowhead at final segment
        var pPrev = conn.Points[^2];
        var pEnd = conn.Points[^1];
        DrawArrowHead(canvas, pPrev, pEnd, conn.StrokeHex);

        if (conn.Label != null)
        {
            if (conn.Label.IsPadded)
            {
                double measuredW = conn.Label.MeasuredWidth > 0 ? conn.Label.MeasuredWidth : (conn.Label.Text.Length * 6.5);
                double padMarginX = 3.0;
                double padMarginY = 2.0;
                double padW = measuredW + (padMarginX * 2.0);
                double padH = (conn.Label.FontSizePt * 1.25) + (padMarginY * 2.0);
                double padX = conn.Label.X - (measuredW / 2.0) - padMarginX;
                double padY = conn.Label.Y - (conn.Label.FontSizePt * 0.9) - padMarginY;

                using var padPaint = new SKPaint
                {
                    Color = SKColor.Parse(_theme.PaperContent),
                    Style = SKPaintStyle.Fill,
                    IsAntialias = true
                };
                canvas.DrawRoundRect(new SKRect((float)padX, (float)padY, (float)(padX + padW), (float)(padY + padH)), 2.0f, 2.0f, padPaint);
            }

            using var labelPaint = new SKPaint
            {
                Color = SKColor.Parse(conn.Label.ColorHex),
                IsAntialias = true,
                TextSize = (float)conn.Label.FontSizePt * 1.333f,
                TextAlign = SKTextAlign.Center,
                Typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Normal)
            };
            canvas.DrawText(conn.Label.Text, (float)conn.Label.X, (float)conn.Label.Y, labelPaint);
        }
    }

    private static void DrawArrowHead(SKCanvas canvas, (double X, double Y) from, (double X, double Y) to, string colorHex)
    {
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.1) return;

        double ux = dx / length;
        double uy = dy / length;
        double vx = -uy;
        double vy = ux;

        double arrowSize = 6.0;
        float x1 = (float)(to.X - arrowSize * ux + arrowSize * 0.5 * vx);
        float y1 = (float)(to.Y - arrowSize * uy + arrowSize * 0.5 * vy);
        float x2 = (float)(to.X - arrowSize * ux - arrowSize * 0.5 * vx);
        float y2 = (float)(to.Y - arrowSize * uy - arrowSize * 0.5 * vy);

        using var arrowPath = new SKPath();
        arrowPath.MoveTo((float)to.X, (float)to.Y);
        arrowPath.LineTo(x1, y1);
        arrowPath.LineTo(x2, y2);
        arrowPath.Close();

        using var arrowPaint = new SKPaint
        {
            Color = SKColor.Parse(colorHex),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };
        canvas.DrawPath(arrowPath, arrowPaint);
    }
}
