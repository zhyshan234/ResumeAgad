using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.Tests;

public sealed class EditSessionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly DataStore _store;
    private readonly EditSession _session;

    public EditSessionTests()
    {
        _store = new DataStore(_folder);
        _session = new EditSession(_store, SampleData.Create());
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private void Rename(string name) => _session.ChangeProfile(profile => profile with { Name = name });

    private SavedData Loaded() => Assert.IsType<LoadResult.Loaded>(_store.Load()).Data;

    [Fact]
    public void A_change_is_saved_and_the_rest_stays_the_same()
    {
        Rename("Sam Sample");

        Assert.True(_session.HasUnsavedChanges);
        Assert.True(_session.TrySave());
        Assert.False(_session.HasUnsavedChanges);

        var before = SampleData.Create();
        Assert.Equivalent(before with { Profile = before.Profile with { Name = "Sam Sample" } }, Loaded(), strict: true);
    }

    [Fact]
    public void Every_change_is_announced()
    {
        var names = new List<string>();
        _session.Changed += () => names.Add(_session.Data.Profile.Name);

        Rename("S");
        Rename("Sa");

        Assert.Equal(["S", "Sa"], names);
    }

    [Fact]
    public void Nothing_is_written_until_something_changes()
    {
        Assert.True(_session.TrySave());

        Assert.False(File.Exists(_store.FilePath));
    }

    [Fact]
    public void A_failed_save_keeps_the_change_so_it_can_be_saved_later()
    {
        // A folder with the unfinished file's name makes writing it fail.
        var blocker = Directory.CreateDirectory(_store.FilePath + ".tmp");
        Rename("Sam Sample");

        Assert.False(_session.TrySave());
        Assert.True(_session.HasUnsavedChanges);
        Assert.Equal("Sam Sample", _session.Data.Profile.Name);

        blocker.Delete();
        Assert.True(_session.TrySave());
        Assert.Equal("Sam Sample", Loaded().Profile.Name);
    }

    [Fact]
    public void Links_can_be_added_changed_and_deleted()
    {
        _session.ChangeProfile(profile => profile
            .AddLink(new ProfileLink { Id = "new" })
            .ChangeLink("new", link => link with { Label = "Shop", Url = "shop.example.com" })
            .DeleteLink("l1"));
        _session.TrySave();

        Assert.Equal(
            [
                new ProfileLink { Id = "l2", Label = "Blog", Url = "notes.alexsample.example.com" },
                new ProfileLink { Id = "new", Label = "Shop", Url = "shop.example.com" },
            ],
            Loaded().Profile.Links);
    }
}
