using MentorMenteePlatform.Domain.Entities;

namespace MentorMenteePlatform.Application.Interfaces;

public interface INotificationRepository
{
    Task AddAsync(Notification notification, bool saveChanges = true);

    Task<IReadOnlyList<Notification>> GetForUserNewestFirstAsync(int userId);

    Task MarkAllReadForUserAsync(int userId);
}
