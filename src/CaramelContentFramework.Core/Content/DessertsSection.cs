using System.Collections.Generic;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Packs;

namespace CaramelContentFramework.Core.Content;

public sealed class DessertsSection : IContentSection
{
    public const string SectionName = "desserts";

    public string Name => SectionName;

    public void Read(IReadOnlyList<ObjectReader> entries, SectionContext context)
    {
        foreach (var entry in entries)
        {
            var dessert = ReadDessert(entry, context);
            if (dessert is not null)
            {
                context.Content.AddDessert(dessert);
            }
        }
    }

    private static DessertDefinition? ReadDessert(ObjectReader entry, SectionContext context)
    {
        var localId = entry.RequiredString("id", PackRules.LocalIdPattern, PackRules.LocalIdHint);
        var name = entry.RequiredString("name");
        var formId = entry.RequiredString("form");
        var iconPath = entry.RequiredString("icon");
        var level = entry.OptionalInt("level", DessertLimits.DefaultLevel, DessertLimits.MinLevel, DessertLimits.MaxLevel);
        var price = entry.RequiredInt("price", DessertLimits.MinPrice, DessertLimits.MaxPrice);
        var energy = entry.RequiredInt("energy", DessertLimits.MinEnergy, DessertLimits.MaxEnergy);
        var perk = ReadPerk(entry.OptionalObject("perk"));
        entry.ReportUnknownFields();

        ValidateName(entry, name);
        ValidateForm(entry, formId);
        var icon = iconPath is null ? null : context.ResolveAsset(entry, "icon", iconPath);

        if (entry.Failed || localId is null || name is null || formId is null || icon is null || price is null || energy is null || perk.Failed)
        {
            return null;
        }

        var id = new ContentId(context.Manifest.Id, localId);
        if (!context.TryClaim(id))
        {
            context.Diagnostics.Error(
                DiagnosticCodes.DuplicateContentId,
                $"the id \"{localId}\" is used more than once in this pack",
                entry.Location);
            return null;
        }

        var dessert = new DessertDefinition(id, name, formId, icon, level, price.Value, energy.Value, perk.Value);
        if (!context.TryClaimKindId(dessert.KindId))
        {
            context.Diagnostics.Error(
                DiagnosticCodes.KindIdCollision,
                $"the dessert \"{localId}\" gets the same save id as a dessert of another pack ({dessert.KindId}); rename one of them",
                entry.Location);
            return null;
        }

        return dessert;
    }

    private static (DessertPerkComponent? Value, bool Failed) ReadPerk(ObjectReader? reader)
    {
        if (reader is null)
        {
            return (null, false);
        }

        var kind = reader.RequiredEnum<DessertPerkKind>("kind");
        var percent = reader.RequiredInt("percent", DessertLimits.MinPerkPercent, DessertLimits.MaxPerkPercent);
        reader.ReportUnknownFields();

        return reader.Failed || kind is null || percent is null
            ? (null, true)
            : (new DessertPerkComponent(kind.Value, percent.Value), false);
    }

    private static void ValidateName(ObjectReader entry, string? name)
    {
        if (name is not null && name.Length > DessertLimits.MaxNameLength)
        {
            entry.ReportInvalid("name", $"'name' is longer than {DessertLimits.MaxNameLength} characters");
        }
    }

    private static void ValidateForm(ObjectReader entry, string? formId)
    {
        if (formId is null || DessertForms.TryGet(formId, out _))
        {
            return;
        }

        var suggestion = TextDistance.ClosestMatch(formId, DessertForms.Ids);
        var hint = suggestion is null ? string.Empty : $"; did you mean '{suggestion}'?";
        entry.ReportInvalid(
            "form",
            $"'form' must be one of the game's regular desserts ({string.Join(", ", DessertForms.Ids)}); found \"{formId}\"{hint}");
    }
}
