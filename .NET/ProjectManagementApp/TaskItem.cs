using ProjectManagementApp.Application.Domain.Exceptions;

namespace ProjectManagementApp.Application.Domain;

public class TaskItem
{
    public int Id { get; internal set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string? Assignee { get; private set; }
    public Priority Priority { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public TaskItemStatus Status { get; private set; } = TaskItemStatus.Todo;

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    TaskItem()
    {
    }

    public TaskItem(string title, string? description, Priority priority, string? assignee,
                    DateOnly? dueDate, DateTimeOffset createdAt, TimeZoneInfo timeZone)
    {
        CreatedAt = createdAt.ToUniversalTime();
        SetDetails(title, description, priority, assignee, dueDate, timeZone);
    }

    public void UpdateDetails(string title, string? description, Priority priority, string? assignee,
                              DateOnly? dueDate, TimeZoneInfo timeZone)
    {
        if (Status == TaskItemStatus.Done)
            throw DomainErrors.Tasks.CannotEditCompleted();

        SetDetails(title, description, priority, assignee, dueDate, timeZone);
    }

    public void EnsureCanBeDeleted()
    {
        if (Status == TaskItemStatus.InProgress)
            throw DomainErrors.Tasks.CannotDeleteInProgress();
    }

    public void Start(DateTimeOffset now)
    {
        if (Status == TaskItemStatus.InProgress)
            throw DomainErrors.Tasks.AlreadyInProgress();
        if (Status == TaskItemStatus.Done)
            throw DomainErrors.Tasks.CannotStartCompleted();

        Status = TaskItemStatus.InProgress;
        StartedAt = now.ToUniversalTime();
    }

    public void Complete(DateTimeOffset now)
    {
        if (Status == TaskItemStatus.Done)
            throw DomainErrors.Tasks.AlreadyCompleted();

        Status = TaskItemStatus.Done;
        CompletedAt = now.ToUniversalTime();
        StartedAt ??= CompletedAt;
    }

    public void Reopen()
    {
        if (Status != TaskItemStatus.Done)
            throw DomainErrors.Tasks.CannotReopenNotCompleted();

        Status = TaskItemStatus.Todo;
        StartedAt = null;
        CompletedAt = null;
    }

    void SetDetails(string title, string? description, Priority priority, string? assignee,
                    DateOnly? dueDate, TimeZoneInfo timeZone)
    {
        DateOnly createdOn = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(CreatedAt, timeZone).DateTime);
        if (dueDate is { } due && due < createdOn)
            throw DomainErrors.Tasks.DueDateBeforeCreation();

        Title = title.Trim();
        Description = description?.Trim() ?? "";
        Priority = priority;
        Assignee = string.IsNullOrWhiteSpace(assignee) ? null : assignee.Trim();
        DueDate = dueDate;
    }
}
