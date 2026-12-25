using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class ReloadableViewModelTests
{
    private sealed record Ping;

    private sealed class TestViewModel : ReloadableViewModel
    {
        private readonly List<TaskCompletionSource<string>> _loads = [];

        public TestViewModel(IMessenger messenger)
        {
            ReloadOn<Ping>(messenger);
            LoadCommand.Execute(null);
        }

        public IReadOnlyList<TaskCompletionSource<string>> Loads => _loads;

        public string? Value { get; private set; }

        protected override async Task<Action> LoadCoreAsync()
        {
            var source = new TaskCompletionSource<string>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            _loads.Add(source);

            var result = await source.Task;
            return () => Value = result;
        }
    }

    private static void CompleteAll(TestViewModel viewModel)
    {
        foreach (var load in viewModel.Loads)
            load.TrySetResult("done");
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Условие не выполнилось за 3 секунды.");
            await Task.Delay(10);
        }
    }

    [Fact]
    public async Task LoadCommand_AppliesLoadedData()
    {
        var viewModel = new TestViewModel(new StrongReferenceMessenger());

        viewModel.Loads[0].SetResult("data");

        await WaitUntilAsync(() => viewModel.Value == "data");
    }

    [Fact]
    public void Message_TriggersReload()
    {
        var messenger = new StrongReferenceMessenger();
        var viewModel = new TestViewModel(messenger);
        Assert.Single(viewModel.Loads);

        messenger.Send(new Ping());

        Assert.Equal(2, viewModel.Loads.Count);

        // Message_TriggersReload и LoadCommand_WhileLoading_StartsAnotherLoad:
        CompleteAll(viewModel);
    }

    [Fact]
    public void LoadCommand_WhileLoading_StartsAnotherLoad()
    {
        var viewModel = new TestViewModel(new StrongReferenceMessenger());

        viewModel.LoadCommand.Execute(null);

        Assert.Equal(2, viewModel.Loads.Count);

        // Message_TriggersReload и LoadCommand_WhileLoading_StartsAnotherLoad:
        CompleteAll(viewModel);
    }

    [Fact]
    public async Task OlderLoadFinishingLast_DoesNotOverwriteNewerData()
    {
        var viewModel = new TestViewModel(new StrongReferenceMessenger());
        viewModel.LoadCommand.Execute(null);

        viewModel.Loads[1].SetResult("new");
        await WaitUntilAsync(() => viewModel.Value == "new");

        viewModel.Loads[0].SetResult("old");
        await Task.Delay(100);

        Assert.Equal("new", viewModel.Value);
    }

    [Fact]
    public async Task OlderLoadFinishingFirst_IsDiscarded()
    {
        var viewModel = new TestViewModel(new StrongReferenceMessenger());
        viewModel.LoadCommand.Execute(null);

        viewModel.Loads[0].SetResult("old");
        await Task.Delay(100);
        Assert.Null(viewModel.Value);

        viewModel.Loads[1].SetResult("new");
        await WaitUntilAsync(() => viewModel.Value == "new");
    }
}