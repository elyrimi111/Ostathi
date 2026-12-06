using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace Ostathi;

public class ExportService
{
    private readonly AppDbContext _context;

    public ExportService(AppDbContext context)
    {
        _context = context;
    }

    private sealed class SheetRowData
    {
        public int Serial { get; set; }
        public string AcademicId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string StudySystem { get; set; } = "النظام العام";
        public string[] Sessions { get; set; } = new string[12];
        public double AttendanceScore { get; set; }
        public double AssignmentScore { get; set; }
        public double MidtermScore { get; set; }
        public double FinalScore { get; set; }
        public double TotalScore { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    private async Task<List<SheetRowData>> BuildSheetRowsAsync(int groupId, int subjectId)
    {
        var groupSubject = await _context.GroupSubjects
            .AsNoTracking()
            .FirstOrDefaultAsync(gs => gs.GroupId == groupId && gs.SubjectId == subjectId);

        var students = await _context.Students
            .AsNoTracking()
            .Where(s => s.GroupId == groupId)
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync();

        var grades = groupSubject != null
            ? await _context.SubjectGroupStudentGrades
                .AsNoTracking()
                .Where(g => g.GroupSubjectId == groupSubject.Id)
                .ToListAsync()
            : new List<SubjectGroupStudentGrade>();

        var gradesByStudentId = grades
            .GroupBy(g => g.StudentId)
            .ToDictionary(grp => grp.Key, grp => grp.First());

        var rows = new List<SheetRowData>(students.Count);
        int index = 1;

        foreach (var student in students)
        {
            gradesByStudentId.TryGetValue(student.Id, out var grade);

            var fullName = $"{student.FirstName} {student.SecondName} {student.ThirdName} {student.LastName}".Trim();

            double attendance = grade?.Attendance ?? 0;
            double assignments = grade?.Assignments ?? 0;
            double midterm = grade?.Midterm ?? 0;
            double finalExam = grade?.Final ?? 0;
            double total = grade != null ? grade.Total : (attendance + assignments + midterm + finalExam);

            string studySystem = "النظام العام";
            if (!string.IsNullOrWhiteSpace(groupSubject?.Notes))
            {
                string notesText = groupSubject!.Notes!.Trim();
                if (notesText.Contains("موازي", StringComparison.OrdinalIgnoreCase))
                {
                    studySystem = "النظام الموازي";
                }
                else if (notesText.Contains("عام", StringComparison.OrdinalIgnoreCase))
                {
                    studySystem = "النظام العام";
                }
                else if (!notesText.Contains("فصل", StringComparison.OrdinalIgnoreCase))
                {
                    studySystem = notesText;
                }
            }

            var sessions = new string[12];
            for (int i = 0; i < 12; i++)
            {
                sessions[i] = string.Empty;
            }

            rows.Add(new SheetRowData
            {
                Serial = index++,
                AcademicId = student.AcademicId ?? string.Empty,
                StudentName = fullName,
                StudySystem = studySystem,
                Sessions = sessions,
                AttendanceScore = attendance,
                AssignmentScore = assignments,
                MidtermScore = midterm,
                FinalScore = finalExam,
                TotalScore = total,
                Notes = string.Empty
            });
        }

        return rows;
    }

    // Export student grades sheet to Right-to-Left (.xls SpreadsheetML) with full Arabic support.
    public async Task ExportToExcelAsync(int groupId, int subjectId)
    {
        try
        {
            var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupId);
            var subject = await _context.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
            var rows = await BuildSheetRowsAsync(groupId, subjectId);

            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();

            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine(" xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
            sb.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
            sb.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");

            sb.AppendLine(" <Styles>");
            sb.AppendLine("  <Style ss:ID=\"Default\" ss:Name=\"Normal\">");
            sb.AppendLine("   <Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/>");
            sb.AppendLine("   <Font ss:FontName=\"Tahoma\" ss:Size=\"10\"/>");
            sb.AppendLine("  </Style>");
            sb.AppendLine("  <Style ss:ID=\"Header\">");
            sb.AppendLine("   <Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\" ss:WrapText=\"1\"/>");
            sb.AppendLine("   <Font ss:FontName=\"Tahoma\" ss:Size=\"10\" ss:Bold=\"1\"/>");
            sb.AppendLine("   <Interior ss:Color=\"#E5E7EB\" ss:Pattern=\"Solid\"/>");
            sb.AppendLine("   <Borders>");
            sb.AppendLine("    <Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("   </Borders>");
            sb.AppendLine("  </Style>");
            sb.AppendLine("  <Style ss:ID=\"CellCenter\">");
            sb.AppendLine("   <Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/>");
            sb.AppendLine("   <Font ss:FontName=\"Tahoma\" ss:Size=\"10\"/>");
            sb.AppendLine("   <Borders>");
            sb.AppendLine("    <Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("   </Borders>");
            sb.AppendLine("  </Style>");
            sb.AppendLine("  <Style ss:ID=\"CellRight\">");
            sb.AppendLine("   <Alignment ss:Horizontal=\"Right\" ss:Vertical=\"Center\"/>");
            sb.AppendLine("   <Font ss:FontName=\"Tahoma\" ss:Size=\"10\"/>");
            sb.AppendLine("   <Borders>");
            sb.AppendLine("    <Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("   </Borders>");
            sb.AppendLine("  </Style>");
            sb.AppendLine("  <Style ss:ID=\"TotalCell\">");
            sb.AppendLine("   <Alignment ss:Horizontal=\"Center\" ss:Vertical=\"Center\"/>");
            sb.AppendLine("   <Font ss:FontName=\"Tahoma\" ss:Size=\"10\" ss:Bold=\"1\"/>");
            sb.AppendLine("   <Borders>");
            sb.AppendLine("    <Border ss:Position=\"Bottom\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Left\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Right\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("    <Border ss:Position=\"Top\" ss:LineStyle=\"Continuous\" ss:Weight=\"1\"/>");
            sb.AppendLine("   </Borders>");
            sb.AppendLine("  </Style>");
            sb.AppendLine(" </Styles>");

            string sheetName = SanitizeSheetName(subject?.Name ?? "الكشف");
            sb.AppendLine($" <Worksheet ss:Name=\"{EscapeXml(sheetName)}\" ss:RightToLeft=\"1\">");
            sb.AppendLine("  <Table>");
            sb.AppendLine("   <Column ss:Width=\"36\"/>");
            sb.AppendLine("   <Column ss:Width=\"95\"/>");
            sb.AppendLine("   <Column ss:Width=\"190\"/>");
            sb.AppendLine("   <Column ss:Width=\"85\"/>");
            sb.AppendLine("   <Column ss:Width=\"70\"/>");
            sb.AppendLine("   <Column ss:Width=\"70\"/>");
            sb.AppendLine("   <Column ss:Width=\"85\"/>");
            sb.AppendLine("   <Column ss:Width=\"65\"/>");
            sb.AppendLine("   <Column ss:Width=\"110\"/>");

            string[] headers =
            {
                "م",
                "رقم القيد",
                "اسم الطالب",
                "النظام",
                "درجة الحضور",
                "درجة التكليف",
                "درجة الاختبار النصفي",
                "المجموع",
                "ملاحظات"
            };

            sb.AppendLine("   <Row ss:Height=\"26\">");
            foreach (var h in headers)
            {
                sb.AppendLine($"    <Cell ss:StyleID=\"Header\"><Data ss:Type=\"String\">{EscapeXml(h)}</Data></Cell>");
            }
            sb.AppendLine("   </Row>");

            foreach (var row in rows)
            {
                sb.AppendLine("   <Row ss:Height=\"22\">");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"Number\">{row.Serial}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"String\">{EscapeXml(row.AcademicId)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellRight\"><Data ss:Type=\"String\">{EscapeXml(row.StudentName)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"String\">{EscapeXml(row.StudySystem)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"Number\">{row.AttendanceScore.ToString("0.##", inv)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"Number\">{row.AssignmentScore.ToString("0.##", inv)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellCenter\"><Data ss:Type=\"Number\">{row.MidtermScore.ToString("0.##", inv)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"TotalCell\"><Data ss:Type=\"Number\">{row.TotalScore.ToString("0.##", inv)}</Data></Cell>");
                sb.AppendLine($"    <Cell ss:StyleID=\"CellRight\"><Data ss:Type=\"String\">{EscapeXml(row.Notes)}</Data></Cell>");
                sb.AppendLine("   </Row>");
            }

            sb.AppendLine("  </Table>");
            sb.AppendLine("  <WorksheetOptions xmlns=\"urn:schemas-microsoft-com:office:excel\">");
            sb.AppendLine("   <DisplayRightToLeft/>");
            sb.AppendLine("  </WorksheetOptions>");
            sb.AppendLine(" </Worksheet>");
            sb.AppendLine("</Workbook>");

            var safeGroup = SanitizeFileName(group?.Name ?? "Group");
            var safeSubject = SanitizeFileName(subject?.Name ?? "Subject");
            var fileName = $"{safeGroup}_{safeSubject}_Sheet.xls";
            var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

            await File.WriteAllTextAsync(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            await ShareFileAsync(filePath, "تصدير تقرير Excel");
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"تعذر تصدير ملف الإكسل: {ex.Message}");
        }
    }

    // Export formatted HTML report matching the college roster sheet.
    public async Task ExportToHtmlReportAsync(int groupId, int subjectId)
    {
        try
        {
            var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupId);
            var subject = await _context.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
            var rows = await BuildSheetRowsAsync(groupId, subjectId);

            var html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang=\"ar\" dir=\"rtl\">");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset=\"utf-8\" />");
            html.AppendLine("<title>كشف رصد الحضور والدرجات</title>");
            html.AppendLine("<style>");
            html.AppendLine("@page { size: A4 landscape; margin: 10mm; }");
            html.AppendLine("body { font-family: Tahoma, Arial, sans-serif; margin: 12px; color: #111; direction: rtl; font-size: 11px; }");
            html.AppendLine(".banner { border: 1.5px solid #222; background: #f3f4f6; padding: 8px 12px; margin-bottom: 8px; }");
            html.AppendLine(".banner-title { font-size: 14px; font-weight: bold; text-align: center; margin-bottom: 4px; }");
            html.AppendLine(".banner-meta { display: flex; justify-content: space-between; flex-wrap: wrap; gap: 8px; font-size: 11px; }");
            html.AppendLine("table { width: 100%; border-collapse: collapse; }");
            html.AppendLine("th, td { border: 1px solid #333; padding: 4px 5px; text-align: center; }");
            html.AppendLine("th.name-col, td.name-col { text-align: right; }");
            html.AppendLine("th { background-color: #e5e7eb; font-weight: bold; }");
            html.AppendLine(".att-col { width: 20px; font-size: 10px; }");
            html.AppendLine("</style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");
            html.AppendLine("<div class=\"banner\">");
            html.AppendLine($"<div class=\"banner-title\">كشف أسماء الطلاب والحضور والدرجات — {EscapeHtml(group?.Name ?? "المجموعة")}</div>");
            html.AppendLine($"<div class=\"banner-meta\"><span>المجموعة: <strong>{EscapeHtml(group?.Name ?? "غير معروف")}</strong></span><span>المقرر: <strong>{EscapeHtml(subject?.Name ?? "غير معروف")}</strong></span><span>التاريخ: <strong>{DateTime.Now:yyyy-MM-dd}</strong></span></div>");
            html.AppendLine("</div>");
            html.AppendLine("<table>");
            html.AppendLine("<thead>");
            html.AppendLine("<tr>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:30px;\">م</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:85px;\">رقم القيد</th>");
            html.AppendLine("<th rowspan=\"2\" class=\"name-col\" style=\"min-width:150px;\">اسم الطالب</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:75px;\">النظام</th>");
            html.AppendLine("<th colspan=\"12\">كشف الحضور</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:52px;\">درجة الحضور</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:52px;\">درجة التكليف</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:58px;\">درجة الاختبار النصفي</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:52px;\">المجموع</th>");
            html.AppendLine("<th rowspan=\"2\" style=\"width:75px;\">ملاحظات</th>");
            html.AppendLine("</tr>");
            html.AppendLine("<tr>");
            for (int n = 1; n <= 12; n++)
            {
                html.AppendLine($"<th class=\"att-col\">{n}</th>");
            }
            html.AppendLine("</tr>");
            html.AppendLine("</thead>");
            html.AppendLine("<tbody>");

            foreach (var row in rows)
            {
                html.Append("<tr>");
                html.Append($"<td>{row.Serial}</td>");
                html.Append($"<td>{EscapeHtml(row.AcademicId)}</td>");
                html.Append($"<td class=\"name-col\">{EscapeHtml(row.StudentName)}</td>");
                html.Append($"<td>{EscapeHtml(row.StudySystem)}</td>");
                for (int i = 0; i < 12; i++)
                {
                    html.Append($"<td class=\"att-col\">{EscapeHtml(row.Sessions[i])}</td>");
                }
                html.Append($"<td>{row.AttendanceScore:0.##}</td>");
                html.Append($"<td>{row.AssignmentScore:0.##}</td>");
                html.Append($"<td>{row.MidtermScore:0.##}</td>");
                html.Append($"<td><strong>{row.TotalScore:0.##}</strong></td>");
                html.Append($"<td>{EscapeHtml(row.Notes)}</td>");
                html.AppendLine("</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
            html.AppendLine("</body>");
            html.AppendLine("</html>");

            var safeGroup = SanitizeFileName(group?.Name ?? "Group");
            var safeSubject = SanitizeFileName(subject?.Name ?? "Subject");
            var fileName = $"{safeGroup}_{safeSubject}_Sheet.html";
            var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

            await File.WriteAllTextAsync(filePath, html.ToString(), Encoding.UTF8);

            await ShareFileAsync(filePath, "تصدير التقرير");
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"تعذر تصدير التقرير: {ex.Message}");
        }
    }

    // Export formatted PDF report matching the college roster sheet with full Arabic support.
    public async Task ExportToPdfAsync(int groupId, int subjectId)
    {
        try
        {
            var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupId);
            var subject = await _context.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
            var rows = await BuildSheetRowsAsync(groupId, subjectId);

            var safeGroup = SanitizeFileName(group?.Name ?? "Group");
            var safeSubject = SanitizeFileName(subject?.Name ?? "Subject");
            var fileName = $"{safeGroup}_{safeSubject}_Sheet.pdf";
            var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

            string groupTitle = string.IsNullOrWhiteSpace(group?.Name) ? "المجموعة" : group!.Name;
            string subjectTitle = string.IsNullOrWhiteSpace(subject?.Name) ? "المقرر" : subject!.Name;

            if (OperatingSystem.IsAndroid())
            {
                await Task.Run(() => GenerateAndroidRosterPdf(filePath, groupTitle, subjectTitle, rows));
            }
            else
            {
                byte[] pdfBytes = BuildSimplePdfBytes(groupTitle, subjectTitle, rows);
                await File.WriteAllBytesAsync(filePath, pdfBytes);
            }

            await ShareFileAsync(filePath, "تصدير تقرير PDF");
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"تعذر تصدير ملف PDF: {ex.Message}");
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android")]
    private static void GenerateAndroidRosterPdf(
        string filePath,
        string groupName,
        string subjectName,
        List<SheetRowData> rows)
    {
        const int pageWidth = 842;
        const int pageHeight = 595;
        const float margin = 14f;
        const float rowHeight = 20f;
        const float topHeaderHeight = 16f;
        const float subHeaderHeight = 15f;

        var pdfDocument = new Android.Graphics.Pdf.PdfDocument();

        var normalTypeface = Android.Graphics.Typeface.Create(Android.Graphics.Typeface.SansSerif, Android.Graphics.TypefaceStyle.Normal);
        var boldTypeface = Android.Graphics.Typeface.Create(Android.Graphics.Typeface.SansSerif, Android.Graphics.TypefaceStyle.Bold);

        var titleBannerBg = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Rgb(235, 238, 242)
        };
        titleBannerBg.SetStyle(Android.Graphics.Paint.Style.Fill);

        var headerFill = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Rgb(220, 226, 232)
        };
        headerFill.SetStyle(Android.Graphics.Paint.Style.Fill);

        var gridStroke = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Rgb(40, 40, 40),
            StrokeWidth = 0.8f
        };
        gridStroke.SetStyle(Android.Graphics.Paint.Style.Stroke);

