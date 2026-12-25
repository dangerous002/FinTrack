using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class ReloadableViewModelLoadErrorTests
{
    private readonly StrongReferenceMessenger _messenger = new();

    [Fact]
    public void LoadFails_SendsLoadFailedAndKeepsPreviousData()
    {
        var shouldFail = false;
        var error = new InvalidOperationException("база недоступна");
        var viewModel = new TestViewModel(_messenger, () => shouldFail
            ? Task.FromException<Action>(error)
            : Task.FromResult<Action>(() => { }));
        viewModel.LoadCommand.Execute(null);
        viewModel.Value = 42; // «данные на экране»

        LoadFailed? received = null;
        var recipient = new object();
        _messenger.Register<object, LoadFailed>(recipient, (_, message) => received = message);

        shouldFail = true;
        viewModel.LoadCommand.Execute(null);

        Assert.Same(error, received?.Error);
        Assert.Equal(42, viewModel.Value);
    }

    [Fact]
    public void LoadSucceeds_SendsNothingAndAppliesData()
    {
        var viewModel = new TestViewModel(_messenger, null);
        var failed = false;
        var recipient = new object();
        _messenger.Register<object, LoadFailed>(recipient, (_, _) => failed = true);

        viewModel.LoadCommand.Execute(null);

        Assert.False(failed);
        Assert.Equal(7, viewModel.Value);
    }

    private sealed class TestViewModel : ReloadableViewModel
    {
        private readonly Func<Task<Action>>? _load;

        public TestViewModel(IMessenger messenger, Func<Task<Action>>? load)
        {
            _load = load;
            ReloadOn<TransactionsChanged>(messenger);
        }

        public int Value { get; set; }

        protected override Task<Action> LoadCoreAsync()
            => _load?.Invoke() ?? Task.FromResult<Action>(() => Value = 7);
    }
}