using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;

namespace MentorMenteePlatform.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationService(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(int userId)
    {
        var notifications = await _notificationRepository.GetForUserNewestFirstAsync(userId);
        return notifications
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAtUtc = n.CreatedAtUtc
            })
            .ToList();
    }

    public Task MarkAllReadAsync(int userId) =>
        _notificationRepository.MarkAllReadForUserAsync(userId);
}