        var titlePaint = new Android.Text.TextPaint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Black,
            TextSize = 11.5f
        };
        titlePaint.SetTypeface(boldTypeface);

        var metaPaint = new Android.Text.TextPaint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Rgb(30, 30, 30),
            TextSize = 8.5f
        };
        metaPaint.SetTypeface(normalTypeface);

        var headerPaint = new Android.Text.TextPaint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Black,
            TextSize = 7.8f
        };
        headerPaint.SetTypeface(boldTypeface);

        var cellPaint = new Android.Text.TextPaint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Black,
            TextSize = 8f
        };
        cellPaint.SetTypeface(normalTypeface);

        var boldCellPaint = new Android.Text.TextPaint(Android.Graphics.PaintFlags.AntiAlias)
        {
            Color = Android.Graphics.Color.Black,
            TextSize = 8.2f
        };
        boldCellPaint.SetTypeface(boldTypeface);

        float[] widths =
        {
            22f,
            68f,
            172f,
            56f,
            16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f,
            40f,
            40f,
            46f,
            40f,
            140f
        };

        void DrawCellText(
            Android.Graphics.Canvas canvas,
            string text,
            Android.Text.TextPaint paint,
            float left,
            float top,
            float width,
            float height,
            Android.Text.Layout.Alignment align)
        {
            string safe = text ?? string.Empty;
            int maxW = Math.Max(1, (int)(width - 3f));

            Android.Text.StaticLayout layout;
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.M)
            {
                layout = Android.Text.StaticLayout.Builder.Obtain(safe, 0, safe.Length, paint, maxW)
                    .SetAlignment(align)
                    .SetTextDirection(Android.Text.TextDirectionHeuristics.Rtl)
                    .SetIncludePad(false)
                    .Build();
            }
            else
            {
#pragma warning disable CS0618
                layout = new Android.Text.StaticLayout(safe, paint, maxW, align, 1.0f, 0.0f, false);
#pragma warning restore CS0618
            }

            float dy = top + Math.Max(1f, (height - layout.Height) / 2f);
            canvas.Save();
            canvas.Translate(left + 1.5f, dy);
            layout.Draw(canvas);
            canvas.Restore();
        }

        float DrawHeaderBlock(Android.Graphics.Canvas canvas, int pageNo)
        {
            float y = margin;
            float rightEdge = pageWidth - margin;
            float totalTableWidth = widths.Sum();

            canvas.DrawRect(margin, y, rightEdge, y + 20f, titleBannerBg);
            canvas.DrawRect(margin, y, rightEdge, y + 20f, gridStroke);
            DrawCellText(
                canvas,
                $"كشف أسماء الطلاب والحضور والدرجات — {groupName}",
                titlePaint,
                margin,
                y,
                totalTableWidth,
                20f,
                Android.Text.Layout.Alignment.AlignCenter);
            y += 20f;

            canvas.DrawRect(margin, y, rightEdge, y + 16f, titleBannerBg);
            canvas.DrawRect(margin, y, rightEdge, y + 16f, gridStroke);
            DrawCellText(
                canvas,
                $"المجموعة: {groupName}     |     المقرر: {subjectName}     |     التاريخ: {DateTime.Now:yyyy-MM-dd}     |     صفحة {pageNo}",
                metaPaint,
                margin,
                y,
                totalTableWidth,
                16f,
                Android.Text.Layout.Alignment.AlignNormal);
            y += 18f;

            float[] colLefts = new float[widths.Length];
            float cursorRight = rightEdge;
            for (int c = 0; c < widths.Length; c++)
            {
                colLefts[c] = cursorRight - widths[c];
                cursorRight = colLefts[c];
            }

            for (int c = 0; c < widths.Length; c++)
            {
                if (c >= 4 && c <= 15) continue;

                float l = colLefts[c];
                float r = l + widths[c];
                canvas.DrawRect(l, y, r, y + topHeaderHeight + subHeaderHeight, headerFill);
                canvas.DrawRect(l, y, r, y + topHeaderHeight + subHeaderHeight, gridStroke);

                string label = c switch
                {
                    0 => "م",
                    1 => "رقم القيد",
                    2 => "اسم الطالب",
                    3 => "النظام",
                    16 => "درجة الحضور",
                    17 => "درجة التكليف",
                    18 => "الاختبار النصفي",
                    19 => "المجموع",
                    20 => "ملاحظات",
                    _ => string.Empty
                };

                var align = c == 2 ? Android.Text.Layout.Alignment.AlignNormal : Android.Text.Layout.Alignment.AlignCenter;
                DrawCellText(canvas, label, headerPaint, l, y, widths[c], topHeaderHeight + subHeaderHeight, align);
            }

            float attLeft = colLefts[15];
            float attRight = colLefts[4] + widths[4];
            canvas.DrawRect(attLeft, y, attRight, y + topHeaderHeight, headerFill);
            canvas.DrawRect(attLeft, y, attRight, y + topHeaderHeight, gridStroke);
            DrawCellText(canvas, "كشف الحضور", headerPaint, attLeft, y, attRight - attLeft, topHeaderHeight, Android.Text.Layout.Alignment.AlignCenter);

            float sessionTop = y + topHeaderHeight;
            for (int s = 0; s < 12; s++)
            {
                int colIdx = 4 + s;
                float l = colLefts[colIdx];
                float r = l + widths[colIdx];
                canvas.DrawRect(l, sessionTop, r, sessionTop + subHeaderHeight, headerFill);
                canvas.DrawRect(l, sessionTop, r, sessionTop + subHeaderHeight, gridStroke);
                DrawCellText(canvas, (s + 1).ToString(CultureInfo.InvariantCulture), headerPaint, l, sessionTop, widths[colIdx], subHeaderHeight, Android.Text.Layout.Alignment.AlignCenter);
            }

            return y + topHeaderHeight + subHeaderHeight;
        }

        int pageNumber = 1;
        int rowIdx = 0;

        try
        {
            while (rowIdx < rows.Count || pageNumber == 1)
            {
                var pageInfo = new Android.Graphics.Pdf.PdfDocument.PageInfo.Builder(pageWidth, pageHeight, pageNumber).Create();
                var page = pdfDocument.StartPage(pageInfo);
                var canvas = page.Canvas!;

                float currentY = DrawHeaderBlock(canvas, pageNumber);

                float rightEdge = pageWidth - margin;
                float[] colLefts = new float[widths.Length];
                float cursorRight = rightEdge;
                for (int c = 0; c < widths.Length; c++)
                {
                    colLefts[c] = cursorRight - widths[c];
                    cursorRight = colLefts[c];
                }

                if (rows.Count == 0)
                {
                    pdfDocument.FinishPage(page);
                    break;
                }

                while (rowIdx < rows.Count && currentY + rowHeight <= pageHeight - margin - 14f)
                {
                    var r = rows[rowIdx];

                    for (int c = 0; c < widths.Length; c++)
                    {
                        float l = colLefts[c];
                        float rEdge = l + widths[c];
                        canvas.DrawRect(l, currentY, rEdge, currentY + rowHeight, gridStroke);

                        string val;
                        Android.Text.TextPaint paint = cellPaint;
                        var align = Android.Text.Layout.Alignment.AlignCenter;

                        if (c == 0)
                        {
                            val = r.Serial.ToString(CultureInfo.InvariantCulture);
                        }
                        else if (c == 1)
                        {
                            val = r.AcademicId;
                        }
                        else if (c == 2)
                        {
                            val = r.StudentName;
                            align = Android.Text.Layout.Alignment.AlignNormal;
                        }
                        else if (c == 3)
                        {
                            val = r.StudySystem;
                        }
                        else if (c >= 4 && c <= 15)
                        {
                            val = r.Sessions[c - 4];
                        }
                        else if (c == 16)
                        {
                            val = r.AttendanceScore.ToString("0.##", CultureInfo.InvariantCulture);
                        }
                        else if (c == 17)
                        {
                            val = r.AssignmentScore.ToString("0.##", CultureInfo.InvariantCulture);
                        }
                        else if (c == 18)
                        {
                            val = r.MidtermScore.ToString("0.##", CultureInfo.InvariantCulture);
                        }
                        else if (c == 19)
                        {
                            val = r.TotalScore.ToString("0.##", CultureInfo.InvariantCulture);
                            paint = boldCellPaint;
                        }
                        else
                        {
                            val = r.Notes;
                            align = Android.Text.Layout.Alignment.AlignNormal;
                        }

                        DrawCellText(canvas, val, paint, l, currentY, widths[c], rowHeight, align);
                    }

                    currentY += rowHeight;
                    rowIdx++;
                }

                float footerY = pageHeight - margin - 12f;
                DrawCellText(canvas, "دكتور/ة المقرر: .........................", metaPaint, pageWidth - margin - 240f, footerY, 240f, 12f, Android.Text.Layout.Alignment.AlignNormal);
                DrawCellText(canvas, "المندوب: .........................", metaPaint, margin, footerY, 220f, 12f, Android.Text.Layout.Alignment.AlignNormal);

                pdfDocument.FinishPage(page);
                pageNumber++;

                if (rowIdx >= rows.Count)
                    break;
            }

            using var outStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            pdfDocument.WriteTo(outStream);
        }
        finally
        {
            pdfDocument.Close();
        }
    }

    private static byte[] BuildSimplePdfBytes(
        string groupName,
        string subjectName,
        List<SheetRowData> rows)
    {
        var inv = CultureInfo.InvariantCulture;
        var streamLines = new List<string>
        {
            "BT",
            "/F1 12 Tf",
            "36 555 Td",
            $"(Roster Sheet - Group: {EscapePdfText(groupName)} | Subject: {EscapePdfText(subjectName)}) Tj",
            "/F1 9 Tf",
            "0 -16 Td",
            $"(Date: {DateTime.Now:yyyy-MM-dd}) Tj",
            "0 -18 Td",
            "(# | ID | Student | System | Attendance | Assignment | Midterm | Total | Notes) Tj"
        };

        foreach (var row in rows)
        {
            string line = $"{row.Serial} | {row.AcademicId} | {row.StudentName} | {row.StudySystem} | " +
                          $"{row.AttendanceScore.ToString("0.##", inv)} | {row.AssignmentScore.ToString("0.##", inv)} | " +
                          $"{row.MidtermScore.ToString("0.##", inv)} | {row.TotalScore.ToString("0.##", inv)} | {row.Notes}";
            streamLines.Add("0 -14 Td");
            streamLines.Add($"({EscapePdfText(line)}) Tj");
        }

        streamLines.Add("ET");

        string contentStream = string.Join("\n", streamLines);
        byte[] contentBytes = Encoding.ASCII.GetBytes(contentStream);

        var objects = new List<string>
        {
            "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>\nendobj\n",
            "4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n",
            $"5 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n{contentStream}\nendstream\nendobj\n"
        };

        using var ms = new MemoryStream();
        var ascii = Encoding.ASCII;

        void WriteAscii(string s)
        {
            var b = ascii.GetBytes(s);
            ms.Write(b, 0, b.Length);
        }

        WriteAscii("%PDF-1.4\n");

        var offsets = new List<long> { 0 };
        foreach (var obj in objects)
        {
            offsets.Add(ms.Position);
            WriteAscii(obj);
        }

        long xrefStart = ms.Position;
        WriteAscii($"xref\n0 {objects.Count + 1}\n");
        WriteAscii("0000000000 65535 f \n");

        for (int i = 1; i < offsets.Count; i++)
        {
            WriteAscii($"{offsets[i].ToString("D10", inv)} 00000 n \n");
        }

        WriteAscii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF");

        return ms.ToArray();
    }

    private static string EscapePdfText(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c == '\\' || c == '(' || c == ')')
            {
                sb.Append('\\').Append(c);
            }
            else if (c <= 127)
            {
                sb.Append(c);
            }
            else
            {
                sb.Append('?');
            }
        }
        return sb.ToString();
    }

    private static async Task ShareFileAsync(string filePath, string title)
    {
        if (Share.Default != null)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = title,
                    File = new ShareFile(filePath)
                });
            });
        }
    }

    private static async Task ShowErrorAsync(string message)
    {
        if (Shell.Current != null)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.DisplayAlert("خطأ", message, "موافق");
            });
        }
    }

    private static string EscapeXml(string? value) =>
        System.Security.SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;

    private static string EscapeHtml(string? value) =>
        System.Net.WebUtility.HtmlEncode(value ?? string.Empty);

    private static string SanitizeSheetName(string name)
    {
        char[] invalid = { '\\', '/', '?', '*', ':', '[', ']' };
        foreach (char c in invalid)
        {
            name = name.Replace(c, '_');
        }
        name = string.IsNullOrWhiteSpace(name) ? "الكشف" : name.Trim();
        return name.Length > 31 ? name[..31] : name;
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return string.IsNullOrWhiteSpace(name) ? "Report" : name.Trim();
    }
}
