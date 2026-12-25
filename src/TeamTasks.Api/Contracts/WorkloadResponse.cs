namespace TeamTasks.Api.Contracts;

/// <param name="AverageCompletionHours">Son 30 günde tamamlanan görev yoksa null.</param>
public record WorkloadResponse(
    int UserId,
    string UserName,
    int OpenTaskCount,
    int OverdueTaskCount,
    double? AverageCompletionHours);
