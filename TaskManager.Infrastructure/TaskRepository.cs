using Microsoft.EntityFrameworkCore;
using TaskManager.Domain;

namespace TaskManager.Infrastructure;

public sealed class TaskRepository(TasksContext db) : ITaskRepository
{
    public Task InitializeAsync() => db.Database.MigrateAsync();

    public Task<List<TaskItem>> ListAsync()
    {
        return db.Tasks.AsNoTracking().OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task AddAsync(TaskItem item)
    {
        db.Tasks.Add(item);
        try
        {
            await db.SaveChangesAsync();
        }
        finally
        {
            db.Entry(item).State = EntityState.Detached;
        }
    }

    public Task SetCompletedAsync(Guid id, bool completed)
    {
        return db.Tasks.Where(t => t.Id == id)
                 .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsCompleted, completed));
    }

    public Task DeleteAsync(Guid id)
    {
        return db.Tasks.Where(t => t.Id == id)
                 .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsDeleted, true));
    }
}