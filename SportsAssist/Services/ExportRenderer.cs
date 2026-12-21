using SportsAssist.Data;
using SportsAssist.Models;
using System.Text;

#if ANDROID
using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;
using AndroidColor = Android.Graphics.Color;
using AndroidPaint = Android.Graphics.Paint;
using AndroidRectF = Android.Graphics.RectF;
using AndroidRect = Android.Graphics.Rect;
#endif

namespace SportsAssist.Services;

public class ExportArtifact
{
    public string Title { get; set; } = string.Empty;
    public string FormatBadge { get; set; } = "FILE";
    public string FilePath { get; set; } = string.Empty;
    public List<string> PreviewImagePaths { get; set; } = new();
    public string? TextPreview { get; set; }
    public bool CanCopyText { get; set; }
}

public static class ExportRenderer
{
    public static ExportArtifact CreateTextArtifact(string title, string badge, string fileName, string content, bool canCopyText = true)
    {
        var path = System.IO.Path.Combine(FileSystem.CacheDirectory, fileName);
        File.WriteAllText(path, content, Encoding.UTF8);
        return new ExportArtifact
        {
            Title = title,
            FormatBadge = badge,
            FilePath = path,
            TextPreview = content,
            CanCopyText = canCopyText
        };
    }

    public static string BuildDutyReminderText(GameEvent ev, List<EventDuty> duties)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PARENT DUTY ROSTER — {ev.Title}");
        sb.AppendLine($"When: {ev.DateTimeDisplay}");
        if (!string.IsNullOrWhiteSpace(ev.Location))
            sb.AppendLine($"Where: {ev.Location}");
        if (ev.HasCoordinates)
            sb.AppendLine($"Map: https://www.openstreetmap.org/?mlat={ev.Latitude:0.00000}&mlon={ev.Longitude:0.00000}#map=16/{ev.Latitude:0.00000}/{ev.Longitude:0.00000}");
        sb.AppendLine();
        foreach (var d in duties)
        {
            var who = string.IsNullOrWhiteSpace(d.AssignedTo) ? "TBA (Volunteer needed!)" : d.AssignedTo.Trim();
            sb.AppendLine($"• {d.Role}: {who}");
            if (!string.IsNullOrWhiteSpace(d.Notes))
                sb.AppendLine($"  Note: {d.Notes.Trim()}");
        }
        sb.AppendLine();
        sb.AppendLine("Thanks everyone for pitching in!");
        return sb.ToString();
    }

    public static string BuildParentUpdateText(GameEvent ev, GameEvent? nextEvent, List<EventDuty> nextDuties)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"TEAM UPDATE — {ev.Title}");
        sb.AppendLine($"Date: {ev.DateTimeDisplay}");
        if (!string.IsNullOrWhiteSpace(ev.Opponent))
            sb.AppendLine($"Opponent: {ev.Opponent}");
        if (ev.HasResult)
            sb.AppendLine($"Final Score: Us {ev.OurScore} – {ev.TheirScore} {(string.IsNullOrWhiteSpace(ev.Opponent) ? "Opponent" : ev.Opponent)}");
        if (!string.IsNullOrWhiteSpace(ev.Notes))
            sb.AppendLine($"Coach Note: {ev.Notes.Trim()}");

        if (nextEvent != null)
        {
            sb.AppendLine();
            sb.AppendLine($"NEXT UP: {nextEvent.Title} ({nextEvent.Type})");
            sb.AppendLine($"When: {nextEvent.DateTimeDisplay}");
            if (!string.IsNullOrWhiteSpace(nextEvent.Location))
                sb.AppendLine($"Ground: {nextEvent.Location}");
            if (nextEvent.HasCoordinates)
                sb.AppendLine($"Map: https://www.openstreetmap.org/?mlat={nextEvent.Latitude:0.00000}&mlon={nextEvent.Longitude:0.00000}#map=16/{nextEvent.Latitude:0.00000}/{nextEvent.Longitude:0.00000}");

            if (nextDuties.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("NEXT ROUND PARENT DUTIES:");
                foreach (var d in nextDuties)
                {
                    var who = string.IsNullOrWhiteSpace(d.AssignedTo) ? "TBA" : d.AssignedTo.Trim();
                    sb.AppendLine($"• {d.Role}: {who}");
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("Great effort from all the kids today!");
        return sb.ToString();
    }

    public static ExportArtifact RenderFormationPng(
        string seasonName,
        string templateName,
        List<(Player Player, double NormX, double NormY, int Quarters)> onField,
        List<Player> bench,
        FieldSurface surface = FieldSurface.Oval,
        int quarter = 1)
    {
        var safeName = DatabaseService.SanitizeFileName(templateName, "Formation");
        var outPath = System.IO.Path.Combine(FileSystem.CacheDirectory, $"Formation_{safeName}.png");

#if ANDROID
        const int W = 1080;
        const int H = 1440;
        using var bmp = Bitmap.CreateBitmap(W, H, Bitmap.Config.Argb8888!)!;
        using var canvas = new Canvas(bmp);

        // Background
        canvas.DrawColor(AndroidColor.ParseColor("#0B1120"));

        using var titlePaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#F8FAFC"),
            TextSize = 46f,
            TextAlign = AndroidPaint.Align.Center
        };
        titlePaint.SetTypeface(Typeface.DefaultBold);

        using var subPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#F59E0B"),
            TextSize = 28f,
            TextAlign = AndroidPaint.Align.Center
        };
        subPaint.SetTypeface(Typeface.DefaultBold);

        canvas.DrawText(templateName, W / 2f, 68f, titlePaint);
        canvas.DrawText($"SportsAssist  •  {seasonName}  •  Q{quarter}  •  {SportProfile.GetSurfaceDisplayName(surface)}", W / 2f, 112f, subPaint);

        // Oval bounds
        float ovalLeft = 70f, ovalTop = 145f, ovalW = W - 140f, ovalH = 1040f;
        var ovalRect = new AndroidRectF(ovalLeft, ovalTop, ovalLeft + ovalW, ovalTop + ovalH);
        float cx = W / 2f;
        float cy = ovalTop + ovalH / 2f;

        using var turfPaint = new AndroidPaint(PaintFlags.AntiAlias);
        using var linePaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.Argb(225, 248, 250, 252),
            StrokeWidth = 4f
        };
        linePaint.SetStyle(AndroidPaint.Style.Stroke);

        canvas.Save();
        using (var clipPath = new Android.Graphics.Path())
        {
            if (surface == FieldSurface.Oval)
                clipPath.AddOval(ovalRect, Android.Graphics.Path.Direction.Cw!);
            else
                clipPath.AddRoundRect(ovalRect, 18f, 18f, Android.Graphics.Path.Direction.Cw!);
            canvas.ClipPath(clipPath);
        }

        if (surface == FieldSurface.Basketball)
        {
            int planks = 14;
            float plankW = ovalW / planks;
            for (int i = 0; i < planks; i++)
            {
                turfPaint.Color = AndroidColor.ParseColor(i % 2 == 0 ? "#854D0E" : "#713F12");
                canvas.DrawRect(ovalLeft + i * plankW, ovalTop, ovalLeft + (i + 1) * plankW + 2f, ovalTop + ovalH, turfPaint);
            }
            float keyW = ovalW * 0.34f, keyH = ovalH * 0.19f;
            turfPaint.Color = AndroidColor.Argb(70, 15, 23, 42);
            canvas.DrawRect(cx - keyW / 2f, ovalTop, cx + keyW / 2f, ovalTop + keyH, turfPaint);
            canvas.DrawRect(cx - keyW / 2f, ovalTop + ovalH - keyH, cx + keyW / 2f, ovalTop + ovalH, turfPaint);

            canvas.DrawLine(ovalLeft, cy, ovalLeft + ovalW, cy, linePaint);
            canvas.DrawCircle(cx, cy, Math.Min(ovalW, ovalH) * 0.12f, linePaint);
            canvas.DrawRect(cx - keyW / 2f, ovalTop, cx + keyW / 2f, ovalTop + keyH, linePaint);
            canvas.DrawRect(cx - keyW / 2f, ovalTop + ovalH - keyH, cx + keyW / 2f, ovalTop + ovalH, linePaint);
            float ftRad = keyW * 0.36f;
            canvas.DrawCircle(cx, ovalTop + keyH, ftRad, linePaint);
            canvas.DrawCircle(cx, ovalTop + ovalH - keyH, ftRad, linePaint);
            float threeW = ovalW * 0.78f, threeH = ovalH * 0.34f;
            canvas.DrawOval(new AndroidRectF(cx - threeW / 2f, ovalTop - threeH * 0.35f, cx + threeW / 2f, ovalTop + threeH * 0.65f), linePaint);
            canvas.DrawOval(new AndroidRectF(cx - threeW / 2f, ovalTop + ovalH - threeH * 0.65f, cx + threeW / 2f, ovalTop + ovalH + threeH * 0.35f), linePaint);
        }
        else if (surface == FieldSurface.Netball)
        {
            float thirdH = ovalH / 3f;
            turfPaint.Color = AndroidColor.ParseColor("#0F766E");
            canvas.DrawRect(ovalLeft, ovalTop, ovalLeft + ovalW, ovalTop + thirdH + 2f, turfPaint);
            turfPaint.Color = AndroidColor.ParseColor("#115E59");
            canvas.DrawRect(ovalLeft, ovalTop + thirdH, ovalLeft + ovalW, ovalTop + thirdH * 2f + 2f, turfPaint);
            turfPaint.Color = AndroidColor.ParseColor("#0F766E");
            canvas.DrawRect(ovalLeft, ovalTop + thirdH * 2f, ovalLeft + ovalW, ovalTop + ovalH, turfPaint);

            canvas.DrawLine(ovalLeft, ovalTop + thirdH, ovalLeft + ovalW, ovalTop + thirdH, linePaint);
            canvas.DrawLine(ovalLeft, ovalTop + thirdH * 2f, ovalLeft + ovalW, ovalTop + thirdH * 2f, linePaint);
            canvas.DrawCircle(cx, cy, Math.Min(ovalW, ovalH) * 0.08f, linePaint);
            float gcW = ovalW * 0.56f, gcH = ovalH * 0.28f;
            canvas.DrawOval(new AndroidRectF(cx - gcW / 2f, ovalTop - gcH / 2f, cx + gcW / 2f, ovalTop + gcH / 2f), linePaint);
            canvas.DrawOval(new AndroidRectF(cx - gcW / 2f, ovalTop + ovalH - gcH / 2f, cx + gcW / 2f, ovalTop + ovalH + gcH / 2f), linePaint);
        }
        else if (surface == FieldSurface.RectanglePitch)
        {
            int stripes = 12;
            float stripeH = ovalH / stripes;
            for (int i = 0; i < stripes; i++)
            {
                turfPaint.Color = AndroidColor.ParseColor(i % 2 == 0 ? "#15803D" : "#166534");
                canvas.DrawRect(ovalLeft, ovalTop + i * stripeH, ovalLeft + ovalW, ovalTop + (i + 1) * stripeH + 2f, turfPaint);
            }
            canvas.DrawLine(ovalLeft, cy, ovalLeft + ovalW, cy, linePaint);
            canvas.DrawCircle(cx, cy, Math.Min(ovalW, ovalH) * 0.14f, linePaint);
            float penW = ovalW * 0.52f, penH = ovalH * 0.16f;
            canvas.DrawRect(cx - penW / 2f, ovalTop, cx + penW / 2f, ovalTop + penH, linePaint);
            canvas.DrawRect(cx - penW / 2f, ovalTop + ovalH - penH, cx + penW / 2f, ovalTop + ovalH, linePaint);
            float goalW = ovalW * 0.24f, goalH = ovalH * 0.06f;
            canvas.DrawRect(cx - goalW / 2f, ovalTop, cx + goalW / 2f, ovalTop + goalH, linePaint);
            canvas.DrawRect(cx - goalW / 2f, ovalTop + ovalH - goalH, cx + goalW / 2f, ovalTop + ovalH, linePaint);
        }
        else if (surface == FieldSurface.Generic)
        {
            int stripes = 10;
            float stripeH = ovalH / stripes;
            for (int i = 0; i < stripes; i++)
            {
                turfPaint.Color = AndroidColor.ParseColor(i % 2 == 0 ? "#15803D" : "#166534");
                canvas.DrawRect(ovalLeft, ovalTop + i * stripeH, ovalLeft + ovalW, ovalTop + (i + 1) * stripeH + 2f, turfPaint);
            }
            canvas.DrawLine(ovalLeft, cy, ovalLeft + ovalW, cy, linePaint);
            canvas.DrawCircle(cx, cy, Math.Min(ovalW, ovalH) * 0.12f, linePaint);
        }
        else
        {
            int stripes = 12;
            float stripeH = ovalH / stripes;
            for (int i = 0; i < stripes; i++)
            {
                turfPaint.Color = AndroidColor.ParseColor(i % 2 == 0 ? "#15803D" : "#166534");
                canvas.DrawRect(ovalLeft, ovalTop + i * stripeH, ovalLeft + ovalW, ovalTop + (i + 1) * stripeH + 2f, turfPaint);
            }
            canvas.DrawLine(ovalLeft, cy, ovalLeft + ovalW, cy, linePaint);
            float sq = Math.Min(ovalW, ovalH) * 0.30f;
            canvas.DrawRect(cx - sq / 2f, cy - sq / 2f, cx + sq / 2f, cy + sq / 2f, linePaint);
            canvas.DrawCircle(cx, cy, Math.Min(ovalW, ovalH) * 0.075f, linePaint);
            float arcW = ovalW * 0.72f, arcH = ovalH * 0.28f;
            canvas.DrawOval(new AndroidRectF(cx - arcW / 2f, ovalTop - arcH * 0.42f, cx + arcW / 2f, ovalTop + arcH * 0.58f), linePaint);
            canvas.DrawOval(new AndroidRectF(cx - arcW / 2f, ovalTop + ovalH - arcH * 0.58f, cx + arcW / 2f, ovalTop + ovalH + arcH * 0.42f), linePaint);
            float gsW = ovalW * 0.14f, gsH = ovalH * 0.06f;
            canvas.DrawRect(cx - gsW / 2f, ovalTop + 8f, cx + gsW / 2f, ovalTop + 8f + gsH, linePaint);
            canvas.DrawRect(cx - gsW / 2f, ovalTop + ovalH - gsH - 8f, cx + gsW / 2f, ovalTop + ovalH - 8f, linePaint);
        }

        canvas.Restore();

        // Outer boundary outline
        linePaint.Color = AndroidColor.ParseColor("#F8FAFC");
        linePaint.StrokeWidth = 6f;
        if (surface == FieldSurface.Oval)
            canvas.DrawOval(ovalRect, linePaint);
        else
            canvas.DrawRoundRect(ovalRect, 18f, 18f, linePaint);

        using var dirPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.Argb(200, 248, 250, 252),
            TextSize = 24f,
            TextAlign = AndroidPaint.Align.Center
        };
        dirPaint.SetTypeface(Typeface.DefaultBold);
        canvas.DrawText("▲ ATTACK", cx, ovalTop + 40f, dirPaint);
        canvas.DrawText("▼ DEFENCE", cx, ovalTop + ovalH - 20f, dirPaint);

        // Players
        using var fillPaint = new AndroidPaint(PaintFlags.AntiAlias);
        using var ringPaint = new AndroidPaint(PaintFlags.AntiAlias) { StrokeWidth = 6f };
        ringPaint.SetStyle(AndroidPaint.Style.Stroke);

        using var badgeTextPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#F8FAFC"),
            TextSize = 30f,
            TextAlign = AndroidPaint.Align.Center
        };
        badgeTextPaint.SetTypeface(Typeface.DefaultBold);

        using var pillTextPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#F8FAFC"),
            TextSize = 24f,
            TextAlign = AndroidPaint.Align.Center
        };
        pillTextPaint.SetTypeface(Typeface.DefaultBold);

        foreach (var item in onField)
        {
            float px = ovalLeft + (float)(item.NormX * ovalW);
            float py = ovalTop + (float)(item.NormY * ovalH);
            float r = 38f;

            fillPaint.Color = AndroidColor.Argb(130, 0, 0, 0);
            canvas.DrawCircle(px, py + 5f, r + 2f, fillPaint);

            fillPaint.Color = AndroidColor.ParseColor("#0F172A");
            canvas.DrawCircle(px, py, r, fillPaint);

            ringPaint.Color = AndroidColor.ParseColor("#F59E0B");
            canvas.DrawCircle(px, py, r, ringPaint);

            var fm = badgeTextPaint.GetFontMetrics()!;
            canvas.DrawText(item.Player.DotBadgeText, px, py - (fm.Ascent + fm.Descent) / 2f, badgeTextPaint);

            string label = item.Player.ShortOvalName;
            float textW = pillTextPaint.MeasureText(label);
            float pillW = Math.Max(110f, textW + 28f);
            float pillH = 38f;
            float pillX = Math.Clamp(px - pillW / 2f, 20f, W - pillW - 20f);
            float pillY = Math.Min(py + r + 8f, ovalTop + ovalH + 20f);

            fillPaint.Color = AndroidColor.Argb(235, 15, 23, 42);
            var pillRect = new AndroidRectF(pillX, pillY, pillX + pillW, pillY + pillH);
            canvas.DrawRoundRect(pillRect, 10f, 10f, fillPaint);

            ringPaint.StrokeWidth = 2.5f;
            canvas.DrawRoundRect(pillRect, 10f, 10f, ringPaint);
            ringPaint.StrokeWidth = 6f;

            var pfm = pillTextPaint.GetFontMetrics()!;
            canvas.DrawText(label, pillRect.CenterX(), pillRect.CenterY() - (pfm.Ascent + pfm.Descent) / 2f, pillTextPaint);
        }

        // Bench section at bottom
        using var benchHeaderPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#94A3B8"),
            TextSize = 26f,
            TextAlign = AndroidPaint.Align.Left
        };
        benchHeaderPaint.SetTypeface(Typeface.DefaultBold);

        using var benchTextPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#F8FAFC"),
            TextSize = 26f,
            TextAlign = AndroidPaint.Align.Left
        };

        var benchNames = bench.Count == 0
            ? "Everyone on field!"
            : string.Join("   •   ", bench.Select(b => b.ShortOvalName));

        canvas.DrawText("BENCH / INTERCHANGE:", 70f, 1270f, benchHeaderPaint);
        // Simple two-line wrap if long
        if (benchNames.Length > 62)
        {
            int split = benchNames.LastIndexOf("•", 62);
            if (split < 10) split = 62;
            canvas.DrawText(benchNames[..split].Trim(), 70f, 1318f, benchTextPaint);
            canvas.DrawText(benchNames[split..].Trim(' ', '•'), 70f, 1362f, benchTextPaint);
        }
        else
        {
            canvas.DrawText(benchNames, 70f, 1318f, benchTextPaint);
        }

        using (var fs = File.Create(outPath))
        {
            bmp.Compress(Bitmap.CompressFormat.Png!, 95, fs);
        }

        return new ExportArtifact
        {
            Title = $"Formation: {templateName}",
            FormatBadge = "PNG IMAGE",
            FilePath = outPath,
            PreviewImagePaths = new List<string> { outPath }
        };
