using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Controls;

public class OvalSlotView
{
    public Player Player { get; set; } = new();
    public double NormX { get; set; } = 0.5;
    public double NormY { get; set; } = 0.5;
    public int QuartersPlayed { get; set; }
    public string? CustomPosition { get; set; }
    public int FieldSeconds { get; set; }
}

public class OvalFieldDrawable : IDrawable
{
    public List<OvalSlotView> Slots { get; set; } = new();
    public int? SelectedPlayerId { get; set; }
    public int? DraggingPlayerId { get; set; }
    public FieldSurface Surface { get; set; } = FieldSurface.Oval;
    public int ActiveQuarter { get; set; } = 1;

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
        float fieldW = w - padX * 2f;
        float fieldH = h - padY * 2f;
        var fieldRect = new RectF(padX, padY, fieldW, fieldH);
        float cx = w / 2f;
        float cy = h / 2f;

        switch (Surface)
        {
            case FieldSurface.Oval:
                DrawOvalSurface(canvas, fieldRect, cx, cy);
                break;
            case FieldSurface.Basketball:
                DrawBasketballSurface(canvas, fieldRect, cx, cy);
                break;
            case FieldSurface.Netball:
                DrawNetballSurface(canvas, fieldRect, cx, cy);
                break;
            case FieldSurface.RectanglePitch:
                DrawRectanglePitchSurface(canvas, fieldRect, cx, cy);
                break;
            default:
                DrawGenericSurface(canvas, fieldRect, cx, cy);
                break;
        }

        // Subtle high-contrast Active Quarter badge (top-left) — never colour alone
        float qBadgeW = 46f;
        float qBadgeH = 22f;
        canvas.FillColor = Color.FromRgba(15, 23, 42, 225);
        canvas.FillRoundedRectangle(padX + 6f, padY + 6f, qBadgeW, qBadgeH, 6f);
        canvas.StrokeColor = Color.FromArgb("#F59E0B");
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(padX + 6f, padY + 6f, qBadgeW, qBadgeH, 6f);
        canvas.FontColor = Color.FromArgb("#F59E0B");
        canvas.FontSize = 11f;
        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        canvas.DrawString($"Q{ActiveQuarter}", padX + 6f, padY + 6f, qBadgeW, qBadgeH,
            HorizontalAlignment.Center, VerticalAlignment.Center);

        // Orientation labels
        canvas.FontColor = Color.FromRgba(248, 250, 252, 195);
        canvas.FontSize = 10.5f;
        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        canvas.DrawString("▲ ATTACK", cx - 45, padY + 6, 90, 18, HorizontalAlignment.Center, VerticalAlignment.Center);
        canvas.DrawString("▼ DEFENCE", cx - 45, padY + fieldH - 24, 90, 18, HorizontalAlignment.Center, VerticalAlignment.Center);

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

            // Gold player dot with crisp dark-slate inner ring
            canvas.FillColor = isSelected ? Color.FromArgb("#38BDF8") : Color.FromArgb("#F59E0B");
            canvas.FillCircle(px, py, radius);
            canvas.StrokeColor = Color.FromArgb("#0F172A");
            canvas.StrokeSize = 2.2f;
            canvas.DrawCircle(px, py, radius);

            // Jersey # or Initials inside dot
            canvas.FontColor = Color.FromArgb("#0F172A");
            canvas.FontSize = 13f;
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.DrawString(slot.Player.DotBadgeText, px - radius, py - radius, radius * 2f, radius * 2f,
                HorizontalAlignment.Center, VerticalAlignment.Center);

            // Top-right badge: show live field minutes if tracked, otherwise quarters played
            string? topBadge = slot.FieldSeconds >= 60
                ? SportProfile.FormatMinutes(slot.FieldSeconds)
                : (slot.QuartersPlayed > 0 ? $"{slot.QuartersPlayed}Q" : null);

            if (!string.IsNullOrEmpty(topBadge))
            {
                float qx = px + radius - 2f;
                float qy = py - radius + 2f;
                float bw = Math.Max(20f, topBadge.Length * 6.5f + 8f);
                canvas.FillColor = Color.FromArgb("#10B981");
                canvas.FillRoundedRectangle(qx - bw / 2f, qy - 9f, bw, 18f, 9f);
                canvas.StrokeColor = Color.FromArgb("#0F172A");
                canvas.StrokeSize = 1f;
                canvas.DrawRoundedRectangle(qx - bw / 2f, qy - 9f, bw, 18f, 9f);
                canvas.FontColor = Color.FromArgb("#0F172A");
                canvas.FontSize = 9.5f;
                canvas.DrawString(topBadge, qx - bw / 2f, qy - 9f, bw, 18f,
                    HorizontalAlignment.Center, VerticalAlignment.Center);
            }

