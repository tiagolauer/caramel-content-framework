using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.SaveGuard;

public sealed class OrphanLedger
{
    public const int CurrentFormat = 1;

    private const string FormatField = "format";
    private const string ContainersField = "containers";
    private const string ParkedField = "parked";
    private const string PendingField = "pending";
    private const string IdField = "id";
    private const string QuantityField = "quantity";

    private readonly SortedDictionary<string, ContainerState> containers = new(StringComparer.Ordinal);

    public bool IsEmpty => containers.Values.All(state => state.Parked.Count == 0 && state.Pending.Count == 0);

    public bool HasPending => containers.Values.Any(state => state.Pending.Count > 0);

    public int ParkedCount => containers.Values.Sum(state => state.Parked.Sum(stack => stack.Quantity));

    public IReadOnlyList<StoredStack> ParkedIn(string container) =>
        containers.TryGetValue(container, out var state) ? state.Parked : Array.Empty<StoredStack>();

    public IReadOnlyList<StoredStack> PendingIn(string container) =>
        containers.TryGetValue(container, out var state) ? state.Pending : Array.Empty<StoredStack>();

    public IReadOnlyList<StoredStack> Unresolved(string container) =>
        StoredStack.Merge(ParkedIn(container).Concat(PendingIn(container)));

    public void Replace(string container, IEnumerable<StoredStack> parked, IEnumerable<StoredStack> pending)
    {
        var state = new ContainerState(StoredStack.Merge(parked), StoredStack.Merge(pending));
        if (state.Parked.Count == 0 && state.Pending.Count == 0)
        {
            containers.Remove(container);
            return;
        }

        containers[container] = state;
    }

    public bool ConfirmPending(Func<string, bool> isSafelyStored)
    {
        var changed = false;
        foreach (var name in containers.Keys.ToArray())
        {
            var state = containers[name];
            var stillPending = state.Pending.Where(stack => !isSafelyStored(stack.ItemId)).ToArray();
            if (stillPending.Length == state.Pending.Count)
            {
                continue;
            }

            Replace(name, state.Parked, stillPending);
            changed = true;
        }

        return changed;
    }

    public string Serialize()
    {
        var containerNodes = new JsonObject();
        foreach (var pair in containers)
        {
            containerNodes.With(pair.Key, new JsonObject()
                .With(ParkedField, ToArray(pair.Value.Parked))
                .With(PendingField, ToArray(pair.Value.Pending)));
        }

        var root = new JsonObject()
            .With(FormatField, new JsonNumber(CurrentFormat, true))
            .With(ContainersField, containerNodes);
        return JsonWriter.Write(root);
    }

    public static Result<OrphanLedger> Parse(string text)
    {
        var document = JsonParser.Parse(text);
        if (document.IsFailure)
        {
            return Result<OrphanLedger>.Fail($"the save guard file is damaged: {document.Error}");
        }

        if (document.Value is not JsonObject root)
        {
            return Result<OrphanLedger>.Fail("the save guard file is damaged: it is not an object");
        }

        if (!root.TryGet(FormatField, out var format) || format is not JsonNumber number || !number.IsInteger || number.Value > CurrentFormat)
        {
            return Result<OrphanLedger>.Fail("the save guard file was written by a newer framework version");
        }

        var ledger = new OrphanLedger();
        if (!root.TryGet(ContainersField, out var containersNode))
        {
            return Result<OrphanLedger>.Ok(ledger);
        }

        if (containersNode is not JsonObject containerObject)
        {
            return Result<OrphanLedger>.Fail("the save guard file is damaged: 'containers' is not an object");
        }

        foreach (var member in containerObject.Members)
        {
            if (member.Value is not JsonObject state)
            {
                return Result<OrphanLedger>.Fail($"the save guard file is damaged: container '{member.Key}' is not an object");
            }

            var parked = ReadStacks(state, ParkedField);
            var pending = ReadStacks(state, PendingField);
            if (parked.IsFailure || pending.IsFailure)
            {
                return Result<OrphanLedger>.Fail($"the save guard file is damaged in container '{member.Key}': {parked.Error ?? pending.Error}");
            }

            ledger.Replace(member.Key, parked.Value, pending.Value);
        }

        return Result<OrphanLedger>.Ok(ledger);
    }

    private static JsonArray ToArray(IEnumerable<StoredStack> stacks)
    {
        var array = new JsonArray();
        foreach (var stack in stacks)
        {
            array.Add(new JsonObject()
                .With(IdField, new JsonString(stack.ItemId))
                .With(QuantityField, new JsonNumber(stack.Quantity, true)));
        }

        return array;
    }

    private static Result<IReadOnlyList<StoredStack>> ReadStacks(JsonObject state, string field)
    {
        if (!state.TryGet(field, out var node))
        {
            return Result<IReadOnlyList<StoredStack>>.Ok(Array.Empty<StoredStack>());
        }

        if (node is not JsonArray array)
        {
            return Result<IReadOnlyList<StoredStack>>.Fail($"'{field}' is not a list");
        }

        var stacks = new List<StoredStack>();
        foreach (var item in array.Items)
        {
            if (item is not JsonObject entry ||
                !entry.TryGet(IdField, out var id) || id is not JsonString idText ||
                !entry.TryGet(QuantityField, out var quantity) || quantity is not JsonNumber quantityNumber || !quantityNumber.IsInteger)
            {
                return Result<IReadOnlyList<StoredStack>>.Fail($"an entry of '{field}' is not {{ \"id\": text, \"quantity\": number }}");
            }

            stacks.Add(new StoredStack(idText.Value, (int)quantityNumber.Value));
        }

        return Result<IReadOnlyList<StoredStack>>.Ok(stacks);
    }

    private sealed class ContainerState
    {
        public ContainerState(IReadOnlyList<StoredStack> parked, IReadOnlyList<StoredStack> pending)
        {
            Parked = parked;
            Pending = pending;
        }

        public IReadOnlyList<StoredStack> Parked { get; }

        public IReadOnlyList<StoredStack> Pending { get; }
    }
}
