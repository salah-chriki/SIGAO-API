using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class UserProjectAccessService : IUserProjectAccessService
    {
        private readonly IUserProjectAccessRepository _repository;

        public UserProjectAccessService(IUserProjectAccessRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<UserProjectAccessDto>> GetByUserIdAsync(string userId)
        {
            var userProjectAccesses = await _repository.GetByUserIdAsync(userId);
            return userProjectAccesses.Select(up => new UserProjectAccessDto
            {
                Id = up.Id,
                UserId = up.UserId,
                DirectionId = up.DirectionId,
                DivisionId = up.DivisionId
            });
        }

        public async Task<UserProjectAccessDto> CreateAsync(UserProjectAccess userProjectAccess)
        {
            var created = await _repository.AddAsync(userProjectAccess);
            return new UserProjectAccessDto
            {
                Id = created.Id,
                UserId = created.UserId,
                DirectionId = created.DirectionId,
                DivisionId = created.DivisionId
            };
        }

        public async Task DeleteByUserIdAsync(string userId)
        {
            await _repository.DeleteByUserIdAsync(userId);
        }

        public async Task SyncUserProjectAccessAsync(string userId, IEnumerable<UserProjectAccessDto> projectAccesses)
        {
            // Delete existing access for this user
            await _repository.DeleteByUserIdAsync(userId);

            // Add new access entries
            foreach (var access in projectAccesses)
            {
                var userProjectAccess = new UserProjectAccess
                {
                    UserId = userId,
                    DirectionId = access.DirectionId,
                    DivisionId = access.DivisionId
                };
                await _repository.AddAsync(userProjectAccess);
            }
        }
    }
}
