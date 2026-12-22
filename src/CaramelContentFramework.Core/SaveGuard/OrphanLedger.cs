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
    private const string DessertsField = "desserts";

    private readonly SortedDictionary<string, ContainerState> containers = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, DessertRecord> desserts = new(StringComparer.Ordinal);

    public bool IsEmpty =>
        desserts.Count == 0 &&
        containers.Values.All(state => state.Parked.Count == 0 && state.Pending.Count == 0);

    public IReadOnlyList<DessertRecord> Desserts => desserts.Values.ToArray();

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

    public bool RememberDesserts(IEnumerable<DessertRecord> installed)
    {
        var changed = false;
        foreach (var record in installed)
        {
            if (desserts.TryGetValue(record.KindId, out var known) && known.Equals(record))
            {
                continue;
            }

            desserts[record.KindId] = record;
            changed = true;
        }

        return changed;
    }

    public bool TryGetDessert(string kindId, out DessertRecord record) => desserts.TryGetValue(kindId, out record!);

    public IReadOnlyList<DessertRecord> OrphanDesserts(Func<string, bool> isInstalled) =>
        desserts.Values.Where(record => !isInstalled(record.KindId)).ToArray();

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
        if (desserts.Count == 0)
        {
            return JsonWriter.Write(root);
        }

        var dessertNodes = new JsonArray();
        foreach (var record in desserts.Values)
        {
            dessertNodes.Add(DessertRecordJson.Write(record));
        }

        return JsonWriter.Write(root.With(DessertsField, dessertNodes));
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
        var containersRead = ledger.ReadContainers(root);
        if (containersRead.IsFailure)
        {
            return Result<OrphanLedger>.Fail(containersRead.Error!);
        }

        var dessertsRead = ledger.ReadDesserts(root);
        return dessertsRead.IsFailure
            ? Result<OrphanLedger>.Fail(dessertsRead.Error!)
            : Result<OrphanLedger>.Ok(ledger);
    }

    private Result ReadContainers(JsonObject root)
    {
        if (!root.TryGet(ContainersField, out var containersNode))
        {
            return Result.Ok();
        }

        if (containersNode is not JsonObject containerObject)
        {
            return Result.Fail("the save guard file is damaged: 'containers' is not an object");
        }

        foreach (var member in containerObject.Members)
        {
            if (member.Value is not JsonObject state)
            {
                return Result.Fail($"the save guard file is damaged: container '{member.Key}' is not an object");
            }

            var parked = ReadStacks(state, ParkedField);
            var pending = ReadStacks(state, PendingField);
            if (parked.IsFailure || pending.IsFailure)
            {
                return Result.Fail($"the save guard file is damaged in container '{member.Key}': {parked.Error ?? pending.Error}");
            }

            Replace(member.Key, parked.Value, pending.Value);
        }

        return Result.Ok();
    }

    private Result ReadDesserts(JsonObject root)
    {
        if (!root.TryGet(DessertsField, out var dessertsNode))
        {
            return Result.Ok();
        }

        if (dessertsNode is not JsonArray dessertArray)
        {
            return Result.Fail("the save guard file is damaged: 'desserts' is not a list");
        }

        foreach (var node in dessertArray.Items)
        {
            var record = DessertRecordJson.Read(node);
            if (record.IsFailure)
            {
                return Result.Fail($"the save guard file is damaged in 'desserts': {record.Error}");
            }

            desserts[record.Value.KindId] = record.Value;
        }

        return Result.Ok();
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
