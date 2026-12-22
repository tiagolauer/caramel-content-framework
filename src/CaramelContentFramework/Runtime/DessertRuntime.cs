using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.SaveGuard;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.SaveGuard;
using UnityEngine;

namespace CaramelContentFramework.Runtime;

public sealed class DessertRuntime
{
    private const int NoPerkPercent = 0;

    private readonly Dictionary<string, DessertDefinition> installed;
    private readonly IReadOnlyList<DessertRecord> installedRecords;
    private readonly SpriteLibrary sprites;
    private readonly InventoryGuard ledgers;
    private readonly IFrameworkLog log;
    private readonly Dictionary<DessertKind[], DessertKind[]> extended = new();
    private readonly Dictionary<string, DessertRecord> rebuilt = new(StringComparer.Ordinal);
    private readonly HashSet<string> reported = new(StringComparer.Ordinal);

    public DessertRuntime(IReadOnlyList<DessertDefinition> definitions, SpriteLibrary sprites, InventoryGuard ledgers, IFrameworkLog log)
    {
        installed = definitions.ToDictionary(definition => definition.KindId, StringComparer.Ordinal);
        installedRecords = definitions.Select(DessertRecord.From).ToArray();
        this.sprites = sprites;
        this.ledgers = ledgers;
        this.log = log;
    }

    public static bool IsFrameworkKind(string? kindId) =>
        kindId is not null && kindId.StartsWith(DessertKindId.Prefix, StringComparison.Ordinal);

    public DessertKind[] Extend(DessertKind[] gameKinds)
    {
        if (installedRecords.Count == 0)
        {
            return gameKinds;
        }

        if (extended.TryGetValue(gameKinds, out var known))
        {
            return known;
        }

        var added = new List<DessertKind>();
        foreach (var record in installedRecords)
        {
            if (TryFindRegular(gameKinds, record.FormId, out var form))
            {
                added.Add(KindFor(record, form));
                continue;
            }

            ReportMissingForm(record);
        }

        var all = gameKinds.Concat(added).ToArray();
        extended[gameKinds] = all;
        return all;
    }

    public bool TryResolveOrphan(string? kindId, out DessertKind kind)
    {
        kind = default;
        if (!IsFrameworkKind(kindId) || !TryFindRecord(kindId!, out var record))
        {
            return false;
        }

        kind = KindFor(record, FormOrFirst(record.FormId));
        return true;
    }

    public bool TryFormOf(string kindId, out DessertKind form)
    {
        form = default;
        var formId = installed.TryGetValue(kindId, out var definition)
            ? definition.FormId
            : TryFindRecord(kindId, out var record) ? record.FormId : null;
        if (formId is null)
        {
            return false;
        }

        form = FormOrFirst(formId);
        return true;
    }

    public Sprite? IconOf(string kindId) =>
        installed.TryGetValue(kindId, out var definition) ? sprites.Get(definition.IconPath) : null;

    public void RememberInstalled()
    {
        if (installedRecords.Count == 0)
        {
            return;
        }

        ledgers.ChangeSlotLedger(ledger => ledger.RememberDesserts(installedRecords));
    }

    public void AnnounceOrphans()
    {
        var ledger = ledgers.SlotLedger();
        if (ledger is null)
        {
            return;
        }

        foreach (var record in ledger.OrphanDesserts(installed.ContainsKey))
        {
            log.Warning($"Save guard keeps the dessert \"{record.Name}\" usable: its pack {record.PackId} is not installed. Pieces you already have can be served, eaten and sold; new ones need the pack.");
        }
    }

    private bool TryFindRecord(string kindId, out DessertRecord record)
    {
        if (installed.TryGetValue(kindId, out var definition))
        {
            record = DessertRecord.From(definition);
            return true;
        }

        var ledger = ledgers.SlotLedger();
        if (ledger is not null && ledger.TryGetDessert(kindId, out record))
        {
            return true;
        }

        if (rebuilt.TryGetValue(kindId, out record!))
        {
            return true;
        }

        if (!DessertRecord.TryRebuild(kindId, out record))
        {
            return false;
        }

        rebuilt[kindId] = record;
        log.Warning($"Save guard has no record of the dessert {kindId} in this save, so its pieces stay usable as \"{record.Name}\", a plain dessert. Install its pack to get the real one back.");
        return true;
    }

    private static DessertKind FormOrFirst(string formId)
    {
        var index = DessertCatalog.IndexOf(formId);
        return DessertCatalog.Get(index >= 0 && index < DessertCatalog.BaseCount ? index : 0);
    }

    private static bool TryFindRegular(DessertKind[] gameKinds, string formId, out DessertKind form)
    {
        var regularCount = Math.Min(DessertCatalog.BaseCount, gameKinds.Length);
        for (var index = 0; index < regularCount; index++)
        {
            if (string.Equals(gameKinds[index].Id, formId, StringComparison.Ordinal))
            {
                form = gameKinds[index];
                return true;
            }
        }

        form = default;
        return false;
    }

    private static DessertKind KindFor(DessertRecord record, DessertKind form) =>
        new(
            record.KindId,
            record.Name,
            record.Level,
            record.Price,
            record.Energy,
            GameMappings.ToGame(record.Perk),
            record.Perk?.Percent ?? NoPerkPercent,
            form.Eat,
            form.Bites);

    private void ReportMissingForm(DessertRecord record)
    {
        if (!reported.Add(record.KindId))
        {
            return;
        }

        log.Error($"The dessert \"{record.Name}\" of {record.PackId} is not offered: its form \"{record.FormId}\" is not one of this game version's regular desserts. Pieces you already have stay usable.");
    }
}
