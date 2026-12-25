using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.TestData;

namespace FinTrack.UnitTests.ViewModels;

public class EditViewModelBaseTests
{
    [Fact]
    public async Task SaveCommand_InvalidFields_DoesNotSaveAndDoesNotClose()
    {
        var viewModel = new TestEditViewModel();
        var closed = new List<bool>();
        viewModel.CloseRequested += (_, saved) => closed.Add(saved);

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasErrors);
        Assert.Equal(0, viewModel.SaveCalls);
        Assert.Empty(closed);
    }

    [Fact]
    public async Task SaveCommand_ValidFields_SavesAndClosesWithTrue()
    {
        var viewModel = new TestEditViewModel { Name = "Карта" };
        var closed = new List<bool>();
        viewModel.CloseRequested += (_, saved) => closed.Add(saved);

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(1, viewModel.SaveCalls);
        Assert.Equal([true], closed);
    }

    [Fact]
    public async Task SaveCommand_BusinessRuleViolation_ShowsMessageAndStaysOpen()
    {
        var viewModel = new TestEditViewModel
        {
            Name = "Карта",
            ExceptionOnSave = new BusinessRuleException("Счёт с таким названием уже есть.")
        };
        var closed = new List<bool>();
        viewModel.CloseRequested += (_, saved) => closed.Add(saved);

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Счёт с таким названием уже есть.", viewModel.ErrorMessage);
        Assert.Empty(closed);
    }

    [Fact]
    public void CancelCommand_ClosesWithFalse()
    {
        var viewModel = new TestEditViewModel();
        var closed = new List<bool>();
        viewModel.CloseRequested += (_, saved) => closed.Add(saved);

        viewModel.CancelCommand.Execute(null);

        Assert.Equal([false], closed);
    }
}