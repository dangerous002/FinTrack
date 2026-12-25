using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface IGoalService
{
    /// <summary>Цели с прогрессом на дату <paramref name="today"/>, по возрастанию срока, затем по названию.</summary>
    Task<IReadOnlyList<GoalProgressDto>> GetProgressAsync(DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>Создаёт цель и возвращает её Id.</summary>
    Task<int> CreateAsync(CreateGoalRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(UpdateGoalRequest request, CancellationToken cancellationToken = default);

    /// <summary>У цели нет истории, поэтому её можно удалить.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}