using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Contracts;

public record StatusChangeResponse(
    TaskItemStatus FromStatus,
    TaskItemStatus ToStatus,
    int ChangedById,
    string ChangedByName,
    DateTime ChangedAt);
