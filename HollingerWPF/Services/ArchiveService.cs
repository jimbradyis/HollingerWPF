
using HollingerWPF.Models;
using Microsoft.EntityFrameworkCore;

namespace HollingerWPF.Services
{
    public class ArchiveService(Models.EthicsXpDataContext context)
    {
        // Create
        public async Task AddArchiveAsync(Archive archive)
        {
            context.Archives.Add(archive);
            await context.SaveChangesAsync();
        }

        // Read
        public async Task<List<Archive>> GetArchivesAsync()
        {
            return await context.Archives.ToListAsync();
        }

        public async Task<Archive?> GetArchiveByIdAsync(int id)
        {
            return await context.Archives.FindAsync(id);
        }

        // Update
        public async Task UpdateArchiveAsync(Archive archive)
        {
            context.Archives.Update(archive);
            await context.SaveChangesAsync();
        }

        // Delete
        public async Task DeleteArchiveAsync(int id)
        {
            var archive = await context.Archives.FindAsync(id);
            if (archive != null)
            {
                context.Archives.Remove(archive);
                await context.SaveChangesAsync();
            }
        }
    }
}