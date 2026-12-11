using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public interface INetworkConfigRepository
    {
        Task<List<SchoolNetworkConfig>> GetAllAsync(bool includeInactive = true);
        Task<SchoolNetworkConfig?> GetByIdAsync(int id);
        Task AddAsync(SchoolNetworkConfig config);
        Task<RadiusNetworkSession?> GetValidRadiusSessionAsync(string tokenHash, DateTime utcNow);
        Task AddRadiusSessionAsync(RadiusNetworkSession session);
        Task<bool> SaveChangesAsync();
    }

    public class NetworkConfigRepository : INetworkConfigRepository
    {
        private readonly AppDbContext _db;

        public NetworkConfigRepository(AppDbContext db) => _db = db;

        public async Task<List<SchoolNetworkConfig>> GetAllAsync(bool includeInactive = true)
        {
            var query = _db.SchoolNetworkConfigs.AsNoTracking();
            if (!includeInactive)
                query = query.Where(x => x.IsActive);
            return await query.OrderBy(x => x.Id).ToListAsync();
        }

        public Task<SchoolNetworkConfig?> GetByIdAsync(int id)
            => _db.SchoolNetworkConfigs.FirstOrDefaultAsync(x => x.Id == id);

        public async Task AddAsync(SchoolNetworkConfig config)
            => await _db.SchoolNetworkConfigs.AddAsync(config);

        public Task<RadiusNetworkSession?> GetValidRadiusSessionAsync(string tokenHash, DateTime utcNow)
        {
            return _db.RadiusNetworkSessions
                .Include(x => x.NetworkConfig)
                .FirstOrDefaultAsync(x =>
                    x.SessionTokenHash == tokenHash &&
                    !x.IsRevoked &&
                    x.ExpiresAtUtc > utcNow &&
                    x.NetworkConfig != null &&
                    x.NetworkConfig.IsActive);
        }

        public async Task AddRadiusSessionAsync(RadiusNetworkSession session)
            => await _db.RadiusNetworkSessions.AddAsync(session);

        public async Task<bool> SaveChangesAsync()
            => await _db.SaveChangesAsync() > 0;
    }
}
