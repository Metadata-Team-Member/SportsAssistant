using SportsAssist.Models;

namespace SportsAssist.Controls;

public class OvalSlotView
{
    public Player Player { get; set; } = new();
    public double NormX { get; set; } = 0.5;
    public double NormY { get; set; } = 0.5;
    public int QuartersPlayed { get; set; }
}

public class OvalFieldDrawable : IDrawable
{
    public List<OvalSlotView> Slots { get; set; } = new();
    public int? SelectedPlayerId { get; set; }
    public int? DraggingPlayerId { get; set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        float w = dirtyRect.Width;
        float h = dirtyRect.Height;
        if (w <= 10 || h <= 10) return;

        // Dark surround
        canvas.FillColor = Color.FromArgb("#0B1120");
        canvas.FillRectangle(dirtyRect);

        float padX = w * 0.055f;
        float padY = h * 0.05f;
        float ovalW = w - padX * 2f;
        float ovalH = h - padY * 2f;
        var ovalRect = new RectF(padX, padY, ovalW, ovalH);
        float cx = w / 2f;
        float cy = h / 2f;

        // Outer glow/border
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendEllipse(ovalRect);
        canvas.ClipPath(clipPath);

        // Striped mowed turf
        int stripes = 12;
        float stripeH = ovalH / stripes;
        for (int i = 0; i < stripes; i++)
        {
            canvas.FillColor = i % 2 == 0
                ? Color.FromArgb("#15803D")
                : Color.FromArgb("#166534");
            canvas.FillRectangle(padX, padY + i * stripeH, ovalW, stripeH + 1f);
        }

        // Field markings (crisp white)
        canvas.StrokeColor = Color.FromRgba(248, 250, 252, 210);
        canvas.StrokeSize = 2f;

        // Centre line
        canvas.DrawLine(padX, cy, padX + ovalW, cy);

        // Centre square
        float sqSize = Math.Min(ovalW, ovalH) * 0.30f;
        canvas.DrawRectangle(cx - sqSize / 2f, cy - sqSize / 2f, sqSize, sqSize);

        // Centre circle
        float cRad = Math.Min(ovalW, ovalH) * 0.075f;
        canvas.DrawCircle(cx, cy, cRad);

        // 50m / attacking arcs top & bottom
        float arcW = ovalW * 0.72f;
        float arcH = ovalH * 0.28f;
        canvas.DrawEllipse(cx - arcW / 2f, padY - arcH * 0.42f, arcW, arcH);
        canvas.DrawEllipse(cx - arcW / 2f, padY + ovalH - arcH * 0.58f, arcW, arcH);

        // Goal squares top & bottom
        float gsW = ovalW * 0.14f;
        float gsH = ovalH * 0.06f;
        canvas.DrawRectangle(cx - gsW / 2f, padY + 4f, gsW, gsH);
        canvas.DrawRectangle(cx - gsW / 2f, padY + ovalH - gsH - 4f, gsW, gsH);

        canvas.RestoreState();

        // Crisp oval boundary outline
        canvas.StrokeColor = Color.FromArgb("#F8FAFC");
        canvas.StrokeSize = 3f;
        canvas.DrawEllipse(ovalRect);

        // Orientation labels
        canvas.FontColor = Color.FromRgba(248, 250, 252, 185);
        canvas.FontSize = 11f;
        canvas.DrawString("▲ ATTACK", cx - 45, padY + 6, 90, 18, HorizontalAlignment.Center, VerticalAlignment.Center);
        canvas.DrawString("▼ DEFENCE", cx - 45, padY + ovalH - 24, 90, 18, HorizontalAlignment.Center, VerticalAlignment.Center);

        // Draw each player dot + FirstName L. pill
        foreach (var slot in Slots)
        {
            float px = (float)(slot.NormX * w);
            float py = (float)(slot.NormY * h);
            bool isSelected = SelectedPlayerId == slot.Player.Id;
            bool isDragging = DraggingPlayerId == slot.Player.Id;

            float radius = isDragging ? 22f : 19f;

            // Drop shadow
            canvas.FillColor = Color.FromRgba(0, 0, 0, 130);
            canvas.FillCircle(px, py + 3f, radius + 1f);

            // Outer highlight ring if selected or dragging
            if (isSelected || isDragging)
            {
                canvas.StrokeColor = Color.FromArgb("#38BDF8");
                canvas.StrokeSize = 3.5f;
                canvas.DrawCircle(px, py, radius + 4.5f);
            }

            // Dot body
            canvas.FillColor = Color.FromArgb("#0F172A");
            canvas.FillCircle(px, py, radius);

            // Gold/white ring
            canvas.StrokeColor = isSelected ? Color.FromArgb("#38BDF8") : Color.FromArgb("#F59E0B");
            canvas.StrokeSize = 3f;
            canvas.DrawCircle(px, py, radius);

            // Jersey or initials inside dot
            canvas.FontColor = Color.FromArgb("#F8FAFC");
            canvas.FontSize = 13f;
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.DrawString(slot.Player.DotBadgeText, px - radius, py - radius, radius * 2, radius * 2,
                HorizontalAlignment.Center, VerticalAlignment.Center);

            // Small quarter badge on top-right of dot if quarters > 0
            if (slot.QuartersPlayed > 0)
            {
                float qx = px + radius * 0.72f;
                float qy = py - radius * 0.72f;
                canvas.FillColor = Color.FromArgb("#10B981");
                canvas.FillCircle(qx, qy, 9.5f);
                canvas.FontColor = Color.FromArgb("#0F172A");
                canvas.FontSize = 9.5f;
                canvas.DrawString($"{slot.QuartersPlayed}Q", qx - 10, qy - 9, 20, 18,
                    HorizontalAlignment.Center, VerticalAlignment.Center);
            }

            // FirstName L. pill directly below dot
            string label = slot.Player.ShortOvalName;
            float pillW = Math.Max(60f, Math.Min(116f, label.Length * 7.6f + 16f));
            float pillH = 20f;
            float pillX = Math.Clamp(px - pillW / 2f, 4f, w - pillW - 4f);
            float pillY = Math.Min(py + radius + 4f, h - pillH - 4f);

            canvas.FillColor = Color.FromRgba(15, 23, 42, 230);
            canvas.FillRoundedRectangle(pillX, pillY, pillW, pillH, 6f);
            canvas.StrokeColor = isSelected ? Color.FromArgb("#38BDF8") : Color.FromArgb("#F59E0B");
            canvas.StrokeSize = 1f;
            canvas.DrawRoundedRectangle(pillX, pillY, pillW, pillH, 6f);

            canvas.FontColor = Color.FromArgb("#F8FAFC");
            canvas.FontSize = 11f;
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.DrawString(label, pillX + 2, pillY, pillW - 4, pillH,
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    public OvalSlotView? HitTest(PointF pt, float width, float height, float hitRadius = 34f)
    {
        OvalSlotView? best = null;
        float bestDist = hitRadius;
        foreach (var slot in Slots)
        {
            float sx = (float)(slot.NormX * width);
            float sy = (float)(slot.NormY * height);
            float dx = pt.X - sx;
            float dy = pt.Y - sy;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < bestDist)
            {
                bestDist = d;
                best = slot;
            }
        }
        return best;
    }
}
