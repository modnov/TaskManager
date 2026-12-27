namespace TaskManager.Domain;

public sealed class TaskItem
{
    public const int TitleLimit = 100;

    public TaskItem(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Введите название задачи.");
        Title = title.Trim();
        if (Title.Length > TitleLimit)
            throw new ArgumentException("Название должно содержать не более 100 символов.");
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; }
    public bool IsCompleted { get; private set; }
    public DateTime CreatedAt { get; } = DateTime.UtcNow;
    public DateTime LocalCreatedAt => CreatedAt.ToLocalTime();
    public bool IsDeleted { get; private set; }
}