            // FirstName L. (+ optional custom position) pill directly below dot
            string posSuffix = !string.IsNullOrWhiteSpace(slot.CustomPosition)
                ? $" ({AbbrevPos(slot.CustomPosition!)})"
                : "";
            string label = slot.Player.ShortOvalName + posSuffix;
            float pillW = Math.Max(60f, Math.Min(136f, label.Length * 7.2f + 16f));
            float pillH = 20f;
            float pillX = Math.Clamp(px - pillW / 2f, 4f, w - pillW - 4f);
            float pillY = Math.Min(py + radius + 4f, h - pillH - 4f);

            canvas.FillColor = Color.FromRgba(15, 23, 42, 235);
            canvas.FillRoundedRectangle(pillX, pillY, pillW, pillH, 6f);
            canvas.StrokeColor = isSelected ? Color.FromArgb("#38BDF8") : Color.FromArgb("#F59E0B");
            canvas.StrokeSize = 1f;
            canvas.DrawRoundedRectangle(pillX, pillY, pillW, pillH, 6f);

            canvas.FontColor = Color.FromArgb("#F8FAFC");
            canvas.FontSize = 10.5f;
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.DrawString(label, pillX + 2, pillY, pillW - 4, pillH,
                HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    private static string AbbrevPos(string pos)
    {
        var p = pos.Trim();
        int paren = p.IndexOf('(');
        if (paren > 0) return p[..paren].Trim();
        return p.Length <= 5 ? p : p[..3].ToUpperInvariant();
    }

    private static void DrawOvalSurface(ICanvas canvas, RectF r, float cx, float cy)
    {
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendEllipse(r);
        canvas.ClipPath(clipPath);

        int stripes = 12;
        float stripeH = r.Height / stripes;
        for (int i = 0; i < stripes; i++)
        {
            canvas.FillColor = i % 2 == 0 ? Color.FromArgb("#15803D") : Color.FromArgb("#166534");
            canvas.FillRectangle(r.X, r.Y + i * stripeH, r.Width, stripeH + 1f);
        }

        canvas.StrokeColor = Color.FromRgba(248, 250, 252, 215);
        canvas.StrokeSize = 2f;

        // Centre line
        canvas.DrawLine(r.X, cy, r.Right, cy);

        // Centre square & circle
        float sqSize = Math.Min(r.Width, r.Height) * 0.30f;
        canvas.DrawRectangle(cx - sqSize / 2f, cy - sqSize / 2f, sqSize, sqSize);
        float cRad = Math.Min(r.Width, r.Height) * 0.075f;
        canvas.DrawCircle(cx, cy, cRad);

        // 50m arcs top & bottom
        float arcW = r.Width * 0.72f;
        float arcH = r.Height * 0.28f;
        canvas.DrawEllipse(cx - arcW / 2f, r.Y - arcH * 0.42f, arcW, arcH);
        canvas.DrawEllipse(cx - arcW / 2f, r.Bottom - arcH * 0.58f, arcW, arcH);

        // Goal squares
        float gsW = r.Width * 0.14f;
        float gsH = r.Height * 0.06f;
        canvas.DrawRectangle(cx - gsW / 2f, r.Y + 4f, gsW, gsH);
        canvas.DrawRectangle(cx - gsW / 2f, r.Bottom - gsH - 4f, gsW, gsH);

        canvas.RestoreState();

        canvas.StrokeColor = Color.FromArgb("#F8FAFC");
        canvas.StrokeSize = 3f;
        canvas.DrawEllipse(r);
    }

    private static void DrawRectanglePitchSurface(ICanvas canvas, RectF r, float cx, float cy)
    {
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendRoundedRectangle(r, 8f);
        canvas.ClipPath(clipPath);

        int stripes = 12;
        float stripeH = r.Height / stripes;
        for (int i = 0; i < stripes; i++)
        {
            canvas.FillColor = i % 2 == 0 ? Color.FromArgb("#15803D") : Color.FromArgb("#166534");
            canvas.FillRectangle(r.X, r.Y + i * stripeH, r.Width, stripeH + 1f);
        }

        canvas.StrokeColor = Color.FromRgba(248, 250, 252, 220);
        canvas.StrokeSize = 2f;

        // Halfway line & centre circle + spot
        canvas.DrawLine(r.X, cy, r.Right, cy);
        float cRad = Math.Min(r.Width, r.Height) * 0.14f;
        canvas.DrawCircle(cx, cy, cRad);
        canvas.FillColor = Color.FromArgb("#F8FAFC");
        canvas.FillCircle(cx, cy, 3.5f);

        // Penalty boxes top & bottom
        float penW = r.Width * 0.52f;
        float penH = r.Height * 0.16f;
        canvas.DrawRectangle(cx - penW / 2f, r.Y, penW, penH);
        canvas.DrawRectangle(cx - penW / 2f, r.Bottom - penH, penW, penH);

        // Goal / 6-yard boxes
        float goalW = r.Width * 0.24f;
        float goalH = r.Height * 0.06f;
        canvas.DrawRectangle(cx - goalW / 2f, r.Y, goalW, goalH);
        canvas.DrawRectangle(cx - goalW / 2f, r.Bottom - goalH, goalW, goalH);

        // Goal mouths
        float mouthW = r.Width * 0.14f;
        canvas.StrokeSize = 3.5f;
        canvas.DrawLine(cx - mouthW / 2f, r.Y + 2f, cx + mouthW / 2f, r.Y + 2f);
        canvas.DrawLine(cx - mouthW / 2f, r.Bottom - 2f, cx + mouthW / 2f, r.Bottom - 2f);

        canvas.RestoreState();

        canvas.StrokeColor = Color.FromArgb("#F8FAFC");
        canvas.StrokeSize = 3f;
        canvas.DrawRoundedRectangle(r, 8f);
    }

    private static void DrawBasketballSurface(ICanvas canvas, RectF r, float cx, float cy)
    {
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendRoundedRectangle(r, 8f);
        canvas.ClipPath(clipPath);

        // Dark-friendly warm hardwood planks
        int planks = 14;
        float plankW = r.Width / planks;
        for (int i = 0; i < planks; i++)
        {
            canvas.FillColor = i % 2 == 0 ? Color.FromArgb("#854D0E") : Color.FromArgb("#713F12");
            canvas.FillRectangle(r.X + i * plankW, r.Y, plankW + 1f, r.Height);
        }

        // Paint / key shading
        float keyW = r.Width * 0.34f;
        float keyH = r.Height * 0.19f;
        canvas.FillColor = Color.FromRgba(15, 23, 42, 70);
        canvas.FillRectangle(cx - keyW / 2f, r.Y, keyW, keyH);
        canvas.FillRectangle(cx - keyW / 2f, r.Bottom - keyH, keyW, keyH);

        canvas.StrokeColor = Color.FromRgba(248, 250, 252, 230);
        canvas.StrokeSize = 2f;

        // Half-court line & centre circle
        canvas.DrawLine(r.X, cy, r.Right, cy);
        float cRad = Math.Min(r.Width, r.Height) * 0.12f;
        canvas.DrawCircle(cx, cy, cRad);

        // Keys / lanes
        canvas.DrawRectangle(cx - keyW / 2f, r.Y, keyW, keyH);
        canvas.DrawRectangle(cx - keyW / 2f, r.Bottom - keyH, keyW, keyH);

        // Free-throw circles
        float ftRad = keyW * 0.36f;
        canvas.DrawCircle(cx, r.Y + keyH, ftRad);
        canvas.DrawCircle(cx, r.Bottom - keyH, ftRad);

        // 3-point arcs
        float threeW = r.Width * 0.78f;
        float threeH = r.Height * 0.34f;
        canvas.DrawEllipse(cx - threeW / 2f, r.Y - threeH * 0.35f, threeW, threeH);
        canvas.DrawEllipse(cx - threeW / 2f, r.Bottom - threeH * 0.65f, threeW, threeH);

        // Backboards & hoops
        float bbW = r.Width * 0.16f;
        canvas.StrokeSize = 3f;
        canvas.DrawLine(cx - bbW / 2f, r.Y + 10f, cx + bbW / 2f, r.Y + 10f);
        canvas.DrawLine(cx - bbW / 2f, r.Bottom - 10f, cx + bbW / 2f, r.Bottom - 10f);
        canvas.StrokeSize = 2f;
        canvas.StrokeColor = Color.FromArgb("#F59E0B");
        canvas.DrawCircle(cx, r.Y + 18f, 6f);
        canvas.DrawCircle(cx, r.Bottom - 18f, 6f);

        canvas.RestoreState();

        canvas.StrokeColor = Color.FromArgb("#F8FAFC");
        canvas.StrokeSize = 3f;
        canvas.DrawRoundedRectangle(r, 8f);
    }

    private static void DrawNetballSurface(ICanvas canvas, RectF r, float cx, float cy)
    {
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendRoundedRectangle(r, 8f);
        canvas.ClipPath(clipPath);

        // Three distinct shaded thirds (dark-friendly teal/slate)
        float thirdH = r.Height / 3f;
        canvas.FillColor = Color.FromArgb("#0F766E");
        canvas.FillRectangle(r.X, r.Y, r.Width, thirdH + 1f);
        canvas.FillColor = Color.FromArgb("#115E59");
        canvas.FillRectangle(r.X, r.Y + thirdH, r.Width, thirdH + 1f);
        canvas.FillColor = Color.FromArgb("#0F766E");
        canvas.FillRectangle(r.X, r.Y + thirdH * 2f, r.Width, thirdH + 1f);

        canvas.StrokeColor = Color.FromRgba(248, 250, 252, 230);
        canvas.StrokeSize = 2.2f;

        // Transverse lines (thirds)
        canvas.DrawLine(r.X, r.Y + thirdH, r.Right, r.Y + thirdH);
        canvas.DrawLine(r.X, r.Y + thirdH * 2f, r.Right, r.Y + thirdH * 2f);

        // Subtle text labels for thirds (accessibility — never colour alone)
        canvas.FontColor = Color.FromRgba(248, 250, 252, 110);
        canvas.FontSize = 10f;
        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
        canvas.DrawString("CENTRE THIRD", r.X, cy - 28f, r.Width, 16f, HorizontalAlignment.Center, VerticalAlignment.Center);

        // Centre circle
        float cRad = Math.Min(r.Width, r.Height) * 0.08f;
        canvas.DrawCircle(cx, cy, cRad);

        // Goal circles (semicircles at top and bottom)
        float gcW = r.Width * 0.56f;
        float gcH = r.Height * 0.28f;
        canvas.DrawEllipse(cx - gcW / 2f, r.Y - gcH / 2f, gcW, gcH);
        canvas.DrawEllipse(cx - gcW / 2f, r.Bottom - gcH / 2f, gcW, gcH);

        // Goal rings
        canvas.StrokeColor = Color.FromArgb("#F59E0B");
        canvas.DrawCircle(cx, r.Y + 10f, 5f);
        canvas.DrawCircle(cx, r.Bottom - 10f, 5f);

        canvas.RestoreState();

        canvas.StrokeColor = Color.FromArgb("#F8FAFC");
        canvas.StrokeSize = 3f;
        canvas.DrawRoundedRectangle(r, 8f);
    }

    private static void DrawGenericSurface(ICanvas canvas, RectF r, float cx, float cy)
    {
        canvas.SaveState();
        var clipPath = new PathF();
        clipPath.AppendRoundedRectangle(r, 10f);
        canvas.ClipPath(clipPath);

        int stripes = 10;
        float stripeH = r.Height / stripes;
        for (int i = 0; i < stripes; i++)
        {
            canvas.FillColor = i % 2 == 0 ? Color.FromArgb("#15803D") : Color.FromArgb("#166534");
            canvas.FillRectangle(r.X, r.Y + i * stripeH, r.Width, stripeH + 1f);
        }

        canvas.StrokeColor = Color.FromRgba(248, 250, 252, 215);
        canvas.StrokeSize = 2f;
        canvas.DrawLine(r.X, cy, r.Right, cy);
        float cRad = Math.Min(r.Width, r.Height) * 0.12f;
        canvas.DrawCircle(cx, cy, cRad);

        canvas.RestoreState();

        canvas.StrokeColor = Color.FromArgb("#F8FAFC");
        canvas.StrokeSize = 3f;
        canvas.DrawRoundedRectangle(r, 10f);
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
