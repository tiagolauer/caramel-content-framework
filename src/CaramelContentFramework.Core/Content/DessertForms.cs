using System;
using System.Collections.Generic;
using System.Linq;

namespace CaramelContentFramework.Core.Content;

public sealed record DessertForm(string Id, DessertEatStyle Eat, int Bites);

public static class DessertForms
{
    public static readonly IReadOnlyList<DessertForm> All = new[]
    {
        new DessertForm("butter_cookie", DessertEatStyle.Hands, 2),
        new DessertForm("banana_bread", DessertEatStyle.Hands, 3),
        new DessertForm("berry_muffin", DessertEatStyle.Hands, 3),
        new DessertForm("almond_scone", DessertEatStyle.Hands, 3),
        new DessertForm("carrot_cake", DessertEatStyle.Fork, 4),
        new DessertForm("lemon_tart", DessertEatStyle.Fork, 4),
        new DessertForm("vanilla_cupcake", DessertEatStyle.Hands, 3),
        new DessertForm("caramel_canele", DessertEatStyle.Hands, 3),
        new DessertForm("cheesecake", DessertEatStyle.Fork, 5),
        new DessertForm("mint_macaron", DessertEatStyle.Hands, 2),
        new DessertForm("chocolate_brownie", DessertEatStyle.Hands, 4),
        new DessertForm("caramel_eclair", DessertEatStyle.Hands, 3),
        new DessertForm("panna_cotta", DessertEatStyle.Fork, 5),
        new DessertForm("tiramisu_cup", DessertEatStyle.Fork, 5),
        new DessertForm("lavender_shortbread", DessertEatStyle.Hands, 2),
        new DessertForm("creek_cake", DessertEatStyle.Fork, 6)
    };

    private static readonly Dictionary<string, DessertForm> ById = All.ToDictionary(form => form.Id, StringComparer.Ordinal);

    public static IReadOnlyList<string> Ids { get; } = All.Select(form => form.Id).ToArray();

    public static bool TryGet(string id, out DessertForm form) => ById.TryGetValue(id, out form!);
}
