using DigiTask.Application.DTOs;

namespace DigiTask.Application.Interfaces
{
    public interface IReportPdfService
    {
        byte[] GenerateTaskReportPdf(TaskReportDto report, string companyName = "DigiCHERRY Private Limited");
        byte[] GenerateAllEmployeesSummaryPdf(TaskReportDto report, string companyName = "DigiCHERRY Private Limited");
        string GenerateTaskReportHtml(TaskReportDto report, string companyName = "DigiCHERRY Private Limited");
    }
}
