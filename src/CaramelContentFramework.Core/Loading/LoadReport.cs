using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Localization;

namespace CaramelContentFramework.Core.Loading;

public sealed class LoadReport
{
    public LoadReport(
        IReadOnlyList<LoadedPack> packs,
        IReadOnlyList<RejectedPack> rejected,
        DiagnosticBag diagnostics,
        LocalizationCatalog localization)
    {
        Packs = packs;
        Rejected = rejected;
        Diagnostics = diagnostics;
        Localization = localization;
    }

    public IReadOnlyList<LoadedPack> Packs { get; }

    public IReadOnlyList<RejectedPack> Rejected { get; }

    public DiagnosticBag Diagnostics { get; }

    public LocalizationCatalog Localization { get; }

    public IReadOnlyList<ItemDefinition> Items => Packs.SelectMany(pack => pack.Content.Items).ToArray();

    public IReadOnlyList<DessertDefinition> Desserts => Packs.SelectMany(pack => pack.Content.Desserts).ToArray();
}
