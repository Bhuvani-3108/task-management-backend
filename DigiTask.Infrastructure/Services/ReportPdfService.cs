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

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(1.2f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(8.5f).FontFamily("Arial").FontColor(Colors.Grey.Darken3));

                    page.Header().Element(c => ComposeHeader(c, summary, companyName));
                    page.Content().Element(c => ComposeContent(c, summary, employees));
                    page.Footer().Element(ComposeFooter);
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, ReportPeriodSummaryDto summary, string companyName)
        {
            container.Column(col =>
            {
                col.Item().Background(Color.FromHex("#0F172A")).Padding(12).Row(row =>
                {
                    row.RelativeItem().Column(titleCol =>
                    {
                        titleCol.Item().Text(companyName).FontSize(15).Bold().FontColor(Colors.White);
                        titleCol.Item().Text("Employee Task Status, Working Time & Performance Report")
                            .FontSize(9).FontColor(Color.FromHex("#94A3B8"));
                    });

                    row.ConstantItem(220).AlignRight().Column(metaCol =>
                    {
                        metaCol.Item().Text($"Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}")
                            .FontSize(8).FontColor(Color.FromHex("#94A3B8"));
                        metaCol.Item().Text($"Filter Period: {summary.FilterLabel}")
                            .FontSize(8.5f).Bold().FontColor(Color.FromHex("#F87171"));
                    });
                });

                // Red accent line
                col.Item().Height(3).Background(Color.FromHex("#EF4444"));

                col.Item().Height(10);
            });
        }

        private void ComposeContent(IContainer container, ReportPeriodSummaryDto summary, List<EmployeeReportItemDto> employees)
        {
            container.Column(col =>
            {
                // Executive KPI Summary Cards
                col.Item().Row(kpiRow =>
                {
                    kpiRow.Spacing(8);

                    kpiRow.RelativeItem().Element(c => ComposeKpiCard(c, "Total Tasks", summary.TotalTasks.ToString(), $"{summary.TotalCompletedTasks} completed", "#64748B"));
                    kpiRow.RelativeItem().Element(c => ComposeKpiCard(c, "Completed On-Time", summary.CompletedOnTimeTasks.ToString(), $"{summary.OnTimeCompletionRate}% on-time rate", "#16A34A"));
                    kpiRow.RelativeItem().Element(c => ComposeKpiCard(c, "Completed Overdue", summary.CompletedOverdueTasks.ToString(), "completed after deadline", "#DC2626"));
                    kpiRow.RelativeItem().Element(c => ComposeKpiCard(c, "In Progress / Active", (summary.InProgressTasks + summary.PendingTasks).ToString(), $"{summary.PendingOverdueTasks} overdue pending", "#2563EB"));
                    kpiRow.RelativeItem().Element(c => ComposeKpiCard(c, "Total Working Time", summary.FormattedTotalWorkedTime, $"Avg {summary.FormattedAverageWorkedTime} / task", "#7C3AED"));
                    kpiRow.RelativeItem().Element(c => ComposeKpiCard(c, "On-Time Success Rate", $"{summary.OnTimeCompletionRate}%", summary.OnTimeCompletionRate >= 80 ? "Optimal Delivery" : "Needs Attention", "#0D9488"));
                });

                col.Item().Height(12);

                // Section Header
                col.Item().Row(r =>
                {
                    r.RelativeItem().Text("Employee Performance & Status Breakdown")
                        .FontSize(11).Bold().FontColor(Color.FromHex("#0F172A"));
                    r.ConstantItem(200).AlignRight().Text($"Total Team Members: {employees.Count}")
                        .FontSize(8.5f).FontColor(Colors.Grey.Medium);
                });

                col.Item().Height(6);

                // Employee Table
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(24);  // #
                        columns.RelativeColumn(3);   // Name & Role
                        columns.RelativeColumn(2.2f);// Dept
                        columns.ConstantColumn(46);  // Assigned
                        columns.ConstantColumn(46);  // On-Time
                        columns.ConstantColumn(46);  // Overdue
                        columns.ConstantColumn(46);  // In Progress
                        columns.ConstantColumn(48);  // Pend Overdue
                        columns.RelativeColumn(1.8f);// Working Time
                        columns.RelativeColumn(1.6f);// Avg / Task
                        columns.ConstantColumn(52);  // On-Time %
                        columns.RelativeColumn(1.8f);// Rating
                    });

                    // Header row
                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("#");
                        header.Cell().Element(HeaderStyle).Text("Employee Name");
                        header.Cell().Element(HeaderStyle).Text("Department");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("Assigned");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("On-Time");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("Overdue");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("In Prog");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("Overdue Pnd");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("Work Time");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("Avg/Task");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("On-Time %");
                        header.Cell().Element(HeaderStyle).AlignCenter().Text("Rating");

                        static IContainer HeaderStyle(IContainer cell) =>
                            cell.Background(Color.FromHex("#1E293B")).PaddingVertical(5).PaddingHorizontal(3)
                                .DefaultTextStyle(x => x.FontColor(Colors.White).FontSize(7.5f).Bold());
                    });

                    // Body rows
                    int index = 1;
                    foreach (var emp in employees)
                    {
                        var bg = (index % 2 == 0) ? Color.FromHex("#F8FAFC") : Colors.White;

                        table.Cell().Element(c => CellStyle(c, bg)).Text(index.ToString());

                        table.Cell().Element(c => CellStyle(c, bg)).Column(nameCol =>
                        {
                            nameCol.Item().Text(emp.EmployeeName).Bold().FontColor(Color.FromHex("#0F172A"));
                            if (!string.IsNullOrEmpty(emp.RoleName))
                                nameCol.Item().Text(emp.RoleName).FontSize(7).FontColor(Colors.Grey.Medium);
                        });

                        table.Cell().Element(c => CellStyle(c, bg)).Text(emp.DepartmentName ?? "—");

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter().Text(emp.TotalAssigned.ToString()).Bold();

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.CompletedOnTimeCount.ToString()).Bold().FontColor(Color.FromHex("#16A34A"));

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.CompletedOverdueCount.ToString()).Bold().FontColor(Color.FromHex("#DC2626"));

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.InProgressCount.ToString());

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.PendingOverdueCount > 0 ? emp.PendingOverdueCount.ToString() : "0")
                            .FontColor(emp.PendingOverdueCount > 0 ? Color.FromHex("#DC2626") : Colors.Grey.Medium);

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.FormattedWorkedTime).Bold().FontColor(Color.FromHex("#6D28D9"));

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.FormattedAverageTime).FontColor(Colors.Grey.Darken1);

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text($"{emp.OnTimeRate}%").Bold()
                            .FontColor(emp.OnTimeRate >= 80 ? Color.FromHex("#16A34A") : emp.OnTimeRate >= 60 ? Color.FromHex("#D97706") : Color.FromHex("#DC2626"));

                        table.Cell().Element(c => CellStyle(c, bg)).AlignCenter()
                            .Text(emp.Rating).Bold()
                            .FontColor(emp.Rating == "Excellent" ? Color.FromHex("#16A34A") : emp.Rating == "Good" ? Color.FromHex("#2563EB") : Color.FromHex("#DC2626"));

                        index++;
                    }

                    // Total footer row
                    table.Footer(footer =>
                    {
                        footer.Cell().Element(FooterStyle).Text("Total");
                        footer.Cell().Element(FooterStyle).Text($"{employees.Count} Members");
                        footer.Cell().Element(FooterStyle).Text("—");
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.TotalTasks.ToString()).Bold();
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.CompletedOnTimeTasks.ToString()).Bold().FontColor(Color.FromHex("#16A34A"));
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.CompletedOverdueTasks.ToString()).Bold().FontColor(Color.FromHex("#DC2626"));
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.InProgressTasks.ToString()).Bold();
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.PendingOverdueTasks.ToString()).Bold().FontColor(Color.FromHex("#DC2626"));
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.FormattedTotalWorkedTime).Bold().FontColor(Color.FromHex("#6D28D9"));
                        footer.Cell().Element(FooterStyle).AlignCenter().Text(summary.FormattedAverageWorkedTime).Bold();
                        footer.Cell().Element(FooterStyle).AlignCenter().Text($"{summary.OnTimeCompletionRate}%").Bold();
                        footer.Cell().Element(FooterStyle).AlignCenter().Text("—");

                        static IContainer FooterStyle(IContainer cell) =>
                            cell.Background(Color.FromHex("#E2E8F0")).BorderTop(1).BorderColor(Color.FromHex("#94A3B8"))
                                .PaddingVertical(5).PaddingHorizontal(3)
                                .DefaultTextStyle(x => x.FontSize(7.5f).Bold().FontColor(Color.FromHex("#0F172A")));
                    });

                    static IContainer CellStyle(IContainer cell, string bg) =>
                        cell.Background(bg).BorderBottom(0.5f).BorderColor(Color.FromHex("#E2E8F0"))
                            .PaddingVertical(4).PaddingHorizontal(3);
                });
            });
        }

        private void ComposeKpiCard(IContainer container, string title, string value, string subtitle, string accentColorHex)
        {
            container.Border(1).BorderColor(Color.FromHex("#E2E8F0")).Background(Colors.White).Column(col =>
            {
                col.Item().Height(2.5f).Background(Color.FromHex(accentColorHex));

                col.Item().Padding(6).Column(inner =>
                {
                    inner.Item().Text(title).FontSize(7).FontColor(Colors.Grey.Medium);
                    inner.Item().Text(value).FontSize(13).Bold().FontColor(Color.FromHex("#0F172A"));
                    inner.Item().Text(subtitle).FontSize(6.5f).FontColor(Colors.Grey.Darken1);
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.BorderTop(1).BorderColor(Color.FromHex("#E2E8F0")).PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text("DigiTask Performance Management System • Confidential • Internal Use Only")
                    .FontSize(7.5f).FontColor(Colors.Grey.Medium);

                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }

        public string GenerateTaskReportHtml(TaskReportDto report, string companyName = "DigiCHERRY Private Limited")
        {
            var summary = report.Summary;
            var employees = report.EmployeeReports ?? new List<EmployeeReportItemDto>();

            var sb = new StringBuilder();
            sb.Append($@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{companyName} - Task Performance & Status Report</title>
    <style>
        * {{ margin: 0; padding: 0; box-sizing: border-box; font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; }}
        body {{ background: #f8fafc; color: #1e293b; padding: 24px; font-size: 13px; }}
        .report-page {{ max-width: 1400px; margin: 0 auto; background: #ffffff; border-radius: 12px; box-shadow: 0 4px 20px rgba(0,0,0,0.06); overflow: hidden; }}
        .report-header {{ background: #0f172a; color: #ffffff; padding: 24px 32px; border-bottom: 4px solid #ef4444; display: flex; justify-content: space-between; align-items: flex-start; }}
        .report-header h1 {{ font-size: 22px; font-weight: 700; margin-bottom: 4px; }}
        .report-header p {{ font-size: 13px; color: #94a3b8; }}
        .header-meta {{ text-align: right; }}
        .header-meta .period {{ font-size: 14px; font-weight: 600; color: #f87171; }}
        .header-meta .date {{ font-size: 12px; color: #94a3b8; margin-top: 4px; }}
        .report-body {{ padding: 28px 32px; }}
        .actions-bar {{ display: flex; justify-content: flex-end; gap: 12px; margin-bottom: 20px; }}
        .btn {{ padding: 9px 18px; border-radius: 8px; font-size: 13px; font-weight: 600; cursor: pointer; text-decoration: none; display: inline-flex; align-items: center; gap: 6px; border: none; }}
        .btn-primary {{ background: #ef4444; color: #fff; }}
        .btn-primary:hover {{ background: #dc2626; }}
        .btn-outline {{ background: #fff; border: 1px solid #cbd5e1; color: #475569; }}
        .btn-outline:hover {{ background: #f1f5f9; }}
        .kpi-grid {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 16px; margin-bottom: 28px; }}
        .kpi-card {{ background: #ffffff; border: 1px solid #e2e8f0; border-radius: 10px; padding: 16px; position: relative; overflow: hidden; }}
        .kpi-card::before {{ content: ''; position: absolute; top: 0; left: 0; right: 0; height: 3px; }}
        .kpi-card.total::before {{ background: #64748b; }}
        .kpi-card.ontime::before {{ background: #16a34a; }}
        .kpi-card.overdue::before {{ background: #dc2626; }}
        .kpi-card.active::before {{ background: #2563eb; }}
        .kpi-card.hours::before {{ background: #7c3aed; }}
        .kpi-card.rate::before {{ background: #0d9488; }}
        .kpi-label {{ font-size: 12px; color: #64748b; font-weight: 500; margin-bottom: 6px; }}
        .kpi-value {{ font-size: 24px; font-weight: 700; color: #0f172a; margin-bottom: 4px; }}
        .kpi-sub {{ font-size: 11px; color: #94a3b8; }}
        .section-title {{ font-size: 16px; font-weight: 700; color: #0f172a; margin-bottom: 14px; display: flex; justify-content: space-between; align-items: center; }}
        .table-wrap {{ overflow-x: auto; border: 1px solid #e2e8f0; border-radius: 8px; margin-bottom: 24px; }}
        table {{ width: 100%; border-collapse: collapse; text-align: left; font-size: 12.5px; }}
        th {{ background: #1e293b; color: #ffffff; padding: 10px 14px; font-weight: 600; text-transform: uppercase; font-size: 11px; letter-spacing: 0.03em; }}
        td {{ padding: 12px 14px; border-bottom: 1px solid #f1f5f9; vertical-align: middle; }}
        tr:nth-child(even) td {{ background: #f8fafc; }}
        tr:hover td {{ background: #f1f5f9; }}
        tfoot td {{ background: #e2e8f0; font-weight: 700; color: #0f172a; border-top: 2px solid #cbd5e1; }}
        .badge {{ display: inline-block; padding: 3px 8px; border-radius: 12px; font-size: 11px; font-weight: 600; text-align: center; }}
        .badge-ontime {{ background: #dcfce7; color: #15803d; }}
        .badge-overdue {{ background: #fee2e2; color: #b91c1c; }}
        .badge-inprogress {{ background: #dbeafe; color: #1d4ed8; }}
        .badge-excellent {{ background: #dcfce7; color: #15803d; }}
        .badge-good {{ background: #dbeafe; color: #1d4ed8; }}
        .badge-attention {{ background: #fee2e2; color: #b91c1c; }}
        .report-footer {{ padding: 16px 32px; background: #f8fafc; border-top: 1px solid #e2e8f0; font-size: 11px; color: #94a3b8; display: flex; justify-content: space-between; }}
        @media print {{
            body {{ padding: 0; background: #fff; }}
            .report-page {{ box-shadow: none; border-radius: 0; max-width: 100%; }}
            .actions-bar {{ display: none; }}
            @page {{ size: landscape; margin: 1cm; }}
        }}
    </style>
</head>
<body>
    <div class=""report-page"">
        <div class=""report-header"">
            <div>
                <h1>{companyName}</h1>
                <p>Employee Task Status, Working Time & Performance Report</p>
            </div>
            <div class=""header-meta"">
                <div class=""period"">Period: {summary.FilterLabel}</div>
                <div class=""date"">Generated: {DateTime.Now:dd MMM yyyy, hh:mm tt}</div>
            </div>
        </div>

        <div class=""report-body"">
            <div class=""actions-bar"">
                <button onclick=""window.print()"" class=""btn btn-outline"">
                    🖨️ Print / Save as PDF
                </button>
                <a href=""?format=pdf"" class=""btn btn-primary"">
                    📥 Download PDF
                </a>
            </div>

            <!-- KPI Cards -->
            <div class=""kpi-grid"">
                <div class=""kpi-card total"">
                    <div class=""kpi-label"">Total Assigned Tasks</div>
                    <div class=""kpi-value"">{summary.TotalTasks}</div>
                    <div class=""kpi-sub"">{summary.TotalCompletedTasks} completed</div>
                </div>
                <div class=""kpi-card ontime"">
                    <div class=""kpi-label"">Completed On-Time</div>
                    <div class=""kpi-value"" style=""color:#16a34a"">{summary.CompletedOnTimeTasks}</div>
                    <div class=""kpi-sub"" style=""color:#16a34a"">{summary.OnTimeCompletionRate}% on-time rate</div>
                </div>
                <div class=""kpi-card overdue"">
                    <div class=""kpi-label"">Completed Overdue</div>
                    <div class=""kpi-value"" style=""color:#dc2626"">{summary.CompletedOverdueTasks}</div>
                    <div class=""kpi-sub"" style=""color:#dc2626"">completed after deadline</div>
                </div>
                <div class=""kpi-card active"">
                    <div class=""kpi-label"">In Progress & Active</div>
                    <div class=""kpi-value"">{summary.InProgressTasks + summary.PendingTasks}</div>
                    <div class=""kpi-sub"">{summary.PendingOverdueTasks} pending overdue</div>
                </div>
                <div class=""kpi-card hours"">
                    <div class=""kpi-label"">Total Working Time</div>
                    <div class=""kpi-value"" style=""color:#6d28d9"">{summary.FormattedTotalWorkedTime}</div>
                    <div class=""kpi-sub"">Avg {summary.FormattedAverageWorkedTime} / task</div>
                </div>
                <div class=""kpi-card rate"">
                    <div class=""kpi-label"">On-Time Success Rate</div>
                    <div class=""kpi-value"" style=""color:{(summary.OnTimeCompletionRate >= 80 ? "#10b981" : summary.OnTimeCompletionRate >= 60 ? "#d97706" : "#dc2626")}"">{summary.OnTimeCompletionRate}%</div>
                    <div class=""kpi-sub"">{(summary.OnTimeCompletionRate >= 80 ? "Optimal delivery" : "Needs attention")}</div>
                </div>
            </div>

            <!-- Table -->
            <div class=""section-title"">
                <span>Employee Performance & Status Breakdown</span>
                <span style=""font-size:12px; font-weight:normal; color:#64748b;"">Total Employees: {employees.Count}</span>
            </div>

            <div class=""table-wrap"">
                <table>
                    <thead>
                        <tr>
                            <th style=""width:36px; text-align:center;"">#</th>
                            <th>Employee Name</th>
                            <th>Department</th>
                            <th style=""text-align:center;"">Assigned</th>
                            <th style=""text-align:center;"">On-Time</th>
                            <th style=""text-align:center;"">Overdue</th>
                            <th style=""text-align:center;"">In Prog</th>
                            <th style=""text-align:center;"">Overdue Pnd</th>
                            <th style=""text-align:center;"">Work Time</th>
                            <th style=""text-align:center;"">Avg / Task</th>
                            <th style=""text-align:center;"">On-Time %</th>
                            <th style=""text-align:center;"">Rating</th>
                        </tr>
                    </thead>
                    <tbody>");

            int idx = 1;
            foreach (var emp in employees)
            {
                string ratingBadge = emp.Rating == "Excellent" ? "badge-excellent" : emp.Rating == "Good" ? "badge-good" : "badge-attention";

                sb.Append($@"
                        <tr>
                            <td style=""text-align:center; color:#64748b;"">{idx++}</td>
                            <td>
                                <strong style=""color:#0f172a;"">{emp.EmployeeName}</strong>
                                <div style=""font-size:11px; color:#64748b;"">{emp.RoleName}</div>
                            </td>
                            <td>{emp.DepartmentName}</td>
                            <td style=""text-align:center; font-weight:600;"">{emp.TotalAssigned}</td>
                            <td style=""text-align:center;""><span class=""badge badge-ontime"">{emp.CompletedOnTimeCount}</span></td>
                            <td style=""text-align:center;""><span class=""badge badge-overdue"">{emp.CompletedOverdueCount}</span></td>
                            <td style=""text-align:center;""><span class=""badge badge-inprogress"">{emp.InProgressCount}</span></td>
                            <td style=""text-align:center; color:{(emp.PendingOverdueCount > 0 ? "#dc2626" : "#64748b")}; font-weight:{(emp.PendingOverdueCount > 0 ? "700" : "normal")};"">{emp.PendingOverdueCount}</td>
                            <td style=""text-align:center; font-weight:600; color:#6d28d9;"">{emp.FormattedWorkedTime}</td>
                            <td style=""text-align:center; color:#64748b;"">{emp.FormattedAverageTime}</td>
                            <td style=""text-align:center; font-weight:700; color:{(emp.OnTimeRate >= 80 ? "#16a34a" : emp.OnTimeRate >= 60 ? "#d97706" : "#dc2626")};"">{emp.OnTimeRate}%</td>
                            <td style=""text-align:center;""><span class=""badge {ratingBadge}"">{emp.Rating}</span></td>
                        </tr>");
            }

            if (employees.Count == 0)
            {
                sb.Append(@"<tr><td colspan=""12"" style=""text-align:center; padding:30px; color:#94a3b8;"">No employee data found for the selected filter period.</td></tr>");
            }

            sb.Append($@"
                    </tbody>
                    <tfoot>
                        <tr>
                            <td style=""text-align:center;"">Total</td>
                            <td>{employees.Count} Members</td>
                            <td>—</td>
                            <td style=""text-align:center;"">{summary.TotalTasks}</td>
                            <td style=""text-align:center; color:#16a34a;"">{summary.CompletedOnTimeTasks}</td>
                            <td style=""text-align:center; color:#dc2626;"">{summary.CompletedOverdueTasks}</td>
                            <td style=""text-align:center;"">{summary.InProgressTasks}</td>
                            <td style=""text-align:center; color:#dc2626;"">{summary.PendingOverdueTasks}</td>
                            <td style=""text-align:center; color:#6d28d9;"">{summary.FormattedTotalWorkedTime}</td>
                            <td style=""text-align:center;"">{summary.FormattedAverageWorkedTime}</td>
                            <td style=""text-align:center;"">{summary.OnTimeCompletionRate}%</td>
                            <td style=""text-align:center;"">—</td>
                        </tr>
                    </tfoot>
                </table>
            </div>
        </div>

        <div class=""report-footer"">
            <div>DigiTask Performance Management System • Confidential</div>
            <div>Generated by DigiTask Reporting Engine</div>
        </div>
    </div>
</body>
</html>");

            return sb.ToString();
        }
    }
}
