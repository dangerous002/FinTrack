using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Services;

public class DialogServiceExtensionsTests
{
    private readonly FakeDialogService _dialogs = new();

    [Fact]
    public async Task ConfirmDelete_BuildsStandardMessage()
    {
        await _dialogs.ConfirmDeleteAsync("счёта", "счёт", "Карта");

        Assert.Equal(["Удалить счёт «Карта»? Это действие нельзя отменить."], _dialogs.ConfirmMessages);
    }

    [Fact]
    public async Task ConfirmDelete_AppendsDetailsAfterStandardNote()
    {
        await _dialogs.ConfirmDeleteAsync("цели", "цель", "Отпуск", "Деньги останутся на месте.");

        Assert.Equal(
            ["Удалить цель «Отпуск»? Это действие нельзя отменить. Деньги останутся на месте."],
            _dialogs.ConfirmMessages);
    }

    [Fact]
    public async Task ConfirmArchive_BuildsMessageWithDetails()
    {
        await _dialogs.ConfirmArchiveAsync("позиции", "позицию", "Сбербанк", "История сделок сохранится.");

        Assert.Equal(["Архивировать позицию «Сбербанк»? История сделок сохранится."], _dialogs.ConfirmMessages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReturnsUserAnswer(bool answer)
    {
        _dialogs.ConfirmResult = answer;

        Assert.Equal(answer, await _dialogs.ConfirmDeleteAsync("счёта", "счёт", "Карта"));
        Assert.Equal(answer, await _dialogs.ConfirmArchiveAsync("счёта", "счёт", "Карта", "История сохранится."));
    }
}