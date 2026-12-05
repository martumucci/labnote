namespace Labnote.Tasks.Domain.Enums;

// Values start at 1 so an unset value (0) fails validation instead of passing as Pending.
public enum ResearchTaskStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3
}