#else
        File.WriteAllText(outPath + ".txt", $"Formation {templateName} ({seasonName})");
        return CreateTextArtifact($"Formation: {templateName}", "TEXT", $"Formation_{safeName}.txt", $"Formation: {templateName}");
#endif
    }

    public static ExportArtifact RenderRosterCardsPdf(string seasonName, List<Player> players)
    {
        var safeSeason = DatabaseService.SanitizeFileName(seasonName, "Roster");
        var pdfPath = System.IO.Path.Combine(FileSystem.CacheDirectory, $"PlayerCards_{safeSeason}.pdf");

#if ANDROID
        const int PageW = 1240; // A4 @ 150dpi
        const int PageH = 1754;
        using var doc = new PdfDocument();

        int perPage = 4; // 2x2 collectible cards per A4 page
        int totalPages = Math.Max(1, (int)Math.Ceiling(players.Count / (double)perPage));

        for (int pageIdx = 0; pageIdx < totalPages; pageIdx++)
        {
            var pageInfo = new PdfDocument.PageInfo.Builder(PageW, PageH, pageIdx + 1).Create()!;
            var page = doc.StartPage(pageInfo)!;
            var canvas = page.Canvas!;

            // Page background
            canvas.DrawColor(AndroidColor.ParseColor("#0F172A"));

            using var hdrPaint = new AndroidPaint(PaintFlags.AntiAlias)
            {
                Color = AndroidColor.ParseColor("#F8FAFC"),
                TextSize = 44f
            };
            hdrPaint.SetTypeface(Typeface.DefaultBold);

            using var subPaint = new AndroidPaint(PaintFlags.AntiAlias)
            {
                Color = AndroidColor.ParseColor("#F59E0B"),
                TextSize = 24f
            };
            subPaint.SetTypeface(Typeface.DefaultBold);

            canvas.DrawText($"SportsAssist — {seasonName}", 60f, 82f, hdrPaint);
            canvas.DrawText($"TEAM ROSTER PLAYER CARDS   •   PAGE {pageIdx + 1} OF {totalPages}", 60f, 122f, subPaint);

            var batch = players.Skip(pageIdx * perPage).Take(perPage).ToList();
            float marginX = 60f;
            float topY = 160f;
            float gapX = 44f;
            float gapY = 44f;
            float cardW = (PageW - marginX * 2 - gapX) / 2f;
            float cardH = (PageH - topY - 70f - gapY) / 2f;

            for (int i = 0; i < batch.Count; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = marginX + col * (cardW + gapX);
                float y = topY + row * (cardH + gapY);
                DrawPlayerCardOnCanvas(canvas, batch[i], new AndroidRectF(x, y, x + cardW, y + cardH));
            }

            doc.FinishPage(page);
        }

        using (var fs = File.Create(pdfPath))
        {
            doc.WriteTo(fs);
        }
        doc.Close();

        var previews = RenderPdfPreviewImages(pdfPath, $"roster_preview_{safeSeason}");
        return new ExportArtifact
        {
            Title = $"Player Cards — {seasonName}",
            FormatBadge = $"PDF ({totalPages}p)",
            FilePath = pdfPath,
            PreviewImagePaths = previews
        };
#else
        var text = string.Join(Environment.NewLine, players.Select(p => $"{p.FullName} ({p.DisplayPosition} {p.DisplayJersey}) - {p.Goals}G {p.Assists}A"));
        return CreateTextArtifact($"Player Cards — {seasonName}", "TEXT", $"PlayerCards_{safeSeason}.txt", text);
#endif
    }

    public static ExportArtifact RenderSeasonSummaryPdf(SeasonSummaryReport report)
    {
        var safeSeason = DatabaseService.SanitizeFileName(report.SeasonName, "Season");
        var pdfPath = System.IO.Path.Combine(FileSystem.CacheDirectory, $"SeasonSummary_{safeSeason}.pdf");

#if ANDROID
        const int PageW = 1240;
        const int PageH = 1754;
        using var doc = new PdfDocument();

        var pageInfo = new PdfDocument.PageInfo.Builder(PageW, PageH, 1).Create()!;
        var page = doc.StartPage(pageInfo)!;
        var canvas = page.Canvas!;

        canvas.DrawColor(AndroidColor.ParseColor("#0F172A"));

        using var fill = new AndroidPaint(PaintFlags.AntiAlias);
        using var stroke = new AndroidPaint(PaintFlags.AntiAlias) { StrokeWidth = 2.5f };
        stroke.SetStyle(AndroidPaint.Style.Stroke);

        using var titlePaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F8FAFC"), TextSize = 46f };
        titlePaint.SetTypeface(Typeface.DefaultBold);
        using var goldPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F59E0B"), TextSize = 24f };
        goldPaint.SetTypeface(Typeface.DefaultBold);
        using var textPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F8FAFC"), TextSize = 24f };
        using var boldPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F8FAFC"), TextSize = 26f };
        boldPaint.SetTypeface(Typeface.DefaultBold);
        using var mutedPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#94A3B8"), TextSize = 21f };

        // Header banner
        fill.Color = AndroidColor.ParseColor("#1E293B");
        stroke.Color = AndroidColor.ParseColor("#F59E0B");
        var banner = new AndroidRectF(60, 55, PageW - 60, 210);
        canvas.DrawRoundRect(banner, 20, 20, fill);
        canvas.DrawRoundRect(banner, 20, 20, stroke);

        canvas.DrawText($"{report.SeasonName}", 95f, 124f, titlePaint);
        var sportStr = string.IsNullOrWhiteSpace(report.SportName) ? "SEASON SUMMARY REPORT" : $"{report.SportName.ToUpperInvariant()}  •  SEASON SUMMARY REPORT";
        canvas.DrawText(sportStr, 95f, 168f, goldPaint);

        // Stat KPI boxes
        float boxY = 245f;
        float boxH = 128f;
        float boxW = (PageW - 120f - 48f) / 3f;
        DrawKpiBox(canvas, new AndroidRectF(60, boxY, 60 + boxW, boxY + boxH), "RECORD", $"{report.Wins}W – {report.Losses}L – {report.Draws}D", $"{report.GamesCount} Games", "#10B981");
        DrawKpiBox(canvas, new AndroidRectF(60 + boxW + 24, boxY, 60 + boxW * 2 + 24, boxY + boxH), "SCORING", $"{report.ScoreFor} – {report.ScoreAgainst}", $"Diff {(report.ScoreDiff >= 0 ? "+" : "")}{report.ScoreDiff}  •  Best: {report.BestWinText}", "#F59E0B");
        DrawKpiBox(canvas, new AndroidRectF(60 + (boxW + 24) * 2, boxY, PageW - 60, boxY + boxH), "ATTENDANCE", $"{report.AvgAttendancePercent}%", $"{report.TotalPresent}/{report.TotalPossible} sessions", "#38BDF8");

        // Leaders box
        float ldrY = 405f;
        var ldrRect = new AndroidRectF(60, ldrY, PageW - 60, ldrY + 185f);
        fill.Color = AndroidColor.ParseColor("#1E293B");
        stroke.Color = AndroidColor.ParseColor("#334155");
        canvas.DrawRoundRect(ldrRect, 16, 16, fill);
        canvas.DrawRoundRect(ldrRect, 16, 16, stroke);

        canvas.DrawText("SEASON LEADERS", 90f, ldrY + 42f, goldPaint);
        canvas.DrawText($"Top Scorer: {report.TopScorerText}", 90f, ldrY + 86f, textPaint);
        canvas.DrawText($"Best Attendance: {report.BestAttendanceText}", 90f, ldrY + 124f, textPaint);
        canvas.DrawText($"Effort / MVP: {report.MvpLeaderText}", 90f, ldrY + 162f, textPaint);

        // Player stats table
        float tblY = 625f;
        canvas.DrawText("PLAYER STATS BREAKDOWN", 60f, tblY, goldPaint);
        tblY += 22f;

        fill.Color = AndroidColor.ParseColor("#1E293B");
        canvas.DrawRect(60, tblY, PageW - 60, tblY + 48f, fill);

        float[] cols = { 80f, 440f, 540f, 640f, 750f, 860f, 970f, 1085f };
        string[] headers = { "PLAYER", "POS", "GMS", "ATT%", "GLS", "AST", "TCK", "MVP" };
        for (int i = 0; i < headers.Length; i++)
            canvas.DrawText(headers[i], cols[i], tblY + 32f, mutedPaint);

        tblY += 54f;
        int maxRows = Math.Min(report.PlayerStats.Count, 21);
        for (int r = 0; r < maxRows; r++)
        {
            var s = report.PlayerStats[r];
            if (r % 2 == 1)
            {
                fill.Color = AndroidColor.ParseColor("#162032");
                canvas.DrawRect(60, tblY, PageW - 60, tblY + 44f, fill);
            }
            float ty = tblY + 30f;
            var name = s.FullName.Length > 22 ? s.FullName[..22] + "…" : s.FullName;
            canvas.DrawText(name, cols[0], ty, textPaint);
            canvas.DrawText(s.Position, cols[1], ty, mutedPaint);
            canvas.DrawText(s.GamesPlayed.ToString(), cols[2], ty, textPaint);
            canvas.DrawText(s.AttendanceText, cols[3], ty, textPaint);
            canvas.DrawText(s.Goals.ToString(), cols[4], ty, boldPaint);
            canvas.DrawText(s.Assists.ToString(), cols[5], ty, textPaint);
            canvas.DrawText(s.Tackles.ToString(), cols[6], ty, textPaint);
            canvas.DrawText(s.StarsText, cols[7], ty, goldPaint);
            tblY += 46f;
        }

        doc.FinishPage(page);

        // Page 2: Season Fairness, Position Breakdown & End-of-Year Accolades
        var page2Info = new PdfDocument.PageInfo.Builder(PageW, PageH, 2).Create()!;
        var page2 = doc.StartPage(page2Info)!;
        var c2 = page2.Canvas!;
        c2.DrawColor(AndroidColor.ParseColor("#0F172A"));

        c2.DrawText($"{report.SeasonName} — Fairness & Trophies", 60f, 100f, titlePaint);
        c2.DrawText("PLAYING TIME FAIRNESS & END-OF-YEAR ACCOLADES", 60f, 144f, goldPaint);

        // Fairness summary box
        var fBox = new AndroidRectF(60, 175, PageW - 60, 350);
        fill.Color = AndroidColor.ParseColor("#1E293B");
        stroke.Color = AndroidColor.ParseColor("#2DD4BF");
        c2.DrawRoundRect(fBox, 16, 16, fill);
        c2.DrawRoundRect(fBox, 16, 16, stroke);

        c2.DrawText(report.FairnessSummaryText, 85f, 220f, textPaint);
        c2.DrawText($"Most Field Time: {report.MostFieldTimeText}", 85f, 260f, textPaint);
        c2.DrawText($"Least Field Time: {report.LeastFieldTimeText}", 85f, 296f, textPaint);
        c2.DrawText($"Most Bench Time: {report.MostBenchTimeText}", 85f, 332f, textPaint);

        float fy = 400f;
        c2.DrawText("PLAYER TIME & POSITIONS", 60f, fy, goldPaint);
        fy += 28f;
        foreach (var s in report.PlayerStats.OrderBy(x => x.FieldSeconds).Take(14))
        {
            var posStr = s.PositionBreakdown.Length > 48 ? s.PositionBreakdown[..48] + "…" : s.PositionBreakdown;
            c2.DrawText($"{s.FullName}:  Field {s.FieldMinutesText}  |  Bench {s.BenchMinutesText}  |  {posStr}", 70f, fy, mutedPaint);
            fy += 32f;
        }

        fy += 28f;
        c2.DrawText("END-OF-YEAR ACCOLADES & HIGHLIGHTS", 60f, fy, goldPaint);
        fy += 32f;
        if (report.Accolades.Count == 0)
        {
            c2.DrawText("No accolades recorded yet.", 70f, fy, mutedPaint);
        }
        else
        {
            foreach (var acc in report.Accolades.Take(16))
            {
                if (fy > PageH - 60) break;
                var line = $"{acc.Category} — {acc.PlayerName}" + (string.IsNullOrWhiteSpace(acc.Note) ? $" ({acc.RecordedDate})" : $": {acc.Note} ({acc.RecordedDate})");
                if (line.Length > 84) line = line[..84] + "…";
                c2.DrawText("• " + line, 70f, fy, textPaint);
                fy += 32f;
            }
        }

        doc.FinishPage(page2);
        using (var fs = File.Create(pdfPath))
        {
            doc.WriteTo(fs);
        }
        doc.Close();

        var previews = RenderPdfPreviewImages(pdfPath, $"summary_preview_{safeSeason}");
        return new ExportArtifact
        {
            Title = $"Season Summary — {report.SeasonName}",
            FormatBadge = "PDF REPORT",
            FilePath = pdfPath,
            PreviewImagePaths = previews
        };
#else
        return CreateTextArtifact($"Season Summary — {report.SeasonName}", "TEXT", $"SeasonSummary_{safeSeason}.txt", report.SeasonName);
#endif
    }

