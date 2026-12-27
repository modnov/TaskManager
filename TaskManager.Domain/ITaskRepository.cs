namespace TaskManager.Domain;

public interface ITaskRepository
{
    Task InitializeAsync();
    Task<List<TaskItem>> ListAsync();
    Task AddAsync(TaskItem item);
    Task SetCompletedAsync(Guid id, bool completed);
    Task DeleteAsync(Guid id);
}