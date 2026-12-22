using System;
using System.IO;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Core.SaveGuard;

namespace CaramelContentFramework.SaveGuard;

public sealed class SaveLedgerStore
{
    public const string Suffix = ".ccf.json";
    private const string TemporarySuffix = ".tmp";
    private const string DamagedSuffix = ".damaged";

    public string PathFor(string slotFile) => slotFile + Suffix;

    public Result<OrphanLedger> Peek(string slotFile)
    {
        var text = ReadText(PathFor(slotFile));
        if (text.IsFailure)
        {
            return Result<OrphanLedger>.Fail(text.Error!);
        }

        return text.Value is null
            ? Result<OrphanLedger>.Ok(new OrphanLedger())
            : OrphanLedger.Parse(text.Value);
    }

    public Result<OrphanLedger> Load(string slotFile)
    {
        var path = PathFor(slotFile);
        var text = ReadText(path);
        if (text.IsFailure)
        {
            return Result<OrphanLedger>.Fail(text.Error!);
        }

        if (text.Value is null)
        {
            return Result<OrphanLedger>.Ok(new OrphanLedger());
        }

        var ledger = OrphanLedger.Parse(text.Value);
        if (ledger.IsSuccess)
        {
            return ledger;
        }

        var kept = KeepDamagedCopy(path);
        return Result<OrphanLedger>.Fail(kept.IsSuccess
            ? $"{ledger.Error}; the file was kept as {kept.Value}"
            : $"{ledger.Error}; it could not be set aside: {kept.Error}");
    }

    private static Result<string?> ReadText(string path)
    {
        if (!File.Exists(path))
        {
            return Result<string?>.Ok(null);
        }

        try
        {
            return Result<string?>.Ok(File.ReadAllText(path));
        }
        catch (IOException exception)
        {
            return Result<string?>.Fail($"cannot read {path}: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<string?>.Fail($"no permission to read {path}: {exception.Message}");
        }
    }

    public Result Save(string slotFile, OrphanLedger ledger)
    {
        var path = PathFor(slotFile);
        try
        {
            if (ledger.IsEmpty)
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return Result.Ok();
            }

            var temporary = path + TemporarySuffix;
            File.WriteAllText(temporary, ledger.Serialize());
            if (File.Exists(path))
            {
                File.Replace(temporary, path, null);
            }
            else
            {
                File.Move(temporary, path);
            }

            return Result.Ok();
        }
        catch (IOException exception)
        {
            return Result.Fail($"cannot write {path}: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result.Fail($"no permission to write {path}: {exception.Message}");
        }
    }

    public Result Delete(string slotFile)
    {
        var path = PathFor(slotFile);
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            return Result.Ok();
        }
        catch (IOException exception)
        {
            return Result.Fail($"cannot delete {path}: {exception.Message}");
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result.Fail($"no permission to delete {path}: {exception.Message}");
        }
    }

    private static Result<string> KeepDamagedCopy(string path)
    {
        var target = $"{path}{DamagedSuffix}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        try
        {
            File.Move(path, target);
            return Result<string>.Ok(target);
        }
        catch (IOException exception)
        {
            return Result<string>.Fail(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Result<string>.Fail(exception.Message);
        }
    }
}
