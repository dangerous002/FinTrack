namespace FinTrack.Application.Abstractions;

/// <summary>Создаёт новый <see cref="IUnitOfWork"/> на каждую операцию, чтобы данные на экранах не устаревали.</summary>
public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}