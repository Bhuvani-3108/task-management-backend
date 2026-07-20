
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class SubTaskRepository : ISubTaskRepository
    {
        private readonly ApplicationDbContext _context;

        public SubTaskRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SubTaskEntity> CreateAsync(SubTaskEntity subTask)
        {
            _context.SubTasks.Add(subTask);

            await _context.SaveChangesAsync();

            return subTask;
        }

        public async Task<SubTaskEntity?> GetByIdAsync(int id)
        {
            return await _context.SubTasks
             .Include(x => x.Activities)
                 .ThenInclude(x => x.ChangedBy)
             .Include(x => x.Activities)
                 .ThenInclude(x => x.AssignedTo)
             .FirstOrDefaultAsync(x =>
                 x.Id == id &&
                 !x.IsDeleted);
        }

        public async Task<SubTaskEntity> UpdateAsync(SubTaskEntity subTask)
        {
            _context.SubTasks.Update(subTask);

            await _context.SaveChangesAsync();

            return subTask;
        }

        public async Task<List<SubTaskEntity>> GetAllAsync()
        {
            return await _context.SubTasks
                .Include(x => x.Activities)
                    .ThenInclude(x => x.ChangedBy)
                .Where(x => !x.IsDeleted)
                .ToListAsync();
        }
    }
}