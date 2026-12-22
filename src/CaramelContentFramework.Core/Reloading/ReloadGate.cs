namespace CaramelContentFramework.Core.Reloading;

public sealed class ReloadGate
{
    private FolderSnapshot applied;
    private FolderSnapshot? pending;

    public ReloadGate(FolderSnapshot initial)
    {
        applied = initial;
    }

    public FolderChange? Observe(FolderSnapshot current)
    {
        var sinceApplied = current.ChangesSince(applied);
        if (sinceApplied.IsEmpty)
        {
            pending = null;
            return null;
        }

        if (pending is null || !current.ChangesSince(pending).IsEmpty)
        {
            pending = current;
            return null;
        }

        applied = current;
        pending = null;
        return sinceApplied;
    }
}
