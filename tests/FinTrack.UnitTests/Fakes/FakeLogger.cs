using FinTrack.Application.Abstractions;

namespace FinTrack.UnitTests.Fakes;

public sealed class FakeLogger : IAppLogger
{
    public List<string> Infos { get; } = [];

    public List<(string Message, Exception? Exception)> Errors { get; } = [];

    public void Info(string message) => Infos.Add(message);

    public void Error(string message, Exception? exception = null) => Errors.Add((message, exception));
}