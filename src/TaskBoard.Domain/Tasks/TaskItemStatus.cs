namespace TaskBoard.Domain.Tasks;

/// <summary>The board column of a task (ADR-0001). Any status can change to any other.</summary>
public enum TaskItemStatus
{
    ToDo,
    InProgress,
    Done,
}
