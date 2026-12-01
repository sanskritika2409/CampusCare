namespace CampusCare.DTOs;

// every error from the API looks like this
public record ApiError(int Status, string Message, string TraceId, Dictionary<string, string[]>? Errors = null);

public record CategoryDto(int Id, string Name);

public record CountItem(string Label, int Count);
public record AvgItem(string Label, double Hours, int Resolved);
public record StaffLoad(string Name, int TotalAssigned, int Active);
public record TrendPoint(string Label, int Count);

public record ReportSummary(
    int Total,
    int Open,
    int Overdue,
    double AvgResolutionHours,
    List<CountItem> ByStatus,
    List<CountItem> ByCategory,
    List<CountItem> ByPriority,
    List<AvgItem> ResolutionByCategory,
    List<StaffLoad> StaffWorkload,
    List<TrendPoint> Trend);
