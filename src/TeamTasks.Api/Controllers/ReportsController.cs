using Microsoft.AspNetCore.Mvc;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Services;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(WorkloadReportService workloadReport) : ControllerBase
{
    /// <summary>Her kullanıcının açık ve geciken görev sayısı ile son 30 gündeki ortalama tamamlama süresi.</summary>
    [HttpGet("workload")]
    public Task<List<WorkloadResponse>> GetWorkload(CancellationToken cancellationToken) =>
        workloadReport.GetAsync(cancellationToken);
}
