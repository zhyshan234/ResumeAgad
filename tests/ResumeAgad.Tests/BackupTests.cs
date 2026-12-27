using ResumeAgad.Core;
using ResumeAgad.Core.Storage;

namespace ResumeAgad.Tests;

public sealed class BackupTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ResumeAgad-{Guid.NewGuid()}");
    private readonly string _path;

    public BackupTests()
    {
        Directory.CreateDirectory(_folder);
        _path = Path.Combine(_folder, "backup.json");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private SavedData LoadedBackup() => Assert.IsType<LoadResult.Loaded>(Backup.Load(_path)).Data;

    [Fact]
    public void Everything_in_a_backup_is_restored_on_another_pc()
    {
        var data = SampleData.Create();
        Backup.Save(_path, data);

        var otherPc = new DataStore(Path.Combine(_folder, "other PC"));
        var session = new EditSession(otherPc, StartingData.Create());
        session.Restore(LoadedBackup());
        Assert.True(session.TrySave());

        Assert.Equivalent(data, Assert.IsType<LoadResult.Loaded>(otherPc.Load()).Data, strict: true);
    }

    [Fact]
    public void A_restore_can_be_undone_and_redone()
    {
        Backup.Save(_path, SampleData.Create());
        var store = new DataStore(Path.Combine(_folder, "data"));
        var before = StartingData.Create();
        var session = new EditSession(store, before);

        session.Restore(LoadedBackup());
        session.Undo();
        Assert.True(session.TrySave());

        Assert.Same(before, session.Data);
        Assert.Equivalent(before, Assert.IsType<LoadResult.Loaded>(store.Load()).Data, strict: true);

        session.Redo();
        Assert.Equivalent(SampleData.Create(), session.Data, strict: true);
    }

    [Theory]
    [InlineData("")]
    [InlineData("%PDF-1.7")]
    [InlineData("""{ "name": "some-other-app", "version": "1.0.0" }""")]
    [InlineData("""{ "Version": 1, "Name": "Some other app" }""")]
    [InlineData("""{ "Version": 2, "Profile": { "Name": "Cut o""")]
    public void A_file_that_is_not_a_backup_is_refused(string text)
    {
        File.WriteAllText(_path, text);

        Assert.Null(Backup.Load(_path));
    }

    [Fact]
    public void A_backup_from_a_newer_version_is_recognized()
    {
        File.WriteAllText(_path, $$"""{ "Version": {{SavedData.CurrentVersion + 1}}, "Profile": "in a new shape" }""");

        Assert.IsType<LoadResult.FromNewerVersion>(Backup.Load(_path));
    }

    [Fact]
    public void A_backup_that_cannot_be_put_in_place_leaves_no_unfinished_file()
    {
        // A folder with the backup's name lets the file be written, but not put in place.
        Directory.CreateDirectory(_path);

        var error = Record.Exception(() => Backup.Save(_path, SampleData.Create()));

        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public void The_suggested_file_name_has_the_date() =>
        Assert.Equal("ResumeAgad backup 2026-12-27.json", Backup.SuggestFileName(new DateTime(2026, 12, 27)));
}
