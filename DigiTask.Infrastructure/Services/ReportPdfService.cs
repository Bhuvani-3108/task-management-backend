using System.Globalization;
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
        static ReportPdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
            QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
        }

        public byte[] GenerateTaskReportPdf(TaskReportDto report, string companyName = "DigiCHERRY Private Limited")
        {
            var summary = report.Summary;
            var employees = report.EmployeeReports ?? new List<EmployeeReportItemDto>();

            // Fallback placeholder if no employees found
            if (employees.Count == 0)
            {
                var fallbackTrends = new List<WeeklyDeliveryTrendDto>();
                if (summary != null && summary.IsMonthlyTrend)
                {
                    fallbackTrends = new List<WeeklyDeliveryTrendDto>
                    {
                        new WeeklyDeliveryTrendDto { WeekLabel = "Jun", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Jul", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Aug", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Sep", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Oct", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Nov", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                    };
                }
                else
                {
                    fallbackTrends = new List<WeeklyDeliveryTrendDto>
                    {
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 1", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 2", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 3", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 4", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                    };
                }

                employees.Add(new EmployeeReportItemDto
                {
                    EmployeeId = 1,
                    EmployeeCode = "EMP001",
                    EmployeeName = "Bhuvi R",
                    DepartmentName = "Development",
                    DesignationName = "Senior Software Developer",
                    TotalAssigned = 0,
                    CompletedCount = 0,
                    InProgressCount = 0,
                    PendingCount = 0,
                    PendingOverdueCount = 0,
                    CompletionRate = 0.0,
                    OnTimeRate = 0.0,
                    FormattedWorkedTime = "0m",
                    FormattedAverageActiveDayTime = "0m",
                    TasksWithTimeLogsCount = 0,
                    FormattedEstimatedTime = "160h",
                    TimeUsedVsEstimatePercent = 0.0,
                    IsMonthlyTrend = summary?.IsMonthlyTrend ?? false,
                    TrendSectionTitle = summary?.TrendSectionTitle ?? "WEEKLY DELIVERY TREND",
                    TrendSectionSubtitle = summary?.TrendSectionSubtitle ?? "Tasks completed each week",
                    TrendColumnHeader = summary?.TrendColumnHeader ?? "WEEK",
                    PeriodAtAGlanceTitle = summary?.PeriodAtAGlanceTitle ?? "THE MONTH AT A GLANCE",
                    WeeklyTrends = fallbackTrends
                });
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

        private void ComposeEmployeeReport(IDocumentContainer container, ReportPeriodSummaryDto summary, EmployeeReportItemDto emp, int pageNum)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(16, Unit.Point);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(8f).FontFamily("Arial").FontColor(Color.FromHex("#0F172A")));

                page.Header().Element(c => ComposeRunningHeader(c, pageNum));
                page.Content().Element(c => ComposePageContent(c, summary, emp));
                page.Footer().Element(c => ComposeRunningFooter(c, pageNum));
            });
        }

        private void ComposeRunningHeader(IContainer container, int pageNum)
        {
            container.PaddingBottom(4).Row(row =>
            {
                row.RelativeItem().Text("TASK MANAGEMENT SYSTEM / CONFIDENTIAL")
                    .FontSize(7f).FontColor(Color.FromHex("#64748B"));

                row.ConstantItem(40).AlignRight().Text(pageNum.ToString())
                    .FontSize(7f).FontColor(Color.FromHex("#64748B"));
            });
        }

        private void ComposeRunningFooter(IContainer container, int pageNum)
        {
            container.PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Text("TASK MANAGEMENT SYSTEM / CONFIDENTIAL")
                    .FontSize(7f).FontColor(Color.FromHex("#64748B"));

                row.ConstantItem(40).AlignRight().Text(pageNum.ToString())
                    .FontSize(7f).FontColor(Color.FromHex("#64748B"));
            });
        }

        private void ComposePageContent(IContainer container, ReportPeriodSummaryDto summary, EmployeeReportItemDto emp)
        {
            string glanceTitle = !string.IsNullOrEmpty(emp.PeriodAtAGlanceTitle) ? emp.PeriodAtAGlanceTitle : (summary?.PeriodAtAGlanceTitle ?? "THE MONTH AT A GLANCE");
            string trendTitle = !string.IsNullOrEmpty(emp.TrendSectionTitle) ? emp.TrendSectionTitle : (summary?.TrendSectionTitle ?? "WEEKLY DELIVERY TREND");
            string trendSubtitle = !string.IsNullOrEmpty(emp.TrendSectionSubtitle) ? emp.TrendSectionSubtitle : (summary?.TrendSectionSubtitle ?? "Tasks completed each week");
            string colHeader = !string.IsNullOrEmpty(emp.TrendColumnHeader) ? emp.TrendColumnHeader : (summary?.TrendColumnHeader ?? "WEEK");

            container.Column(col =>
            {
                // 1. Midnight Purple / Deep Indigo Hero Banner with Rounded Corners (matching Image 2)
                col.Item().Background(Color.FromHex("#16103A")).CornerRadius(10).Padding(11).Row(row =>
                {
                    // Left Column (Title & Timeline Period)
                    row.RelativeItem().Column(titleCol =>
                    {
                        titleCol.Item().Text("EMPLOYEE REPORTS").FontSize(7.5f).Bold().FontColor(Color.FromHex("#C084FC"));
                        titleCol.Item().PaddingTop(1).Text("Employee").FontSize(17).Bold().FontColor(Colors.White);
                        titleCol.Item().Text("Performance").FontSize(22).Bold().FontColor(Colors.White);
                        titleCol.Item().PaddingTop(2).Text("A clear snapshot of delivery, focus and working time")
                            .FontSize(7.5f).FontColor(Color.FromHex("#CBD5E1"));

                        string periodStr = !string.IsNullOrWhiteSpace(summary?.FilterLabel)
                            ? summary.FilterLabel.ToUpper()
                            : "LAST 6 MONTHS";

                        titleCol.Item().PaddingTop(6).Row(periodRow =>
                        {
                            periodRow.AutoItem().Text("● ").FontSize(8f).FontColor(Color.FromHex("#F59E0B"));
                            periodRow.AutoItem().Text("REPORTING PERIOD ").FontSize(7f).Bold().FontColor(Colors.White);
                            periodRow.AutoItem().Background(Color.FromHex("#311A54")).CornerRadius(3).PaddingVertical(1).PaddingHorizontal(6)
                                .Text(periodStr).FontSize(7f).Bold().FontColor(Colors.White);
                        });
                    });

                    // Right Column (Initials Avatar Circle + Code + Name + Sample Badge)
                    string initials = GetInitials(emp.EmployeeName);
                    row.ConstantItem(180).AlignRight().Row(rightRow =>
                    {
                        rightRow.AutoItem().AlignMiddle().Width(38).Height(38)
                            .Background(Color.FromHex("#78350F"))
                            .CornerRadius(19)
                            .AlignCenter().AlignMiddle()
                            .Text(initials).FontSize(13).Bold().FontColor(Colors.White);

                        rightRow.RelativeItem().PaddingLeft(8).Column(idCol =>
                        {
                            idCol.Item().Text("INDIVIDUAL REPORT").FontSize(6.5f).Bold().FontColor(Color.FromHex("#C084FC"));
                            idCol.Item().PaddingTop(1).Text(emp.EmployeeCode).FontSize(17).Bold().FontColor(Colors.White);
                            idCol.Item().Text(emp.EmployeeName).FontSize(8.5f).FontColor(Color.FromHex("#E2E8F0"));
                            idCol.Item().PaddingTop(2).Background(Color.FromHex("#064E3B")).CornerRadius(3).PaddingVertical(1).PaddingHorizontal(6)
                                .Text("SAMPLE").FontSize(6f).Bold().FontColor(Color.FromHex("#34D399"));
                        });
                    });
                });

                col.Item().Height(5);

                // 2. Department & Designation Bar with Rounded Corners & Thick Crimson Left Accent Border
                col.Item().CornerRadius(6).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).BorderLeft(3.5f).BorderColor(Color.FromHex("#BE123C"))
                    .Background(Colors.White).PaddingVertical(4).PaddingHorizontal(10).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("DEPARTMENT").FontSize(6.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        c.Item().PaddingTop(1).Text(emp.DepartmentName ?? "Development").FontSize(8.5f).Bold().FontColor(Color.FromHex("#0F172A"));
                    });

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("DESIGNATION").FontSize(6.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        c.Item().PaddingTop(1).Text(emp.DesignationName ?? "Senior Software Developer").FontSize(8.5f).Bold().FontColor(Color.FromHex("#0F172A"));
                    });

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("REPORT GENERATED").FontSize(6.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        c.Item().PaddingTop(1).Text($"{DateTime.Now:dd MMM yyyy}").FontSize(8.5f).Bold().FontColor(Color.FromHex("#0F172A"));
                    });
                });

                col.Item().Height(6);

                // 3. Section: THE MONTH / PERIOD AT A GLANCE
                SectionHeader(col, glanceTitle);
                col.Item().Height(2.5f);

                col.Item().Row(r =>
                {
                    r.Spacing(5);
                    r.RelativeItem().Element(c => GlanceCard(c, emp.TotalAssigned.ToString(), "TASKS ASSIGNED", "#3B82F6"));
                    r.RelativeItem().Element(c => GlanceCard(c, emp.CompletedCount.ToString(), "COMPLETED", "#10B981"));
                    r.RelativeItem().Element(c => GlanceCard(c, emp.InProgressCount.ToString(), "IN PROGRESS", "#8B5CF6"));
                    r.RelativeItem().Element(c => GlanceCard(c, emp.PendingCount.ToString(), "PENDING", "#F59E0B"));
                    r.RelativeItem().Element(c => GlanceCard(c, (emp.CompletedOverdueCount + emp.PendingOverdueCount).ToString(), "OVERDUE", "#EF4444"));
                });

                col.Item().Height(6);

                // 4. Section: DELIVERY PERFORMANCE
                SectionHeader(col, "DELIVERY PERFORMANCE");
                col.Item().Height(2.5f);

                col.Item().CornerRadius(6).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Padding(7).Row(row =>
                {
                    row.RelativeItem(2.2f).Column(left =>
                    {
                        left.Item().Text("Task completion rate").FontSize(7.5f).Bold().FontColor(Color.FromHex("#0F172A"));
                        left.Item().Text($"{emp.CompletionRate:F1}%").FontSize(17).Bold().FontColor(Color.FromHex("#1D4ED8"));

                        left.Item().PaddingTop(2).Height(5).Row(track =>
                        {
                            float fillFraction = (float)Math.Clamp(emp.CompletionRate / 100.0, 0.05, 1.0);
                            track.RelativeItem(fillFraction).Background(Color.FromHex("#2563EB"));
                            if (fillFraction < 1.0f)
                                track.RelativeItem(1.0f - fillFraction).Background(Color.FromHex("#E2E8F0"));
                        });

                        left.Item().PaddingTop(2).Text($"{emp.CompletedCount} of {emp.TotalAssigned} assigned tasks were completed in this sample period.")
                            .FontSize(6.5f).FontColor(Color.FromHex("#64748B"));

                        left.Item().PaddingTop(3).Row(onTime =>
                        {
                            onTime.AutoItem().Text("On-time completion ").FontSize(7f).Bold().FontColor(Color.FromHex("#0F172A"));
                            onTime.AutoItem().Text($"{emp.OnTimeRate:F1}%").FontSize(7f).Bold().FontColor(Color.FromHex("#10B981"));
                            onTime.AutoItem().Text("  Share of completed tasks finished on or before their due date.")
                                .FontSize(6.5f).FontColor(Color.FromHex("#64748B"));
                        });
                    });

                    row.RelativeItem(0.9f).AlignCenter().AlignMiddle().Column(gauge =>
                    {
                        double rate = Math.Clamp(emp.CompletionRate, 0.0, 100.0);
                        double circumference = 2 * Math.PI * 38;
                        double offset = circumference * (1.0 - (rate / 100.0));
                        string svg = $@"<svg viewBox=""0 0 100 100"" xmlns=""http://www.w3.org/2000/svg"">
                            <circle cx=""50"" cy=""50"" r=""38"" fill=""none"" stroke=""#DBEAFE"" stroke-width=""8""/>
                            <circle cx=""50"" cy=""50"" r=""38"" fill=""none"" stroke=""#2563EB"" stroke-width=""8""
                                    stroke-dasharray=""{circumference:F2}"" stroke-dashoffset=""{offset:F2}""
                                    stroke-linecap=""round"" transform=""rotate(-90 50 50)""/>
                            <text x=""50"" y=""48"" text-anchor=""middle"" font-size=""16"" font-weight=""bold"" fill=""#0F172A"" font-family=""Arial"">{emp.CompletionRate:F1}%</text>
                            <text x=""50"" y=""62"" text-anchor=""middle"" font-size=""7.5"" font-weight=""bold"" fill=""#64748B"" font-family=""Arial"">COMPLETION</text>
                        </svg>";

                        gauge.Item().Height(56).Width(56).Svg(svg);
                    });
                });

                col.Item().Height(6);

                // 5. Section: WORKING TIME & ESTIMATION
                SectionHeader(col, "WORKING TIME & ESTIMATION");
                col.Item().Height(2.5f);

                col.Item().CornerRadius(6).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Column(workBox =>
                {
                    // Top 3 Columns
                    workBox.Item().Row(r =>
                    {
                        r.RelativeItem().PaddingVertical(4).PaddingHorizontal(4).Column(c =>
                        {
                            c.Item().AlignCenter().Text(emp.FormattedWorkedTime).FontSize(12).Bold().FontColor(Color.FromHex("#0F172A"));
                            c.Item().PaddingTop(1).AlignCenter().Text("TOTAL TRACKED TIME").FontSize(5.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        });

                        r.ConstantItem(0.8f).Background(Color.FromHex("#E2E8F0"));

                        r.RelativeItem().PaddingVertical(4).PaddingHorizontal(4).Column(c =>
                        {
                            c.Item().AlignCenter().Text(emp.FormattedAverageActiveDayTime).FontSize(12).Bold().FontColor(Color.FromHex("#0F172A"));
                            c.Item().PaddingTop(1).AlignCenter().Text("AVERAGE PER ACTIVE DAY").FontSize(5.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        });

                        r.ConstantItem(0.8f).Background(Color.FromHex("#E2E8F0"));

                        r.RelativeItem().PaddingVertical(4).PaddingHorizontal(4).Column(c =>
                        {
                            c.Item().AlignCenter().Text(emp.TasksWithTimeLogsCount.ToString()).FontSize(12).Bold().FontColor(Color.FromHex("#0F172A"));
                            c.Item().PaddingTop(1).AlignCenter().Text("TASKS WITH TIME LOGS").FontSize(5.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        });
                    });

                    // Bottom Row (Estimated vs Actual)
                    workBox.Item().Background(Color.FromHex("#F8FAFC")).BorderTop(0.8f).BorderColor(Color.FromHex("#E2E8F0")).PaddingVertical(3).PaddingHorizontal(8).Row(r =>
                    {
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Estimated time").FontSize(5.8f).FontColor(Color.FromHex("#64748B"));
                            c.Item().Text(emp.FormattedEstimatedTime).FontSize(7f).Bold().FontColor(Color.FromHex("#0F172A"));
                        });

                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Actual tracked time").FontSize(5.8f).FontColor(Color.FromHex("#64748B"));
                            c.Item().Text(emp.FormattedWorkedTime).FontSize(7f).Bold().FontColor(Color.FromHex("#0F172A"));
                        });

                        r.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Time used vs. estimate").FontSize(5.8f).FontColor(Color.FromHex("#64748B"));
                            c.Item().Text($"{emp.TimeUsedVsEstimatePercent:F1}%").FontSize(7f).Bold().FontColor(Color.FromHex("#0F172A"));
                        });
                    });
                });

                col.Item().PaddingTop(1.5f).Text("Tracked time is based on recorded task work sessions. It represents time logged in the system, not necessarily the employee's full office attendance hours.")
                    .FontSize(5.2f).FontColor(Color.FromHex("#64748B"));

                col.Item().Height(6);

                // 6. Section: DELIVERY TREND (WEEKLY or MONTHLY)
                SectionHeader(col, trendTitle, trendSubtitle);
                col.Item().Height(2.5f);

                var trends = emp.WeeklyTrends ?? new List<WeeklyDeliveryTrendDto>();

                col.Item().Row(r =>
                {
                    r.Spacing(4);
                    foreach (var w in trends)
                    {
                        r.RelativeItem().CornerRadius(6).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).PaddingVertical(3).Column(c =>
                        {
                            c.Item().AlignCenter().Text(w.CompletedCount.ToString()).FontSize(11).Bold().FontColor(Color.FromHex("#0F172A"));
                            c.Item().PaddingTop(1).AlignCenter().Text(w.WeekLabel.ToUpper()).FontSize(5.5f).Bold().FontColor(Color.FromHex("#64748B"));
                        });
                    }
                });

                col.Item().Height(3);

                // Trend Table with Burgundy/Navy Header
                col.Item().Table(tbl =>
                {
                    tbl.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(2.5f);
                        cols.RelativeColumn(2f);
                        cols.RelativeColumn(2f);
                        cols.RelativeColumn(2.5f);
                    });

                    tbl.Header(hdr =>
                    {
                        hdr.Cell().Element(HeaderStyle).Text(colHeader);
                        hdr.Cell().Element(HeaderStyle).Text("ASSIGNED");
                        hdr.Cell().Element(HeaderStyle).Text("COMPLETED");
                        hdr.Cell().Element(HeaderStyle).Text("TRACKED TIME");

                        static IContainer HeaderStyle(IContainer cell) =>
                            cell.Background(Color.FromHex("#4C0519")).PaddingVertical(3f).PaddingHorizontal(8)
                                .DefaultTextStyle(x => x.FontColor(Colors.White).FontSize(6.5f).Bold());
                    });

                    foreach (var w in trends)
                    {
                        tbl.Cell().Element(CellStyle).Text(w.WeekLabel);
                        tbl.Cell().Element(CellStyle).Text(w.AssignedCount.ToString());
                        tbl.Cell().Element(CellStyle).Text(w.CompletedCount.ToString());
                        tbl.Cell().Element(CellStyle).Text(w.FormattedTrackedTime);
                    }

                    static IContainer CellStyle(IContainer cell) =>
                        cell.BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0")).PaddingVertical(2f).PaddingHorizontal(8)
                            .DefaultTextStyle(x => x.FontSize(6.2f));
                });

                col.Item().Height(6);

                // 7. HOW TO READ THIS REPORT (Soft Pink Container with Crimson Left Accent)
                col.Item().CornerRadius(6).Background(Color.FromHex("#FFF1F2")).Border(0.8f).BorderColor(Color.FromHex("#FFE4E6"))
                    .BorderLeft(3.5f).BorderColor(Color.FromHex("#BE123C")).PaddingVertical(3.5f).PaddingHorizontal(8).Column(info =>
                {
                    info.Item().Text("HOW TO READ THIS REPORT").FontSize(6.5f).Bold().FontColor(Color.FromHex("#BE123C"));
                    info.Item().Height(1f);

                    info.Item().DefaultTextStyle(x => x.FontSize(5.5f)).Text(t =>
                    {
                        t.Span("Completed: ").Bold().FontColor(Color.FromHex("#0F172A"));
                        t.Span("Tasks marked complete.").FontColor(Color.FromHex("#334155"));
                    });

                    info.Item().PaddingTop(0.8f).DefaultTextStyle(x => x.FontSize(5.5f)).Text(t =>
                    {
                        t.Span("Overdue: ").Bold().FontColor(Color.FromHex("#0F172A"));
                        t.Span("Tasks past their due date and still incomplete at report cut-off.").FontColor(Color.FromHex("#334155"));
                    });

                    info.Item().PaddingTop(0.8f).DefaultTextStyle(x => x.FontSize(5.5f)).Text(t =>
                    {
                        t.Span("Active-day average: ").Bold().FontColor(Color.FromHex("#0F172A"));
                        t.Span("Total tracked time divided by days with at least one time entry.").FontColor(Color.FromHex("#334155"));
                    });

                    info.Item().PaddingTop(0.8f).DefaultTextStyle(x => x.FontSize(5.5f)).Text(t =>
                    {
                        t.Span("Time vs. estimate: ").Bold().FontColor(Color.FromHex("#0F172A"));
                        t.Span("Logged time compared with planned task estimates; not a standalone productivity score.").FontColor(Color.FromHex("#334155"));
                    });
                });

                col.Item().Height(3);

                // 8. Disclaimer
                col.Item().Text("SAMPLE REPORT • All figures shown are illustrative. Replace with verified employee task and time-log data before production use.")
                    .FontSize(5.2f).FontColor(Color.FromHex("#64748B"));
            });
        }

        private void SectionHeader(ColumnDescriptor col, string title, string? subtitle = null)
        {
            col.Item().Row(r =>
            {
                r.AutoItem().Text("— ").FontSize(8.5f).Bold().FontColor(Color.FromHex("#BE123C"));
                r.RelativeItem().Text(title).FontSize(7.5f).Bold().FontColor(Color.FromHex("#0F172A"));
            });

            if (!string.IsNullOrEmpty(subtitle))
            {
                col.Item().PaddingTop(1).Text(subtitle).FontSize(6.5f).FontColor(Color.FromHex("#64748B"));
            }
        }

        private void GlanceCard(IContainer container, string count, string label, string dotColorHex)
        {
            container.CornerRadius(6).Border(0.8f).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Padding(5).Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.AutoItem().Text("●").FontSize(8).FontColor(Color.FromHex(dotColorHex));
                    row.RelativeItem().AlignRight().Text(count).FontSize(13).Bold().FontColor(Color.FromHex("#0F172A"));
                });
                col.Item().PaddingTop(2).Text(label).FontSize(5.5f).Bold().FontColor(Color.FromHex("#64748B"));
            });
        }

        private static string GetInitials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "U";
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
                var fallbackTrends = new List<WeeklyDeliveryTrendDto>();
                if (summary != null && summary.IsMonthlyTrend)
                {
                    fallbackTrends = new List<WeeklyDeliveryTrendDto>
                    {
                        new WeeklyDeliveryTrendDto { WeekLabel = "Jun", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Jul", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Aug", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Sep", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Oct", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Nov", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                    };
                }
                else
                {
                    fallbackTrends = new List<WeeklyDeliveryTrendDto>
                    {
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 1", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 2", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 3", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                        new WeeklyDeliveryTrendDto { WeekLabel = "Week 4", AssignedCount = 0, CompletedCount = 0, FormattedTrackedTime = "0m" },
                    };
                }

                employees.Add(new EmployeeReportItemDto
                {
                    EmployeeId = 1,
                    EmployeeCode = "EMP001",
                    EmployeeName = "Bhuvi R",
                    DepartmentName = "Development",
                    DesignationName = "Senior Software Developer",
                    TotalAssigned = 0,
                    CompletedCount = 0,
                    InProgressCount = 0,
                    PendingCount = 0,
                    PendingOverdueCount = 0,
                    CompletionRate = 0.0,
                    OnTimeRate = 0.0,
                    FormattedWorkedTime = "0m",
                    FormattedAverageActiveDayTime = "0m",
                    TasksWithTimeLogsCount = 0,
                    FormattedEstimatedTime = "160h",
                    TimeUsedVsEstimatePercent = 0.0,
                    IsMonthlyTrend = summary?.IsMonthlyTrend ?? false,
                    TrendSectionTitle = summary?.TrendSectionTitle ?? "WEEKLY DELIVERY TREND",
                    TrendSectionSubtitle = summary?.TrendSectionSubtitle ?? "Tasks completed each week",
                    TrendColumnHeader = summary?.TrendColumnHeader ?? "WEEK",
                    PeriodAtAGlanceTitle = summary?.PeriodAtAGlanceTitle ?? "THE MONTH AT A GLANCE",
                    WeeklyTrends = fallbackTrends
                });
            }

            var sb = new StringBuilder();
            sb.Append($@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Employee Performance Report</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; }}
        body {{ background: #f1f5f9; color: #1e293b; padding: 24px 12px; }}
        .btn-bar {{ max-width: 820px; margin: 0 auto 16px auto; display: flex; justify-content: flex-end; gap: 10px; }}
        .btn {{ padding: 8px 18px; border-radius: 6px; font-size: 13px; font-weight: 600; cursor: pointer; text-decoration: none; border: none; }}
        .btn-print {{ background: #ffffff; border: 1px solid #cbd5e1; color: #0f172a; }}
        .btn-download {{ background: #be123c; color: #ffffff; }}
        .report-sheet {{ max-width: 820px; margin: 0 auto 30px auto; background: #ffffff; padding: 28px 32px; box-shadow: 0 4px 20px rgba(0,0,0,0.06); border-radius: 4px; position: relative; }}
        .page-running-hdr {{ display: flex; justify-content: space-between; font-size: 10px; font-weight: 700; color: #64748b; margin-bottom: 12px; letter-spacing: 0.05em; }}
        .hero-banner {{ background: #1e1035; color: #ffffff; padding: 22px 24px; display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 12px; border-radius: 4px; }}
        .hero-tag {{ font-size: 10px; font-weight: 700; color: #c084fc; letter-spacing: 0.08em; text-transform: uppercase; }}
        .hero-banner h1 {{ font-size: 22px; font-weight: 800; line-height: 1.1; margin-top: 2px; }}
        .hero-banner h2 {{ font-size: 28px; font-weight: 800; line-height: 1.1; margin-bottom: 4px; }}
        .hero-subtitle {{ font-size: 11px; color: #cbd5e1; }}
        .hero-period {{ display: inline-flex; align-items: center; gap: 6px; font-size: 10px; font-weight: 700; color: #ffffff; margin-top: 14px; letter-spacing: 0.04em; }}
        .period-pill {{ background: #311a54; padding: 2px 8px; border-radius: 3px; font-weight: 800; }}
        .hero-right {{ display: flex; align-items: center; gap: 12px; }}
        .avatar-circle {{ width: 50px; height: 50px; border-radius: 50%; background: #78350f; color: #ffffff; font-size: 18px; font-weight: 800; display: flex; align-items: center; justify-content: center; }}
        .hero-id-col {{ text-align: left; }}
        .hero-badge {{ font-size: 9px; font-weight: 700; color: #c084fc; letter-spacing: 0.08em; text-transform: uppercase; }}
        .hero-code {{ font-size: 24px; font-weight: 800; color: #ffffff; margin-top: 2px; }}
        .hero-name {{ font-size: 12px; color: #e2e8f0; }}
        .sample-badge {{ display: inline-block; background: #064e3b; color: #34d399; font-size: 9px; font-weight: 800; padding: 2px 7px; border-radius: 3px; margin-top: 4px; }}
        .meta-bar {{ display: grid; grid-template-columns: 1fr 1fr 1fr; border: 1px solid #e2e8f0; border-left: 4px solid #be123c; padding: 10px 16px; margin-bottom: 14px; background: #ffffff; }}
        .meta-col .label {{ font-size: 9px; font-weight: 700; color: #64748b; letter-spacing: 0.04em; }}
        .meta-col .val {{ font-size: 12px; font-weight: 700; color: #0f172a; margin-top: 2px; }}
        .sec-title {{ display: flex; align-items: center; gap: 6px; font-size: 11px; font-weight: 800; color: #0f172a; letter-spacing: 0.04em; margin-bottom: 6px; text-transform: uppercase; }}
        .sec-title .dash {{ color: #be123c; font-weight: 900; }}
        .sec-sub {{ font-size: 10px; color: #64748b; margin-top: -3px; margin-bottom: 8px; }}
        .glance-grid {{ display: grid; grid-template-columns: repeat(5, 1fr); gap: 8px; margin-bottom: 14px; }}
        .glance-card {{ border: 1px solid #e2e8f0; border-radius: 4px; padding: 10px 8px; background: #ffffff; }}
        .glance-top {{ display: flex; justify-content: space-between; align-items: center; }}
        .glance-dot {{ width: 8px; height: 8px; border-radius: 50%; display: inline-block; }}
        .glance-num {{ font-size: 20px; font-weight: 800; line-height: 1; color: #0f172a; }}
        .glance-lbl {{ font-size: 8.5px; font-weight: 700; color: #64748b; margin-top: 6px; letter-spacing: 0.04em; }}
        .delivery-card {{ background: #ffffff; border: 1px solid #e2e8f0; border-radius: 4px; padding: 14px 18px; display: grid; grid-template-columns: 2fr 1fr; gap: 16px; align-items: center; margin-bottom: 14px; }}
        .delivery-card h3 {{ font-size: 11px; font-weight: 700; color: #0f172a; }}
        .rate-large {{ font-size: 26px; font-weight: 800; color: #1d4ed8; margin: 2px 0 6px 0; }}
        .progress-track {{ height: 7px; background: #e2e8f0; border-radius: 4px; overflow: hidden; margin-bottom: 6px; }}
        .progress-fill {{ height: 100%; background: #2563eb; }}
        .rate-desc {{ font-size: 10px; color: #64748b; }}
        .ontime-row {{ font-size: 10.5px; font-weight: 700; color: #0f172a; margin-top: 8px; }}
        .ontime-row span {{ color: #10b981; }}
        .circle-gauge {{ width: 84px; height: 84px; border-radius: 50%; border: 8px solid #dbeafe; border-top-color: #2563eb; border-right-color: #2563eb; display: flex; flex-direction: column; align-items: center; justify-content: center; margin: 0 auto; }}
        .circle-gauge .c-pct {{ font-size: 14px; font-weight: 800; color: #0f172a; }}
        .circle-gauge .c-lbl {{ font-size: 7.5px; font-weight: 800; color: #64748b; letter-spacing: 0.05em; }}
        .working-box {{ border: 1px solid #e2e8f0; border-radius: 4px; margin-bottom: 4px; overflow: hidden; }}
        .working-top {{ display: grid; grid-template-columns: repeat(3, 1fr); text-align: center; }}
        .working-top .work-cell {{ padding: 10px 6px; border-right: 1px solid #e2e8f0; }}
        .working-top .work-cell:last-child {{ border-right: none; }}
        .working-bottom {{ background: #f8fafc; border-top: 1px solid #e2e8f0; display: grid; grid-template-columns: repeat(3, 1fr); padding: 8px 14px; }}
        .work-est-col .lbl {{ font-size: 9px; color: #64748b; }}
        .work-est-col .val {{ font-size: 11px; font-weight: 700; color: #0f172a; margin-top: 1px; }}
        .work-subtext {{ font-size: 8.5px; color: #64748b; line-height: 1.4; margin-bottom: 14px; }}
        .weekly-cards-grid {{ display: grid; grid-template-columns: repeat(4, 1fr); gap: 8px; margin-bottom: 10px; }}
        .week-card-box {{ height: 42px; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 4px; display: flex; flex-direction: column; align-items: center; justify-content: center; }}
        .week-card-num {{ font-size: 16px; font-weight: 800; color: #0f172a; line-height: 1; }}
        .week-card-lbl {{ font-size: 8px; font-weight: 700; color: #64748b; margin-top: 3px; letter-spacing: 0.04em; }}
        .weekly-table {{ width: 100%; border-collapse: collapse; text-align: left; margin-bottom: 14px; }}
        .weekly-table th {{ background: #541228; color: #ffffff; font-size: 9.5px; font-weight: 700; padding: 6px 12px; text-transform: uppercase; letter-spacing: 0.03em; }}
        .weekly-table td {{ padding: 7px 12px; border-bottom: 1px solid #e2e8f0; font-size: 10.5px; color: #1e293b; }}
        .info-card {{ background: #fff1f2; border: 1px solid #ffe4e6; border-left: 4px solid #be123c; border-radius: 4px; padding: 10px 14px; margin-bottom: 10px; }}
        .info-card h4 {{ font-size: 10px; font-weight: 800; color: #be123c; letter-spacing: 0.04em; margin-bottom: 6px; }}
        .info-card p {{ font-size: 9.5px; line-height: 1.4; color: #334155; margin-bottom: 3px; }}
        .info-card strong {{ color: #0f172a; }}
        .disclaimer-text {{ font-size: 8.5px; color: #64748b; margin-bottom: 12px; }}
        @media print {{
            body {{ background: #fff; padding: 0; }}
            .btn-bar {{ display: none; }}
            .report-sheet {{ box-shadow: none; padding: 14px 18px; margin: 0; page-break-after: always; }}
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
                var trends = emp.WeeklyTrends ?? new List<WeeklyDeliveryTrendDto>();
                string initials = GetInitials(emp.EmployeeName);
                string periodStr = !string.IsNullOrWhiteSpace(summary?.FilterLabel) ? summary.FilterLabel.ToUpper() : "LAST 6 MONTHS";
                string glanceTitle = !string.IsNullOrEmpty(emp.PeriodAtAGlanceTitle) ? emp.PeriodAtAGlanceTitle : (summary?.PeriodAtAGlanceTitle ?? "THE MONTH AT A GLANCE");
                string trendTitle = !string.IsNullOrEmpty(emp.TrendSectionTitle) ? emp.TrendSectionTitle : (summary?.TrendSectionTitle ?? "WEEKLY DELIVERY TREND");
                string trendSubtitle = !string.IsNullOrEmpty(emp.TrendSectionSubtitle) ? emp.TrendSectionSubtitle : (summary?.TrendSectionSubtitle ?? "Tasks completed each week");
                string colHeader = !string.IsNullOrEmpty(emp.TrendColumnHeader) ? emp.TrendColumnHeader : (summary?.TrendColumnHeader ?? "WEEK");

                sb.Append($@"
    <div class=""report-sheet"">
        <div class=""page-running-hdr"">
            <span>TASK MANAGEMENT SYSTEM / CONFIDENTIAL</span>
            <span>{pageCounter}</span>
        </div>

        <div class=""hero-banner"">
            <div>
                <div class=""hero-tag"">EMPLOYEE REPORTS</div>
                <h1>Employee</h1>
                <h2>Performance</h2>
                <div class=""hero-subtitle"">A clear snapshot of delivery, focus and working time</div>
                <div class=""hero-period"">
                    <span style=""color:#f59e0b;"">●</span> REPORTING PERIOD <span class=""period-pill"">{periodStr}</span>
                </div>
            </div>
            <div class=""hero-right"">
                <div class=""avatar-circle"">{initials}</div>
                <div class=""hero-id-col"">
                    <div class=""hero-badge"">INDIVIDUAL REPORT</div>
                    <div class=""hero-code"">{emp.EmployeeCode}</div>
                    <div class=""hero-name"">{emp.EmployeeName}</div>
                    <div class=""sample-badge"">SAMPLE</div>
                </div>
            </div>
        </div>

        <div class=""meta-bar"">
            <div class=""meta-col"">
                <div class=""label"">DEPARTMENT</div>
                <div class=""val"">{emp.DepartmentName}</div>
            </div>
            <div class=""meta-col"">
                <div class=""label"">DESIGNATION</div>
                <div class=""val"">{emp.DesignationName}</div>
            </div>
            <div class=""meta-col"">
                <div class=""label"">REPORT GENERATED</div>
                <div class=""val"">{DateTime.Now:dd MMM yyyy}</div>
            </div>
        </div>

        <div class=""sec-title""><span class=""dash"">—</span> {glanceTitle}</div>
        <div class=""glance-grid"">
            <div class=""glance-card"">
                <div class=""glance-top"">
                    <span class=""glance-dot"" style=""background:#3b82f6;""></span>
                    <span class=""glance-num"">{emp.TotalAssigned}</span>
                </div>
                <div class=""glance-lbl"">TASKS ASSIGNED</div>
            </div>
            <div class=""glance-card"">
                <div class=""glance-top"">
                    <span class=""glance-dot"" style=""background:#10b981;""></span>
                    <span class=""glance-num"">{emp.CompletedCount}</span>
                </div>
                <div class=""glance-lbl"">COMPLETED</div>
            </div>
            <div class=""glance-card"">
                <div class=""glance-top"">
                    <span class=""glance-dot"" style=""background:#8b5cf6;""></span>
                    <span class=""glance-num"">{emp.InProgressCount}</span>
                </div>
                <div class=""glance-lbl"">IN PROGRESS</div>
            </div>
            <div class=""glance-card"">
                <div class=""glance-top"">
                    <span class=""glance-dot"" style=""background:#f59e0b;""></span>
                    <span class=""glance-num"">{emp.PendingCount}</span>
                </div>
                <div class=""glance-lbl"">PENDING</div>
            </div>
            <div class=""glance-card"">
                <div class=""glance-top"">
                    <span class=""glance-dot"" style=""background:#ef4444;""></span>
                    <span class=""glance-num"">{emp.CompletedOverdueCount + emp.PendingOverdueCount}</span>
                </div>
                <div class=""glance-lbl"">OVERDUE</div>
            </div>
        </div>

        <div class=""sec-title""><span class=""dash"">—</span> DELIVERY PERFORMANCE</div>
        <div class=""delivery-card"">
            <div>
                <h3>Task completion rate</h3>
                <div class=""rate-large"">{emp.CompletionRate:F1}%</div>
                <div class=""progress-track"">
                    <div class=""progress-fill"" style=""width: {Math.Clamp(emp.CompletionRate, 5, 100)}%;""></div>
                </div>
                <div class=""rate-desc"">{emp.CompletedCount} of {emp.TotalAssigned} assigned tasks were completed in this sample period.</div>
                <div class=""ontime-row"">On-time completion  <span>{emp.OnTimeRate:F1}%</span>  <span style=""font-weight:normal;color:#64748b;"">Share of completed tasks finished on or before their due date.</span></div>
            </div>
            <div>
                <div class=""circle-gauge"">
                    <div class=""c-pct"">{emp.CompletionRate:F1}%</div>
                    <div class=""c-lbl"">COMPLETION</div>
                </div>
            </div>
        </div>

        <div class=""sec-title""><span class=""dash"">—</span> WORKING TIME & ESTIMATION</div>
        <div class=""working-box"">
            <div class=""working-top"">
                <div class=""work-cell"">
                    <div class=""glance-num"">{emp.FormattedWorkedTime}</div>
                    <div class=""glance-lbl"">TOTAL TRACKED TIME</div>
                </div>
                <div class=""work-cell"">
                    <div class=""glance-num"">{emp.FormattedAverageActiveDayTime}</div>
                    <div class=""glance-lbl"">AVERAGE PER ACTIVE DAY</div>
                </div>
                <div class=""work-cell"">
                    <div class=""glance-num"">{emp.TasksWithTimeLogsCount}</div>
                    <div class=""glance-lbl"">TASKS WITH TIME LOGS</div>
                </div>
            </div>
            <div class=""working-bottom"">
                <div class=""work-est-col"">
                    <div class=""lbl"">Estimated time</div>
                    <div class=""val"">{emp.FormattedEstimatedTime}</div>
                </div>
                <div class=""work-est-col"">
                    <div class=""lbl"">Actual tracked time</div>
                    <div class=""val"">{emp.FormattedWorkedTime}</div>
                </div>
                <div class=""work-est-col"">
                    <div class=""lbl"">Time used vs. estimate</div>
                    <div class=""val"">{emp.TimeUsedVsEstimatePercent:F1}%</div>
                </div>
            </div>
        </div>
        <div class=""work-subtext"">
            Tracked time is based on recorded task work sessions. It represents time logged in the system, not necessarily the employee's full office attendance hours.
        </div>

        <div class=""sec-title""><span class=""dash"">—</span> {trendTitle}</div>
        <div class=""sec-sub"">{trendSubtitle}</div>

        <div class=""weekly-cards-grid"" style=""grid-template-columns: repeat({trends.Count}, 1fr);"">");

                foreach (var w in trends)
                {
                    sb.Append($@"
            <div class=""week-card-box"">
                <div class=""week-card-num"">{w.CompletedCount}</div>
                <div class=""week-card-lbl"">{w.WeekLabel.ToUpper()}</div>
            </div>");
                }

                sb.Append($@"
        </div>

        <table class=""weekly-table"">
            <thead>
                <tr>
                    <th>{colHeader}</th>
                    <th>ASSIGNED</th>
                    <th>COMPLETED</th>
                    <th>TRACKED TIME</th>
                </tr>
            </thead>
            <tbody>");

                foreach (var w in trends)
                {
                    sb.Append($@"
                <tr>
                    <td>{w.WeekLabel}</td>
                    <td>{w.AssignedCount}</td>
                    <td>{w.CompletedCount}</td>
                    <td>{w.FormattedTrackedTime}</td>
                </tr>");
                }

                sb.Append($@"
            </tbody>
        </table>

        <div class=""info-card"">
            <h4>HOW TO READ THIS REPORT</h4>
            <p><strong>Completed:</strong> Tasks marked complete.</p>
            <p><strong>Overdue:</strong> Tasks past their due date and still incomplete at report cut-off.</p>
            <p><strong>Active-day average:</strong> Total tracked time divided by days with at least one time entry.</p>
            <p><strong>Time vs. estimate:</strong> Logged time compared with planned task estimates; not a standalone productivity score.</p>
        </div>

        <div class=""disclaimer-text"">
            SAMPLE REPORT • All figures shown are illustrative. Replace with verified employee task and time-log data before production use.
        </div>

        <div class=""page-running-hdr"" style=""margin-top: 14px; margin-bottom: 0;"">
            <span>TASK MANAGEMENT SYSTEM / CONFIDENTIAL</span>
            <span>{pageCounter}</span>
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