#if ANDROID
    private static void DrawKpiBox(Canvas canvas, AndroidRectF rect, string label, string value, string sub, string accentHex)
    {
        using var fill = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#1E293B") };
        using var stroke = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor(accentHex), StrokeWidth = 3f };
        stroke.SetStyle(AndroidPaint.Style.Stroke);
        canvas.DrawRoundRect(rect, 14, 14, fill);
        canvas.DrawRoundRect(rect, 14, 14, stroke);

        using var lblP = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor(accentHex), TextSize = 19f };
        lblP.SetTypeface(Typeface.DefaultBold);
        using var valP = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F8FAFC"), TextSize = 34f };
        valP.SetTypeface(Typeface.DefaultBold);
        using var subP = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#94A3B8"), TextSize = 18f };

        canvas.DrawText(label, rect.Left + 22f, rect.Top + 34f, lblP);
        canvas.DrawText(value, rect.Left + 22f, rect.Top + 80f, valP);
        canvas.DrawText(sub, rect.Left + 22f, rect.Top + 110f, subP);
    }

    private static void DrawPlayerCardOnCanvas(Canvas canvas, Player p, AndroidRectF rect)
    {
        var accentColor = AndroidColor.ParseColor(p.CardBorderHex);
        var hdrColor = AndroidColor.ParseColor(p.CardHeaderHex);

        using var fill = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#131C2E") };
        using var border = new AndroidPaint(PaintFlags.AntiAlias) { Color = accentColor, StrokeWidth = 8f };
        border.SetStyle(AndroidPaint.Style.Stroke);

        canvas.DrawRoundRect(rect, 22, 22, fill);
        canvas.DrawRoundRect(rect, 22, 22, border);

        // Inner thin ornate frame (Yu-Gi-Oh / collector nod)
        var inner = new AndroidRectF(rect.Left + 12, rect.Top + 12, rect.Right - 12, rect.Bottom - 12);
        border.StrokeWidth = 2f;
        canvas.DrawRoundRect(inner, 14, 14, border);

        // Top header bar
        fill.Color = hdrColor;
        var hdrRect = new AndroidRectF(rect.Left + 16, rect.Top + 16, rect.Right - 16, rect.Top + 96);
        canvas.DrawRoundRect(hdrRect, 12, 12, fill);

        using var posPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = accentColor, TextSize = 26f };
        posPaint.SetTypeface(Typeface.DefaultBold);
        using var ovrPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F8FAFC"), TextSize = 36f };
        ovrPaint.SetTypeface(Typeface.DefaultBold);
        using var starPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F59E0B"), TextSize = 28f, TextAlign = AndroidPaint.Align.Right };
        starPaint.SetTypeface(Typeface.DefaultBold);
        using var tierPaint = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#CBD5E1"), TextSize = 18f, TextAlign = AndroidPaint.Align.Right };

        canvas.DrawText($"{p.DisplayPosition}  {p.DisplayJersey}", hdrRect.Left + 18f, hdrRect.Top + 34f, posPaint);
        canvas.DrawText($"OVR {p.OverallRating}", hdrRect.Left + 18f, hdrRect.Top + 72f, ovrPaint);
        canvas.DrawText(p.StarDisplay, hdrRect.Right - 18f, hdrRect.Top + 42f, starPaint);
        canvas.DrawText(p.CardTierLabel, hdrRect.Right - 18f, hdrRect.Top + 70f, tierPaint);

        // Portrait frame
        var portRect = new AndroidRectF(rect.Left + 54, rect.Top + 114, rect.Right - 54, rect.Top + 414);
        fill.Color = AndroidColor.ParseColor("#0B1120");
        canvas.DrawRoundRect(portRect, 14, 14, fill);
        border.StrokeWidth = 3f;
        canvas.DrawRoundRect(portRect, 14, 14, border);

        using var portraitBmp = LoadPlayerBitmap(p);
        if (portraitBmp != null)
        {
            canvas.Save();
            using var clip = new Android.Graphics.Path();
            clip.AddRoundRect(portRect, 14, 14, Android.Graphics.Path.Direction.Cw!);
            canvas.ClipPath(clip);

            // Aspect-fit / fill center
            float scale = Math.Max(portRect.Width() / portraitBmp.Width, portRect.Height() / portraitBmp.Height);
            float dw = portraitBmp.Width * scale;
            float dh = portraitBmp.Height * scale;
            float dx = portRect.CenterX() - dw / 2f;
            float dy = portRect.CenterY() - dh / 2f;
            canvas.DrawBitmap(portraitBmp, null, new AndroidRectF(dx, dy, dx + dw, dy + dh), null);
            canvas.Restore();
        }

        // Player Name Banner
        var nameRect = new AndroidRectF(rect.Left + 24, rect.Top + 432, rect.Right - 24, rect.Top + 492);
        fill.Color = AndroidColor.ParseColor("#1E293B");
        canvas.DrawRoundRect(nameRect, 10, 10, fill);

        using var namePaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#F8FAFC"),
            TextSize = 30f,
            TextAlign = AndroidPaint.Align.Center
        };
        namePaint.SetTypeface(Typeface.DefaultBold);
        var nm = p.UpperFullName.Length > 20 ? p.UpperFullName[..20] + "…" : p.UpperFullName;
        canvas.DrawText(nm, nameRect.CenterX(), nameRect.Top + 41f, namePaint);

        // 2-column stats grid
        float statsTop = rect.Top + 516f;
        float col1X = rect.Left + 44f;
        float col2X = rect.CenterX() + 24f;
        using var statLbl = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#94A3B8"), TextSize = 24f };
        statLbl.SetTypeface(Typeface.DefaultBold);
        using var statVal = new AndroidPaint(PaintFlags.AntiAlias) { Color = AndroidColor.ParseColor("#F8FAFC"), TextSize = 28f };
        statVal.SetTypeface(Typeface.DefaultBold);

        void DrawStat(float x, float y, string lbl, string val)
        {
            canvas.DrawText(lbl, x, y, statLbl);
            canvas.DrawText(val, x + 96f, y, statVal);
        }

        DrawStat(col1X, statsTop + 28f, "GMS", p.GamesPlayed.ToString());
        DrawStat(col2X, statsTop + 28f, "ATT", p.AttendanceText);
        DrawStat(col1X, statsTop + 74f, "GLS", p.Goals.ToString());
        DrawStat(col2X, statsTop + 74f, "AST", p.Assists.ToString());
        DrawStat(col1X, statsTop + 120f, "TCK", p.Tackles.ToString());
        DrawStat(col2X, statsTop + 120f, "MVP", p.MvpStars.ToString());

        using var footPaint = new AndroidPaint(PaintFlags.AntiAlias)
        {
            Color = AndroidColor.ParseColor("#2DD4BF"),
            TextSize = 18f,
            TextAlign = AndroidPaint.Align.Center
        };
        footPaint.SetTypeface(Typeface.DefaultBold);
        var timeFoot = $"FIELD {p.FieldMinutesText}  •  BENCH {p.BenchMinutesText}";
        canvas.DrawText(timeFoot, rect.CenterX(), statsTop + 162f, footPaint);

        if (!string.IsNullOrWhiteSpace(p.TopAccoladesText))
        {
            footPaint.Color = AndroidColor.ParseColor("#F59E0B");
            footPaint.TextSize = 16f;
            var accTxt = p.TopAccoladesText.Length > 34 ? p.TopAccoladesText[..34] + "…" : p.TopAccoladesText;
            canvas.DrawText(accTxt, rect.CenterX(), statsTop + 188f, footPaint);
        }
    }

    private static Bitmap? LoadPlayerBitmap(Player p)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(p.PhotoPath) && File.Exists(p.PhotoPath))
            {
                return BitmapFactory.DecodeFile(p.PhotoPath);
            }
            var ctx = Android.App.Application.Context;
            var resName = (p.SilhouetteType ?? "Neutral") switch
            {
                "Male" => "silhouette_male",
                "Female" => "silhouette_female",
                _ => "silhouette_neutral"
            };
            int resId = ctx.Resources!.GetIdentifier(resName, "drawable", ctx.PackageName);
            if (resId != 0)
            {
                return BitmapFactory.DecodeResource(ctx.Resources, resId);
            }
        }
        catch { }
        return null;
    }

    private static List<string> RenderPdfPreviewImages(string pdfPath, string prefix)
    {
        var paths = new List<string>();
        try
        {
            using var file = new Java.IO.File(pdfPath);
            using var pfd = ParcelFileDescriptor.Open(file, ParcelFileMode.ReadOnly)!;
            using var renderer = new PdfRenderer(pfd);
            int count = Math.Min(renderer.PageCount, 6);
            for (int i = 0; i < count; i++)
            {
                using var page = renderer.OpenPage(i)!;
                using var bmp = Bitmap.CreateBitmap(page.Width, page.Height, Bitmap.Config.Argb8888!)!;
                using var c = new Canvas(bmp);
                c.DrawColor(AndroidColor.ParseColor("#0F172A"));
                page.Render(bmp, null, null, PdfRenderMode.ForDisplay);
                var imgPath = System.IO.Path.Combine(FileSystem.CacheDirectory, $"{prefix}_p{i + 1}.png");
                using var fs = File.Create(imgPath);
                bmp.Compress(Bitmap.CompressFormat.Png!, 90, fs);
                paths.Add(imgPath);
            }
        }
        catch { }
        return paths;
    }
#endif
}
