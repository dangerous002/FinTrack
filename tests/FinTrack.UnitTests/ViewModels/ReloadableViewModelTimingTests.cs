using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class ReloadableViewModelTimingTests
{
    private readonly StrongReferenceMessenger _messenger = new();

    [Fact]
    public void SuccessfulLoad_SendsMeasurementWithViewModelName()
    {
        var viewModel = new TestViewModel(_messenger, fail: false);
        LoadMeasured? received = null;
        _messenger.Register<LoadMeasured>(this, (_, message) => received = message);

        viewModel.LoadCommand.Execute(null);

        Assert.Equal(nameof(TestViewModel), received?.Name);
        Assert.True(received?.Elapsed >= TimeSpan.Zero);
    }

    [Fact]
    public void FailedLoad_SendsNoMeasurement()
    {
        var viewModel = new TestViewModel(_messenger, fail: true);
        var measured = false;
        _messenger.Register<LoadMeasured>(this, (_, _) => measured = true);

        viewModel.LoadCommand.Execute(null);

        Assert.False(measured);
    }

    private sealed class TestViewModel : ReloadableViewModel
    {
        private readonly bool _fail;

        public TestViewModel(IMessenger messenger, bool fail)
        {
            _fail = fail;
            ReloadOn<TransactionsChanged>(messenger);
        }

        protected override Task<Action> LoadCoreAsync()
            => _fail
                ? Task.FromException<Action>(new InvalidOperationException("сбой"))
                : Task.FromResult<Action>(() => { });
    }
}