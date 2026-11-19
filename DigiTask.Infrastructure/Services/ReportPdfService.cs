using System.Globalization;
using System.Reflection;
using System.Text;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DigiTask.Infrastructure.Services
{
    public class ReportPdfService : IReportPdfService
    {
        private static readonly byte[]? _cachedLogoBytes;
        private static readonly string _cachedLogoBase64;

        static ReportPdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
            QuestPDF.Settings.ThrowOnMissingFontFamilies = false;

            _cachedLogoBytes = LoadLogoBytes();
            _cachedLogoBase64 = _cachedLogoBytes != null && _cachedLogoBytes.Length > 0
                ? Convert.ToBase64String(_cachedLogoBytes)
                : string.Empty;
        }

        private static byte[]? LoadLogoBytes()
        {
            // 1. Try embedded resource first (guaranteed if compiled into assembly)
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                var resourceName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("logo.png", StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrEmpty(resourceName))
                {
                    using var stream = asm.GetManifestResourceStream(resourceName);
                    if (stream != null)
                    {
                        using var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        var bytes = ms.ToArray();
                        if (bytes.Length > 0) return bytes;
                    }
                }
            }
            catch { }

            // 2. Candidate disk paths
            string[] candidatePaths = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "logo.png"),
                Path.Combine(AppContext.BaseDirectory, "wwwroot", "assets", "logo.png"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "logo.png"),
                Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "assets", "logo.png"),
                @"C:\Users\Lenovo\TMS\task-management-backend\DigiTask.Infrastructure\Assets\logo.png",
                @"C:\Users\Lenovo\TMS\task-management-backend\DigiTask.Api\Assets\logo.png",
                @"C:\Users\Lenovo\TMS\task-management-backend\DigiTask.Api\wwwroot\assets\logo.png",
                @"C:\Users\Lenovo\TMS\task-management\src\assets\digicherry-logo.png"
            };

            foreach (var path in candidatePaths)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        var bytes = File.ReadAllBytes(path);
                        if (bytes.Length > 0) return bytes;
                    }
                }
                catch { }
            }

            // 3. Search up parent directories
            try
            {
                var current = new DirectoryInfo(Directory.GetCurrentDirectory());
                for (int i = 0; i < 5 && current != null; i++)
                {
                    var p1 = Path.Combine(current.FullName, "task-management", "src", "assets", "digicherry-logo.png");
                    if (File.Exists(p1)) return File.ReadAllBytes(p1);

                    var p2 = Path.Combine(current.FullName, "DigiTask.Infrastructure", "Assets", "logo.png");
                    if (File.Exists(p2)) return File.ReadAllBytes(p2);

                    current = current.Parent;
                }
            }
            catch { }

            return null;
        }

        public byte[] GenerateTaskReportPdf(TaskReportDto report, string companyName = "DigiCHERRY Private Limited")
        {
            var summary = report.Summary;
            var employees = report.EmployeeReports ?? new List<EmployeeReportItemDto>();

            if (employees.Count == 0)
            {
                throw new InvalidOperationException("No employee performance data is available for this report.");
            }

            var document = Document.Create(container =>
            {
                int pageIndex = 1;
                foreach (var emp in employees)
                {
                    ComposeEmployeeReport(container, summary, emp, pageIndex++);
                }
            });

            return document.GeneratePdf();
        }

        public byte[] GenerateAllEmployeesSummaryPdf(TaskReportDto report, string companyName = "DigiCHERRY Private Limited")
        {
            var summary = report.Summary ?? new ReportPeriodSummaryDto();
            var employees = (report.EmployeeReports ?? new List<EmployeeReportItemDto>())
                .OrderBy(employee => employee.EmployeeName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (employees.Count == 0)
            {
                throw new InvalidOperationException("No employee performance data is available for this report.");
            }

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.ContinuousSize(PageSizes.A4.Landscape().Width, Unit.Point);
                    page.Margin(20, Unit.Point);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Arial").FontColor(Color.FromHex("#0F172A")));

                    page.Header().Element(c => ComposeAllEmployeesSummaryHeader(c, summary.FilterLabel, employees.Count));
                    page.Content().MinHeight(PageSizes.A4.Landscape().Height - 150, Unit.Point).Column(content =>
                    {
                        content.Item().PaddingTop(8).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2.5f);
                                columns.RelativeColumn(1.7f);
                                columns.RelativeColumn(1.4f);
                                columns.ConstantColumn(42);
                                columns.ConstantColumn(58);
                                columns.ConstantColumn(42);
                                columns.ConstantColumn(64);
                                columns.ConstantColumn(42);
                                columns.ConstantColumn(48);
                                columns.ConstantColumn(40);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(SummaryHeaderCell).Text("EMPLOYEE");
                                header.Cell().Element(SummaryHeaderCell).Text("DEPARTMENT");
                                header.Cell().Element(SummaryHeaderCell).Text("DESIGNATION");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("ASSIGNED");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("COMPLETED");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("OVERDUE");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("IN PROGRESS");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("PENDING");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("ON-TIME");
                                header.Cell().Element(SummaryHeaderCell).AlignCenter().Text("SCORE");
                            });

                            for (var index = 0; index < employees.Count; index++)
                            {
                                var employee = employees[index];
                                var alternate = index % 2 == 1;
                                var employeeName = string.IsNullOrWhiteSpace(employee.EmployeeName) ? "—" : employee.EmployeeName;
                                var departmentName = string.IsNullOrWhiteSpace(employee.DepartmentName) ? "—" : employee.DepartmentName;
                                var designationName = string.IsNullOrWhiteSpace(employee.DesignationName) ? "—" : employee.DesignationName;

                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).Text(employeeName).SemiBold();
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).Text(departmentName);
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).Text(designationName);
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text(employee.TotalAssigned.ToString(CultureInfo.InvariantCulture));
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text(employee.CompletedCount.ToString(CultureInfo.InvariantCulture));
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text(employee.OverdueCount.ToString(CultureInfo.InvariantCulture));
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text(employee.InProgressCount.ToString(CultureInfo.InvariantCulture));
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text(employee.PendingCount.ToString(CultureInfo.InvariantCulture));
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text($"{employee.OnTimeRate.ToString("0.0", CultureInfo.InvariantCulture)}%");
                                table.Cell().Element(cell => SummaryBodyCell(cell, alternate)).AlignCenter().Text(Math.Round(employee.CalculatedScore).ToString("0", CultureInfo.InvariantCulture)).Bold();
                            }
                        });
                    });
                    page.Footer().Element(c => ComposeRunningFooter(c, 1));
                });
            });

            return document.GeneratePdf();
        }

        private static IContainer SummaryHeaderCell(IContainer cell) =>
            cell.Background(Color.FromHex("#182357"))
                .PaddingVertical(7)
                .PaddingHorizontal(5)
                .AlignMiddle()
                .DefaultTextStyle(x => x.FontSize(6.1f).FontColor(Colors.White).Bold());

        private static IContainer SummaryBodyCell(IContainer cell, bool alternate) =>
            cell.Background(alternate ? Color.FromHex("#F8FAFC") : Colors.White)
                .BorderBottom(0.5f)
                .BorderColor(Color.FromHex("#E2E8F0"))
                .PaddingVertical(4)
                .PaddingHorizontal(5)
                .DefaultTextStyle(x => x.FontSize(7.2f).FontColor(Color.FromHex("#334155")));

        private void ComposeAllEmployeesSummaryHeader(IContainer container, string? periodLabel, int employeeCount)
        {
            container.Column(header =>
            {
                header.Item().PaddingBottom(9).Row(row =>
                {
                    if (_cachedLogoBytes != null && _cachedLogoBytes.Length > 0)
                    {
                        row.ConstantItem(140).Height(38).Image(_cachedLogoBytes).FitArea();
                    }
                    else
                    {
                        row.ConstantItem(140).Column(logoText =>
                        {
                            logoText.Item().Text("DigiCHERRY").FontSize(15).Bold().FontColor(Color.FromHex("#16103A"));
                            logoText.Item().Text("PRIVATE LIMITED").FontSize(6.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        });
                    }

                    row.RelativeItem().AlignRight().AlignMiddle().Column(meta =>
                    {
                        meta.Item().Text("EXECUTIVE PERFORMANCE AUDIT")
                            .FontSize(11).Bold().FontColor(Color.FromHex("#0F172A"));
                        meta.Item().PaddingTop(3).Text($"Generated: {DateTime.Now:dd MMM yyyy}")
                            .FontSize(7.5f).FontColor(Color.FromHex("#64748B"));
                    });
                });

                header.Item().Background(Color.FromHex("#182357")).PaddingHorizontal(12).PaddingVertical(8).Row(row =>
                {
                    row.RelativeItem().Column(title =>
                    {
                        title.Item().Text("ALL EMPLOYEES PERFORMANCE SUMMARY")
                            .FontSize(13).Bold().FontColor(Colors.White);
                        title.Item().PaddingTop(3).Text($"Period: {periodLabel ?? "All periods"}")
                            .FontSize(8).FontColor(Color.FromHex("#D7DDF5"));
                    });

                    row.ConstantItem(100).AlignRight().AlignMiddle()
                        .Text($"{employeeCount} EMPLOYEES")
                        .FontSize(7).Bold().FontColor(Colors.White);
                });

                header.Item().PaddingTop(7).LineHorizontal(0.7f).LineColor(Color.FromHex("#CBD5E1"));
            });
        }

        private void ComposeEmployeeReport(IDocumentContainer container, ReportPeriodSummaryDto summary, EmployeeReportItemDto emp, int pageNum)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(20, Unit.Point);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(8.5f).FontFamily("Arial").FontColor(Color.FromHex("#0F172A")));

                page.Header().Element(c => ComposeTopHeader(c, pageNum));
                page.Content().Element(c => ComposePageContent(c, summary, emp));
                page.Footer().Element(c => ComposeRunningFooter(c, pageNum));
            });
        }

        private void ComposeTopHeader(IContainer container, int pageNum)
        {
            container.PaddingBottom(8).Row(row =>
            {
                // Company Logo on the left
                if (_cachedLogoBytes != null && _cachedLogoBytes.Length > 0)
                {
                    row.ConstantItem(140).Height(38).Image(_cachedLogoBytes).FitArea();
                }
                else
                {
                    row.RelativeItem().Column(logoText =>
                    {
                        logoText.Item().Text("DigiCHERRY").FontSize(15).Bold().FontColor(Color.FromHex("#16103A"));
                        logoText.Item().Text("PRIVATE LIMITED").FontSize(6.5f).Bold().FontColor(Color.FromHex("#64748B"));
                    });
                }

                // Document Metadata on the right
                row.RelativeItem().AlignRight().Column(meta =>
                {
                    meta.Item().Text("EXECUTIVE PERFORMANCE AUDIT").FontSize(12).Bold().FontColor(Color.FromHex("#0F172A"));
                    meta.Item().PaddingTop(2).Text($"Generated: {DateTime.Now:dd MMM yyyy} • Page {pageNum}")
                        .FontSize(7.5f).FontColor(Color.FromHex("#64748B"));
                });
            });
        }

        private void ComposeRunningFooter(IContainer container, int pageNum)
        {
            container.BorderTop(0.6f).BorderColor(Color.FromHex("#E2E8F0")).PaddingTop(8).Row(row =>
            {
                row.RelativeItem().Text("DigiCHERRY Private Limited • Task Management System • Confidential Performance Audit")
                    .FontSize(7.5f).FontColor(Color.FromHex("#64748B"));

                row.ConstantItem(60).AlignRight().Text($"Page {pageNum}")
                    .FontSize(7.5f).FontColor(Color.FromHex("#64748B"));
            });
        }

        private void ComposePageContent(IContainer container, ReportPeriodSummaryDto summary, EmployeeReportItemDto emp)
        {
            // Calculate metrics
            int assigned = emp.TotalAssigned;
            int completed = emp.CompletedCount;
            int overdue = emp.OverdueCount;
            int doneOnTime = emp.DoneOnTimeCount;

            double compRate = assigned > 0 ? Math.Round(((double)completed / assigned) * 100.0, 1) : 0.0;
            double compPts = Math.Round(compRate * 0.5, 1);

            double onTimeRate = (assigned > 0 && completed > 0) ? Math.Round(((double)doneOnTime / completed) * 100.0, 1) : 0.0;
            double onTimePts = Math.Round(onTimeRate * 0.3, 1);

            double overdueRatio = assigned > 0 ? Math.Round(((double)overdue / assigned) * 100.0, 1) : 0.0;
            double lowOverdueRate = assigned > 0 ? Math.Max(0.0, Math.Round(100.0 - overdueRatio, 1)) : 0.0;
            double lowOverduePts = Math.Round(lowOverdueRate * 0.2, 1);

            int totalScore = (int)Math.Round(emp.CalculatedScore);

            // Tier evaluation
            string tierLabel;
            string tierColorHex;
            string tierBgHex;
            if (assigned == 0 || totalScore == 0)
            {
                tierLabel = "At Risk";
                tierColorHex = "#F87171";
                tierBgHex = "#450A0A";
            }
            else if (totalScore >= 85)
            {
                tierLabel = "Excellent";
                tierColorHex = "#10B981";
                tierBgHex = "#064E3B";
            }
            else if (totalScore >= 70)
            {
                tierLabel = "Good";
                tierColorHex = "#38BDF8";
                tierBgHex = "#0C4A6E";
            }
            else if (totalScore >= 50)
            {
                tierLabel = "Needs Improvement";
                tierColorHex = "#FBBF24";
                tierBgHex = "#451A03";
            }
            else
            {
                tierLabel = "At Risk";
                tierColorHex = "#F87171";
                tierBgHex = "#450A0A";
            }

            string periodLabel = !string.IsNullOrWhiteSpace(summary?.FilterLabel)
                ? summary.FilterLabel
                : "Last 6 Months";

            container.Column(col =>
            {
                // 1. HERO BANNER (Obsidian Deep Navy Gradient)
                ComposeHeroCard(col, emp, totalScore, tierLabel, tierColorHex, tierBgHex, periodLabel);

                col.Item().Height(10);

                // 2. 4 KPI SUMMARY CARDS
                ComposeKpiCards(col, assigned, completed, doneOnTime, overdue, compRate, onTimeRate, overdueRatio);

                col.Item().Height(10);

                // 3. MONTHLY PERFORMANCE TABLE (Replaces graph completely!)
                ComposeMonthlyTableSection(col, emp);

                col.Item().Height(10);

                // 4. HOW THIS SCORE IS CALCULATED (LINE BY LINE)
                ComposeScoreCalculationSection(col, emp, totalScore, compRate, compPts, onTimeRate, onTimePts, lowOverdueRate, lowOverduePts, doneOnTime, overdue);
            });
        }

        private void ComposeHeroCard(ColumnDescriptor parentCol, EmployeeReportItemDto emp, int totalScore, string tierLabel, string tierColorHex, string tierBgHex, string periodLabel)
        {
            parentCol.Item().Background(Color.FromHex("#0B112C")).CornerRadius(10).Padding(14).Row(row =>
            {
                // Left: Avatar + Details
                row.RelativeItem().Row(leftRow =>
                {
                    // Initials Avatar
                    string initials = GetInitials(emp.EmployeeName);
                    leftRow.AutoItem().Width(48).Height(48)
                        .Background(Color.FromHex("#78350F"))
                        .CornerRadius(24)
                        .AlignCenter().AlignMiddle()
                        .Text(initials).FontSize(16).Bold().FontColor(Colors.White);

                    // Name, Dept, Designation, Email
                    leftRow.RelativeItem().PaddingLeft(12).Column(info =>
                    {
                        info.Item().Text(emp.EmployeeName).FontSize(18).Bold().FontColor(Colors.White);

                        info.Item().PaddingTop(3).Row(badges =>
                        {
                            // Department Tag
                            badges.AutoItem().Background(Color.FromHex("#1E1B4B")).Border(0.8f).BorderColor(Color.FromHex("#4338CA"))
                                .CornerRadius(4).PaddingVertical(2).PaddingHorizontal(7)
                                .Text($"‹›  {emp.DepartmentName}").FontSize(7.5f).Bold().FontColor(Color.FromHex("#C084FC"));

                            // Designation & Period
                            badges.RelativeItem().PaddingLeft(6)
                                .Text($"{emp.DesignationName} • {periodLabel}")
                                .FontSize(7.5f).FontColor(Color.FromHex("#CBD5E1"));
                        });

                        if (!string.IsNullOrEmpty(emp.Email))
                        {
                            info.Item().PaddingTop(3).Text(emp.Email).FontSize(7.5f).FontColor(Color.FromHex("#94A3B8"));
                        }
                    });
                });

                // Right: Circular Donut Gauge + Status & Delta Badges
                row.ConstantItem(185).AlignRight().Row(rightRow =>
                {
                    // SVG Donut Gauge
                    double radius = 30;
                    double circumference = 2 * Math.PI * radius;
                    double progress = Math.Clamp(totalScore / 100.0, 0.0, 1.0);
                    double offset = circumference * (1.0 - progress);

                    string svg = $@"<svg viewBox=""0 0 80 80"" xmlns=""http://www.w3.org/2000/svg"">
                        <circle cx=""40"" cy=""40"" r=""{radius}"" fill=""none"" stroke=""#1E293B"" stroke-width=""6""/>
                        <circle cx=""40"" cy=""40"" r=""{radius}"" fill=""none"" stroke=""{tierColorHex}"" stroke-width=""6""
                                stroke-dasharray=""{circumference:F2}"" stroke-dashoffset=""{offset:F2}""
                                stroke-linecap=""round"" transform=""rotate(-90 40 40)""/>
                        <text x=""40"" y=""39"" text-anchor=""middle"" font-size=""16"" font-weight=""800"" fill=""#FFFFFF"" font-family=""Arial"">{totalScore}</text>
                        <text x=""40"" y=""51"" text-anchor=""middle"" font-size=""6"" font-weight=""800"" fill=""#94A3B8"" font-family=""Arial"">OUT OF 100</text>
                    </svg>";

                    rightRow.AutoItem().Height(62).Width(62).Svg(svg);

                    // Status and Delta Pills
                    rightRow.RelativeItem().PaddingLeft(10).Column(badgeCol =>
                    {
                        badgeCol.Item().Background(Color.FromHex(tierBgHex)).Border(0.8f).BorderColor(Color.FromHex(tierColorHex))
                            .CornerRadius(999).PaddingVertical(3).PaddingHorizontal(10)
                            .Text(tierLabel).FontSize(7.5f).Bold().FontColor(Color.FromHex(tierColorHex));

                        if (!string.IsNullOrWhiteSpace(emp.ScoreDelta))
                        {
                            badgeCol.Item().PaddingTop(4).Background(Color.FromHex("#064E3B")).Border(0.8f).BorderColor(Color.FromHex("#059669"))
                                .CornerRadius(999).PaddingVertical(2).PaddingHorizontal(8)
                                .Text(emp.ScoreDelta).FontSize(7f).Bold().FontColor(Color.FromHex("#34D399"));
                        }
                    });
                });
            });
        }

        private void ComposeKpiCards(ColumnDescriptor parentCol, int assigned, int completed, int doneOnTime, int overdue, double compRate, double onTimeRate, double overdueRatio)
        {
            parentCol.Item().Row(r =>
            {
                r.Spacing(8);

                r.RelativeItem().Element(c => KpiCard(c, "Tasks assigned", assigned.ToString(), "All tasks given in this timeline", "#3B82F6", 1.0f));
                r.RelativeItem().Element(c => KpiCard(c, "Completed", completed.ToString(), $"{compRate:F0}% of assigned", "#10B981", (float)(compRate / 100.0)));
                r.RelativeItem().Element(c => KpiCard(c, "Done on time", doneOnTime.ToString(), $"{onTimeRate:F0}% of completed", "#8B5CF6", (float)(onTimeRate / 100.0)));
                r.RelativeItem().Element(c => KpiCard(c, "Overdue", overdue.ToString(), $"{overdueRatio:F0}% of assigned", "#EF4444", (float)(overdueRatio / 100.0)));
            });
        }

        private void KpiCard(IContainer container, string label, string val, string sub, string colorHex, float progressFraction)
        {
            container.CornerRadius(8).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Padding(10).Column(col =>
            {
                col.Item().Row(r =>
                {
                    r.RelativeItem().Text(label).FontSize(7.5f).Bold().FontColor(Color.FromHex("#64748B"));
                    r.AutoItem().Width(8).Height(8).Background(Color.FromHex(colorHex)).CornerRadius(4);
                });

                col.Item().PaddingTop(3).Text(val).FontSize(18).Bold().FontColor(Color.FromHex("#0F172A"));
                col.Item().PaddingTop(1).Text(sub).FontSize(6.8f).FontColor(Color.FromHex("#64748B"));

                col.Item().PaddingTop(6).Height(3.5f).Row(track =>
                {
                    float fill = Math.Clamp(progressFraction, 0f, 1f);
                    if (fill > 0f)
                        track.RelativeItem(fill).Background(Color.FromHex(colorHex)).CornerRadius(1.75f);
                    if (fill < 1f)
                        track.RelativeItem(1f - fill).Background(Color.FromHex("#F1F5F9"));
                });
            });
        }

        private void ComposeMonthlyTableSection(ColumnDescriptor parentCol, EmployeeReportItemDto emp)
        {
            var trends = emp.WeeklyTrends ?? new List<WeeklyDeliveryTrendDto>();

            string breakdownTitle = "Monthly Performance Breakdown";
            string breakdownSubtitle = $"Detailed month-by-month delivery, completion rates and tracked working time for {emp.EmployeeName}";
            string columnHeader = "MONTH";

            if (trends.Any(t => t.WeekLabel.Contains("Mon") || t.WeekLabel.Contains("Tue") || t.WeekLabel.Contains("Wed") || t.WeekLabel.Contains("Thu") || t.WeekLabel.Contains("Fri") || t.WeekLabel.Contains("Sat") || t.WeekLabel.Contains("Sun") || t.WeekLabel.Contains(",")))
            {
                breakdownTitle = "Daily Performance Breakdown";
                breakdownSubtitle = $"Detailed day-by-day delivery, completion rates and tracked working time for {emp.EmployeeName}";
                columnHeader = "DAY";
            }
            else if (trends.Any(t => t.WeekLabel.StartsWith("Week", StringComparison.OrdinalIgnoreCase)))
            {
                breakdownTitle = "Weekly Performance Breakdown";
                breakdownSubtitle = $"Detailed week-by-week delivery, completion rates and tracked working time for {emp.EmployeeName}";
                columnHeader = "WEEK";
            }

            parentCol.Item().CornerRadius(8).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Padding(11).Column(box =>
            {
                // Header
                box.Item().Row(hdr =>
                {
                    hdr.RelativeItem().Column(titles =>
                    {
                        titles.Item().Text(breakdownTitle).FontSize(11).Bold().FontColor(Color.FromHex("#0F172A"));
                        titles.Item().PaddingTop(1).Text(breakdownSubtitle)
                            .FontSize(7.2f).FontColor(Color.FromHex("#64748B"));
                    });
                });

                box.Item().Height(8);

                // Table with 6 columns
                box.Item().Table(tbl =>
                {
                    tbl.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(1.8f); // Month/Week/Day
                        cols.RelativeColumn(1.4f); // Tasks Assigned
                        cols.RelativeColumn(1.5f); // Completed Tasks
                        cols.RelativeColumn(1.4f); // Overdue Tasks
                        cols.RelativeColumn(1.7f); // Completion Rate
                        cols.RelativeColumn(2.2f); // Avg Task Working Time
                    });

                    tbl.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text(columnHeader);
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("ASSIGNED");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("COMPLETED");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("OVERDUE");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("COMPLETION");
                        header.Cell().Element(HeaderStyle).AlignRight().Text("AVG WORKING TIME");

                        static IContainer HeaderStyle(IContainer cell) =>
                            cell.Background(Color.FromHex("#1E293B")).PaddingVertical(6).PaddingHorizontal(7)
                                .DefaultTextStyle(x => x.FontColor(Colors.White).FontSize(7.5f).Bold());
                    });

                    int rowIdx = 0;
                    foreach (var item in trends)
                    {
                        string rowBg = (rowIdx % 2 == 0) ? "#FFFFFF" : "#F8FAFC";
                        rowIdx++;

                        double compRate = item.AssignedCount > 0
                            ? ((double)item.CompletedCount / item.AssignedCount) * 100.0
                            : (item.CompletedCount > 0 ? 100.0 : 0.0);

                        string compRateText = $"{compRate:F1}%";

                        // Working time calculation per month based on task time-tracking
                        double monthTrackedHours = item.TrackedHours;
                        if (monthTrackedHours <= 0 && emp.Tasks != null && emp.Tasks.Count > 0)
                        {
                            monthTrackedHours = emp.Tasks
                                .Where(t => (t.CompletedAt.HasValue && t.CompletedAt.Value.ToString("MMM", CultureInfo.InvariantCulture).Equals(item.WeekLabel, StringComparison.OrdinalIgnoreCase)) ||
                                            (t.CreatedAt.ToString("MMM", CultureInfo.InvariantCulture).Equals(item.WeekLabel, StringComparison.OrdinalIgnoreCase)))
                                .Sum(t => t.WorkedHours);
                        }

                        int taskCount = item.CompletedCount > 0 ? item.CompletedCount : item.AssignedCount;
                        double avgHours = taskCount > 0 && monthTrackedHours > 0 ? (monthTrackedHours / taskCount) : 0.0;
                        string avgTimeText = FormatWorkingTime(avgHours);

                        string compColor = compRate >= 80 ? "#059669" : compRate >= 50 ? "#D97706" : (item.AssignedCount == 0 ? "#64748B" : "#DC2626");

                        tbl.Cell().Element(c => CellStyle(c, rowBg)).Text(item.WeekLabel).Bold().FontColor(Color.FromHex("#0F172A"));
                        tbl.Cell().Element(c => CellStyle(c, rowBg)).AlignCenter().Text(item.AssignedCount.ToString());
                        tbl.Cell().Element(c => CellStyle(c, rowBg)).AlignCenter().Text(item.CompletedCount.ToString());
                        tbl.Cell().Element(c => CellStyle(c, rowBg)).AlignCenter().Text(item.OverdueCount.ToString())
                            .FontColor(item.OverdueCount > 0 ? Color.FromHex("#DC2626") : Color.FromHex("#334155"));
                        tbl.Cell().Element(c => CellStyle(c, rowBg)).AlignCenter().Text(compRateText).Bold().FontColor(Color.FromHex(compColor));
                        tbl.Cell().Element(c => CellStyle(c, rowBg)).AlignRight().Text(avgTimeText).FontColor(Color.FromHex("#334155"));
                    }

                    static IContainer CellStyle(IContainer cell, string bgHex) =>
                        cell.Background(Color.FromHex(bgHex)).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0"))
                            .PaddingVertical(5.5f).PaddingHorizontal(7)
                            .DefaultTextStyle(x => x.FontSize(7.5f).FontColor(Color.FromHex("#334155")));
                });
            });
        }

        private void ComposeScoreCalculationSection(ColumnDescriptor parentCol, EmployeeReportItemDto emp, int totalScore, double compRate, double compPts, double onTimeRate, double onTimePts, double lowOverdueRate, double lowOverduePts, int doneOnTime, int overdueTotal)
        {
            parentCol.Item().CornerRadius(8).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Padding(11).Column(box =>
            {
                // Header
                box.Item().Row(hdr =>
                {
                    hdr.RelativeItem().Column(titles =>
                    {
                        titles.Item().Text("How this score is calculated").FontSize(11).Bold().FontColor(Color.FromHex("#0F172A"));
                        titles.Item().PaddingTop(1).Text($"Evaluation formula and weight breakdown worked out from {emp.EmployeeName}'s tasks")
                            .FontSize(7.2f).FontColor(Color.FromHex("#64748B"));
                    });

                    hdr.AutoItem().Background(Color.FromHex("#0F172A")).CornerRadius(999).PaddingVertical(3).PaddingHorizontal(10)
                        .Text($"Score = {totalScore} / 100").FontSize(8f).Bold().FontColor(Colors.White);
                });

                box.Item().Height(8);

                // Row 1: Completion rate (50%)
                CalcRow(box, "50%", "#059669", "#ECFDF5", "#A7F3D0",
                    "Completion rate", "Completed tasks ÷ Assigned tasks",
                    $"{emp.CompletedCount} ÷ {emp.TotalAssigned} = {compRate:F0}%",
                    $"{compPts:F0} pts");

                box.Item().Height(4.5f);

                // Row 2: On-time rate (30%)
                CalcRow(box, "30%", "#2563EB", "#EFF6FF", "#BFDBFE",
                    "On-time rate", "Tasks finished by the due date ÷ Completed tasks",
                    $"{doneOnTime} ÷ {emp.CompletedCount} = {onTimeRate:F0}%",
                    $"{onTimePts:F0} pts");

                box.Item().Height(4.5f);

                // Row 3: Low overdue rate (20%)
                CalcRow(box, "20%", "#7C3AED", "#FAF5FF", "#DDD6FE",
                    "Low overdue rate", "100% minus (Overdue tasks ÷ Assigned tasks)",
                    $"100% - ({overdueTotal} ÷ {emp.TotalAssigned}) = {lowOverdueRate:F0}%",
                    $"{lowOverduePts:F0} pts");

                box.Item().Height(9);

                // Continuous Benchmark Bar (25% each)
                box.Item().Height(4).Row(bm =>
                {
                    bm.RelativeItem(1).Background(Color.FromHex("#F87171")).CornerRadius(2);
                    bm.ConstantItem(3);
                    bm.RelativeItem(1).Background(Color.FromHex("#FBBF24")).CornerRadius(2);
                    bm.ConstantItem(3);
                    bm.RelativeItem(1).Background(Color.FromHex("#38BDF8")).CornerRadius(2);
                    bm.ConstantItem(3);
                    bm.RelativeItem(1).Background(Color.FromHex("#10B981")).CornerRadius(2);
                });

                box.Item().PaddingTop(5).Row(leg =>
                {
                    leg.RelativeItem().Row(r =>
                    {
                        r.AutoItem().Text("● ").FontSize(7.5f).FontColor(Color.FromHex("#10B981"));
                        r.AutoItem().Text("Excellent - 85+").FontSize(7f).FontColor(Color.FromHex("#64748B"));
                    });
                    leg.RelativeItem().Row(r =>
                    {
                        r.AutoItem().Text("● ").FontSize(7.5f).FontColor(Color.FromHex("#38BDF8"));
                        r.AutoItem().Text("Good - 70-84").FontSize(7f).FontColor(Color.FromHex("#64748B"));
                    });
                    leg.RelativeItem().Row(r =>
                    {
                        r.AutoItem().Text("● ").FontSize(7.5f).FontColor(Color.FromHex("#FBBF24"));
                        r.AutoItem().Text("Needs improvement - 50-69").FontSize(7f).FontColor(Color.FromHex("#64748B"));
                    });
                    leg.RelativeItem().Row(r =>
                    {
                        r.AutoItem().Text("● ").FontSize(7.5f).FontColor(Color.FromHex("#F87171"));
                        r.AutoItem().Text("At risk - below 50").FontSize(7f).FontColor(Color.FromHex("#64748B"));
                    });
                });
            });
        }

        private void CalcRow(ColumnDescriptor col, string weight, string fgHex, string bgHex, string borderHex, string title, string sub, string formula, string pts)
        {
            col.Item().CornerRadius(6).Border(0.6f).BorderColor(Color.FromHex("#F1F5F9")).Background(Color.FromHex("#F8FAFC")).Padding(6.5f).Row(r =>
            {
                // Weight pill
                r.AutoItem().Background(Color.FromHex(bgHex)).Border(0.8f).BorderColor(Color.FromHex(borderHex)).CornerRadius(4)
                    .PaddingVertical(2).PaddingHorizontal(6)
                    .Text(weight).FontSize(7.5f).Bold().FontColor(Color.FromHex(fgHex));

                // Metric Info
                r.RelativeItem(2.2f).PaddingLeft(8).Column(info =>
                {
                    info.Item().Text(title).FontSize(8.5f).Bold().FontColor(Color.FromHex("#0F172A"));
                    info.Item().Text(sub).FontSize(6.8f).FontColor(Color.FromHex("#64748B"));
                });

                // Formula
                r.RelativeItem(2f).AlignRight().Text(formula).FontSize(8f).FontColor(Color.FromHex("#334155"));

                // Points
                r.ConstantItem(55).AlignRight().Text(pts).FontSize(8.5f).Bold().FontColor(Color.FromHex(fgHex));
            });
        }

        private static string FormatWorkingTime(double totalHours)
        {
            if (totalHours <= 0.001) return "0m";
            int hours = (int)Math.Floor(totalHours);
            int minutes = (int)Math.Round((totalHours - hours) * 60);
            if (minutes == 60)
            {
                hours++;
                minutes = 0;
            }
            if (hours > 0 && minutes > 0) return $"{hours}h {minutes}m";
            if (hours > 0) return $"{hours}h";
            return $"{minutes}m";
        }

        private static string GetInitials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "EM";
            var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
            return $"{parts[0][0]}{parts[parts.Length - 1][0]}".ToUpperInvariant();
        }

        public string GenerateTaskReportHtml(TaskReportDto report, string companyName = "DigiCHERRY Private Limited")
        {
            var summary = report.Summary;
            var employees = report.EmployeeReports ?? new List<EmployeeReportItemDto>();

            if (employees.Count == 0)
            {
                throw new InvalidOperationException("No employee performance data is available for this report.");
            }

            var sb = new StringBuilder();
            sb.Append($@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Employee Performance Audit - {companyName}</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; }}
        body {{ background: #f1f5f9; color: #0f172a; padding: 24px 12px; }}
        .btn-bar {{ max-width: 820px; margin: 0 auto 16px auto; display: flex; justify-content: flex-end; gap: 10px; }}
        .btn {{ padding: 8px 18px; border-radius: 6px; font-size: 13px; font-weight: 600; cursor: pointer; text-decoration: none; border: none; }}
        .btn-print {{ background: #ffffff; border: 1px solid #cbd5e1; color: #0f172a; }}
        .btn-download {{ background: #0f172a; color: #ffffff; }}
        .report-sheet {{ max-width: 820px; margin: 0 auto 30px auto; background: #ffffff; padding: 28px 32px; box-shadow: 0 4px 20px rgba(0,0,0,0.06); border-radius: 8px; }}
        
        .top-hdr {{ display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #f1f5f9; padding-bottom: 14px; margin-bottom: 16px; }}
        .logo-img {{ height: 42px; object-fit: contain; }}
        .logo-fallback {{ font-size: 19px; font-weight: 800; color: #16103a; letter-spacing: -0.02em; }}
        .logo-sub {{ font-size: 9.5px; font-weight: 700; color: #64748b; letter-spacing: 0.05em; }}
        .hdr-meta {{ text-align: right; }}
        .hdr-meta .title {{ font-size: 13px; font-weight: 800; color: #0f172a; letter-spacing: 0.04em; }}
        .hdr-meta .sub {{ font-size: 10px; color: #64748b; margin-top: 3px; }}

        .hero-banner {{ background: #0b112c; color: #ffffff; border-radius: 12px; padding: 20px 24px; display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }}
        .hero-left {{ display: flex; align-items: center; gap: 16px; }}
        .avatar-circle {{ width: 56px; height: 56px; border-radius: 50%; background: #78350f; color: #ffffff; font-size: 19px; font-weight: 800; display: flex; align-items: center; justify-content: center; }}
        .hero-info h2 {{ font-size: 22px; font-weight: 800; line-height: 1.2; margin-bottom: 4px; }}
        .hero-badges {{ display: flex; align-items: center; gap: 8px; font-size: 11.5px; }}
        .dept-tag {{ background: #1e1b4b; border: 1px solid #4338ca; color: #c084fc; font-weight: 700; padding: 3px 9px; border-radius: 4px; font-size: 10.5px; }}
        .desig-period {{ color: #cbd5e1; }}
        .hero-email {{ font-size: 10.5px; color: #94a3b8; margin-top: 4px; }}

        .hero-right {{ display: flex; align-items: center; gap: 14px; }}
        .donut-wrap {{ width: 78px; height: 78px; }}
        .hero-meta-badges {{ display: flex; flex-direction: column; gap: 6px; align-items: flex-start; }}
        .tier-pill {{ padding: 4px 12px; border-radius: 999px; font-size: 10.5px; font-weight: 700; border: 1px solid transparent; }}
        .delta-pill {{ padding: 3px 9px; border-radius: 999px; font-size: 9.5px; font-weight: 700; background: #064e3b; border: 1px solid #059669; color: #34d399; }}

        .kpi-row {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 16px; }}
        .kpi-card {{ background: #ffffff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 14px; }}
        .kpi-top {{ display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px; }}
        .kpi-label {{ font-size: 11px; font-weight: 700; color: #64748b; }}
        .kpi-dot {{ width: 9px; height: 9px; border-radius: 50%; }}
        .kpi-val {{ font-size: 24px; font-weight: 800; color: #0f172a; line-height: 1.2; }}
        .kpi-sub {{ font-size: 10px; color: #64748b; margin-top: 3px; }}
        .kpi-bar-track {{ height: 5px; background: #f1f5f9; border-radius: 2.5px; overflow: hidden; margin-top: 10px; }}
        .kpi-bar-fill {{ height: 100%; border-radius: 2.5px; }}

        .sec-card {{ background: #ffffff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 16px 18px; margin-bottom: 16px; }}
        .sec-hdr {{ display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 12px; }}
        .sec-title {{ font-size: 13px; font-weight: 800; color: #0f172a; }}
        .sec-sub {{ font-size: 10.5px; color: #64748b; margin-top: 3px; }}

        .monthly-table {{ width: 100%; border-collapse: collapse; margin-top: 6px; font-size: 11px; }}
        .monthly-table th {{ background: #1e293b; color: #ffffff; font-size: 10px; font-weight: 700; padding: 8px 10px; text-transform: uppercase; letter-spacing: 0.04em; text-align: center; }}
        .monthly-table th:first-child {{ text-align: left; }}
        .monthly-table th:last-child {{ text-align: right; }}
        .monthly-table td {{ padding: 8px 10px; border-bottom: 1px solid #e2e8f0; color: #334155; text-align: center; }}
        .monthly-table td:first-child {{ text-align: left; font-weight: 700; color: #0f172a; }}
        .monthly-table td:last-child {{ text-align: right; }}
        .monthly-table tr:nth-child(even) {{ background: #f8fafc; }}

        .score-total-pill {{ background: #0f172a; color: #ffffff; font-size: 11px; font-weight: 800; padding: 4px 14px; border-radius: 999px; }}
        .calc-rows {{ display: flex; flex-direction: column; gap: 7px; margin-bottom: 14px; }}
        .calc-row {{ display: grid; grid-template-columns: 50px 1fr 160px 70px; align-items: center; background: #f8fafc; border: 1px solid #f1f5f9; border-radius: 6px; padding: 8px 12px; font-size: 11.5px; }}
        .weight-pill {{ font-size: 10px; font-weight: 800; padding: 3px 7px; border-radius: 4px; text-align: center; }}
        .metric-title {{ font-weight: 700; color: #0f172a; font-size: 12px; }}
        .metric-sub {{ font-size: 10px; color: #64748b; }}
        .formula-text {{ text-align: right; color: #334155; font-size: 11.5px; }}
        .pts-text {{ text-align: right; font-weight: 800; font-size: 12px; }}

        .benchmark-bar {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 4px; height: 6px; border-radius: 3px; overflow: hidden; margin-top: 12px; margin-bottom: 8px; }}
        .bm-seg {{ height: 100%; border-radius: 3px; }}
        .benchmark-legend {{ display: grid; grid-template-columns: repeat(4, 1fr); font-size: 10px; color: #64748b; text-align: left; }}

        .page-footer {{ display: flex; justify-content: space-between; border-top: 1px solid #e2e8f0; padding-top: 10px; margin-top: 18px; font-size: 10px; color: #64748b; }}

        @media print {{
            body {{ background: #fff; padding: 0; }}
            .btn-bar {{ display: none; }}
            .report-sheet {{ box-shadow: none; padding: 14px 20px; margin: 0; page-break-after: always; }}
            .report-sheet:last-child {{ page-break-after: auto; }}
            @page {{ size: A4 portrait; margin: 0.6cm; }}
        }}
    </style>
</head>
<body>
    <div class=""btn-bar"">
        <button onclick=""window.print()"" class=""btn btn-print"">🖨️ Print / Save as PDF</button>
        <a href=""/api/reports/download-pdf?filterType={summary?.FilterLabel?.ToLower()?.Replace(" ", "-") ?? "last-6-months"}"" class=""btn btn-download"">📥 Download Official PDF</a>
    </div>");

            int pageCounter = 1;
            foreach (var emp in employees)
            {
                int assigned = emp.TotalAssigned;
                int completed = emp.CompletedCount;
                int overdue = emp.OverdueCount;
                int doneOnTime = emp.DoneOnTimeCount;

                double compRate = assigned > 0 ? Math.Round(((double)completed / assigned) * 100.0, 1) : 0.0;
                double compPts = Math.Round(compRate * 0.5, 1);

                double onTimeRate = (assigned > 0 && completed > 0) ? Math.Round(((double)doneOnTime / completed) * 100.0, 1) : 0.0;
                double onTimePts = Math.Round(onTimeRate * 0.3, 1);

                double overdueRatio = assigned > 0 ? Math.Round(((double)overdue / assigned) * 100.0, 1) : 0.0;
                double lowOverdueRate = assigned > 0 ? Math.Max(0.0, Math.Round(100.0 - overdueRatio, 1)) : 0.0;
                double lowOverduePts = Math.Round(lowOverdueRate * 0.2, 1);

                int totalScore = (int)Math.Round(emp.CalculatedScore);

                string tierLabel;
                string tierColorHex;
                string tierBgHex;
                string tierBorderHex;
                if (assigned == 0 || totalScore == 0)
                {
                    tierLabel = "At Risk";
                    tierColorHex = "#f87171";
                    tierBgHex = "rgba(248, 113, 113, 0.15)";
                    tierBorderHex = "rgba(248, 113, 113, 0.35)";
                }
                else if (totalScore >= 85)
                {
                    tierLabel = "Excellent";
                    tierColorHex = "#10b981";
                    tierBgHex = "rgba(16, 185, 129, 0.15)";
                    tierBorderHex = "rgba(16, 185, 129, 0.35)";
                }
                else if (totalScore >= 70)
                {
                    tierLabel = "Good";
                    tierColorHex = "#38bdf8";
                    tierBgHex = "rgba(56, 189, 248, 0.15)";
                    tierBorderHex = "rgba(56, 189, 248, 0.35)";
                }
                else if (totalScore >= 50)
                {
                    tierLabel = "Needs Improvement";
                    tierColorHex = "#fbbf24";
                    tierBgHex = "rgba(251, 191, 36, 0.15)";
                    tierBorderHex = "rgba(251, 191, 36, 0.35)";
                }
                else
                {
                    tierLabel = "At Risk";
                    tierColorHex = "#f87171";
                    tierBgHex = "rgba(248, 113, 113, 0.15)";
                    tierBorderHex = "rgba(248, 113, 113, 0.35)";
                }

                double radius = 30;
                double circumference = 2 * Math.PI * radius;
                double progress = Math.Clamp(totalScore / 100.0, 0.0, 1.0);
                double offset = circumference * (1.0 - progress);

                var trends = emp.WeeklyTrends ?? new List<WeeklyDeliveryTrendDto>();

                string breakdownTitle = "Monthly Performance Breakdown";
                string breakdownSubtitle = $"Detailed month-by-month delivery, completion rates and tracked working time for {emp.EmployeeName}";
                string columnHeader = "MONTH";

                if (trends.Any(t => t.WeekLabel.Contains("Mon") || t.WeekLabel.Contains("Tue") || t.WeekLabel.Contains("Wed") || t.WeekLabel.Contains("Thu") || t.WeekLabel.Contains("Fri") || t.WeekLabel.Contains("Sat") || t.WeekLabel.Contains("Sun") || t.WeekLabel.Contains(",")))
                {
                    breakdownTitle = "Daily Performance Breakdown";
                    breakdownSubtitle = $"Detailed day-by-day delivery, completion rates and tracked working time for {emp.EmployeeName}";
                    columnHeader = "DAY";
                }
                else if (trends.Any(t => t.WeekLabel.StartsWith("Week", StringComparison.OrdinalIgnoreCase)))
                {
                    breakdownTitle = "Weekly Performance Breakdown";
                    breakdownSubtitle = $"Detailed week-by-week delivery, completion rates and tracked working time for {emp.EmployeeName}";
                    columnHeader = "WEEK";
                }

                string initials = GetInitials(emp.EmployeeName);
                string periodStr = !string.IsNullOrWhiteSpace(summary?.FilterLabel) ? summary.FilterLabel : "Last 6 Months";

                sb.Append($@"
    <div class=""report-sheet"">
        <div class=""top-hdr"">
            <div>
                {(!string.IsNullOrEmpty(_cachedLogoBase64)
                    ? $"<img src=\"data:image/png;base64,{_cachedLogoBase64}\" class=\"logo-img\" alt=\"Logo\" />"
                    : "<div class=\"logo-fallback\">DigiCHERRY</div><div class=\"logo-sub\">PRIVATE LIMITED</div>")}
            </div>
            <div class=""hdr-meta"">
                <div class=""title"">EXECUTIVE PERFORMANCE AUDIT</div>
                <div class=""sub"">Generated: {DateTime.Now:dd MMM yyyy} • Page {pageCounter}</div>
            </div>
        </div>

        <div class=""hero-banner"">
            <div class=""hero-left"">
                <div class=""avatar-circle"">{initials}</div>
                <div class=""hero-info"">
                    <h2>{emp.EmployeeName}</h2>
                    <div class=""hero-badges"">
                        <span class=""dept-tag"">‹›  {emp.DepartmentName}</span>
                        <span class=""desig-period"">{emp.DesignationName} • {periodStr}</span>
                    </div>
                    {(!string.IsNullOrEmpty(emp.Email) ? $"<div class=\"hero-email\">{emp.Email}</div>" : "")}
                </div>
            </div>
            <div class=""hero-right"">
                <div class=""donut-wrap"">
                    <svg viewBox=""0 0 80 80"" width=""78"" height=""78"">
                        <circle cx=""40"" cy=""40"" r=""{radius}"" fill=""none"" stroke=""#1E293B"" stroke-width=""6""/>
                        <circle cx=""40"" cy=""40"" r=""{radius}"" fill=""none"" stroke=""{tierColorHex}"" stroke-width=""6""
                                stroke-dasharray=""{circumference:F2}"" stroke-dashoffset=""{offset:F2}""
                                stroke-linecap=""round"" transform=""rotate(-90 40 40)""/>
                        <text x=""40"" y=""39"" text-anchor=""middle"" font-size=""16"" font-weight=""800"" fill=""#FFFFFF"" font-family=""Arial"">{totalScore}</text>
                        <text x=""40"" y=""51"" text-anchor=""middle"" font-size=""6"" font-weight=""800"" fill=""#94A3B8"" font-family=""Arial"">OUT OF 100</text>
                    </svg>
                </div>
                <div class=""hero-meta-badges"">
                    <div class=""tier-pill"" style=""color:{tierColorHex}; background:{tierBgHex}; border-color:{tierBorderHex};"">{tierLabel}</div>
                    {(string.IsNullOrWhiteSpace(emp.ScoreDelta) ? "" : $"<div class=\"delta-pill\">{emp.ScoreDelta}</div>")}
                </div>
            </div>
        </div>

        <div class=""kpi-row"">
            <div class=""kpi-card"">
                <div class=""kpi-top"">
                    <span class=""kpi-label"">Tasks assigned</span>
                    <span class=""kpi-dot"" style=""background:#3b82f6;""></span>
                </div>
                <div class=""kpi-val"">{assigned}</div>
                <div class=""kpi-sub"">All tasks given in this timeline</div>
                <div class=""kpi-bar-track""><div class=""kpi-bar-fill"" style=""width:100%; background:#3b82f6;""></div></div>
            </div>
            <div class=""kpi-card"">
                <div class=""kpi-top"">
                    <span class=""kpi-label"">Completed</span>
                    <span class=""kpi-dot"" style=""background:#10b981;""></span>
                </div>
                <div class=""kpi-val"">{completed}</div>
                <div class=""kpi-sub"">{compRate:F0}% of assigned</div>
                <div class=""kpi-bar-track""><div class=""kpi-bar-fill"" style=""width:{Math.Min(100, compRate)}%; background:#10b981;""></div></div>
            </div>
            <div class=""kpi-card"">
                <div class=""kpi-top"">
                    <span class=""kpi-label"">Done on time</span>
                    <span class=""kpi-dot"" style=""background:#8b5cf6;""></span>
                </div>
                <div class=""kpi-val"">{doneOnTime}</div>
                <div class=""kpi-sub"">{onTimeRate:F0}% of completed</div>
                <div class=""kpi-bar-track""><div class=""kpi-bar-fill"" style=""width:{Math.Min(100, onTimeRate)}%; background:#8b5cf6;""></div></div>
            </div>
            <div class=""kpi-card"">
                <div class=""kpi-top"">
                    <span class=""kpi-label"">Overdue</span>
                    <span class=""kpi-dot"" style=""background:#ef4444;""></span>
                </div>
                <div class=""kpi-val"">{overdue}</div>
                <div class=""kpi-sub"">{overdueRatio:F0}% of assigned</div>
                <div class=""kpi-bar-track""><div class=""kpi-bar-fill"" style=""width:{Math.Min(100, overdueRatio)}%; background:#ef4444;""></div></div>
            </div>
        </div>

        <div class=""sec-card"">
            <div class=""sec-hdr"">
                <div>
                    <div class=""sec-title"">{breakdownTitle}</div>
                    <div class=""sec-sub"">{breakdownSubtitle}</div>
                </div>
            </div>
            <table class=""monthly-table"">
                <thead>
                    <tr>
                        <th>{columnHeader}</th>
                        <th>ASSIGNED</th>
                        <th>COMPLETED</th>
                        <th>OVERDUE</th>
                        <th>COMPLETION</th>
                        <th>AVG WORKING TIME</th>
                    </tr>
                </thead>
                <tbody>");

                foreach (var t in trends)
                {
                    double mCompRate = t.AssignedCount > 0
                        ? ((double)t.CompletedCount / t.AssignedCount) * 100.0
                        : (t.CompletedCount > 0 ? 100.0 : 0.0);

                    double mTrackedHours = t.TrackedHours;
                    if (mTrackedHours <= 0 && emp.Tasks != null && emp.Tasks.Count > 0)
                    {
                        mTrackedHours = emp.Tasks
                            .Where(tk => (tk.CompletedAt.HasValue && tk.CompletedAt.Value.ToString("MMM", CultureInfo.InvariantCulture).Equals(t.WeekLabel, StringComparison.OrdinalIgnoreCase)) ||
                                         (tk.CreatedAt.ToString("MMM", CultureInfo.InvariantCulture).Equals(t.WeekLabel, StringComparison.OrdinalIgnoreCase)))
                            .Sum(tk => tk.WorkedHours);
                    }

                    int mTaskCount = t.CompletedCount > 0 ? t.CompletedCount : t.AssignedCount;
                    double mAvgHours = mTaskCount > 0 && mTrackedHours > 0 ? (mTrackedHours / mTaskCount) : 0.0;
                    string mAvgTimeText = FormatWorkingTime(mAvgHours);

                    string mColor = mCompRate >= 80 ? "#059669" : mCompRate >= 50 ? "#d97706" : (t.AssignedCount == 0 ? "#64748b" : "#dc2626");

                    sb.Append($@"
                    <tr>
                        <td>{t.WeekLabel}</td>
                        <td>{t.AssignedCount}</td>
                        <td>{t.CompletedCount}</td>
                        <td style=""color:{(t.OverdueCount > 0 ? "#dc2626" : "inherit")}; font-weight:{(t.OverdueCount > 0 ? "700" : "normal")};"">{t.OverdueCount}</td>
                        <td style=""color:{mColor}; font-weight:700;"">{mCompRate:F1}%</td>
                        <td>{mAvgTimeText}</td>
                    </tr>");
                }

                sb.Append($@"
                </tbody>
            </table>
        </div>

        <div class=""sec-card"">
            <div class=""sec-hdr"">
                <div>
                    <div class=""sec-title"">How this score is calculated</div>
                    <div class=""sec-sub"">Evaluation formula and weight breakdown worked out from {emp.EmployeeName}'s tasks</div>
                </div>
                <div class=""score-total-pill"">Score = {totalScore} / 100</div>
            </div>
            <div class=""calc-rows"">
                <div class=""calc-row"">
                    <div class=""weight-pill"" style=""background:#ecfdf5; color:#059669; border:1px solid #a7f3d0;"">50%</div>
                    <div>
                        <div class=""metric-title"">Completion rate</div>
                        <div class=""metric-sub"">Completed tasks ÷ Assigned tasks</div>
                    </div>
                    <div class=""formula-text"">{emp.CompletedCount} ÷ {emp.TotalAssigned} = <strong>{compRate:F0}%</strong></div>
                    <div class=""pts-text"" style=""color:#059669;"">{compPts:F0} pts</div>
                </div>
                <div class=""calc-row"">
                    <div class=""weight-pill"" style=""background:#eff6ff; color:#2563eb; border:1px solid #bfdbfe;"">30%</div>
                    <div>
                        <div class=""metric-title"">On-time rate</div>
                        <div class=""metric-sub"">Tasks finished by the due date ÷ Completed tasks</div>
                    </div>
                    <div class=""formula-text"">{doneOnTime} ÷ {emp.CompletedCount} = <strong>{onTimeRate:F0}%</strong></div>
                    <div class=""pts-text"" style=""color:#2563eb;"">{onTimePts:F0} pts</div>
                </div>
                <div class=""calc-row"">
                    <div class=""weight-pill"" style=""background:#faf5ff; color:#7c3aed; border:1px solid #ddd6fe;"">20%</div>
                    <div>
                        <div class=""metric-title"">Low overdue rate</div>
                        <div class=""metric-sub"">100% minus (Overdue tasks ÷ Assigned tasks)</div>
                    </div>
                    <div class=""formula-text"">100% - ({overdue} ÷ {emp.TotalAssigned}) = <strong>{lowOverdueRate:F0}%</strong></div>
                    <div class=""pts-text"" style=""color:#7c3aed;"">{lowOverduePts:F0} pts</div>
                </div>
            </div>

            <div class=""benchmark-bar"">
                <div class=""bm-seg"" style=""background:#f87171;""></div>
                <div class=""bm-seg"" style=""background:#fbbf24;""></div>
                <div class=""bm-seg"" style=""background:#38bdf8;""></div>
                <div class=""bm-seg"" style=""background:#10b981;""></div>
            </div>
            <div class=""benchmark-legend"">
                <div><span style=""color:#10b981;"">●</span> Excellent - 85+</div>
                <div><span style=""color:#38bdf8;"">●</span> Good - 70-84</div>
                <div><span style=""color:#fbbf24;"">●</span> Needs improvement - 50-69</div>
                <div><span style=""color:#f87171;"">●</span> At risk - below 50</div>
            </div>
        </div>

        <div class=""page-footer"">
            <span>DigiCHERRY Private Limited • Task Management System • Confidential Performance Audit</span>
            <span>Page {pageCounter}</span>
        </div>
    </div>");

                pageCounter++;
            }

            sb.Append(@"
</body>
</html>");

            return sb.ToString();
        }
    }
}
