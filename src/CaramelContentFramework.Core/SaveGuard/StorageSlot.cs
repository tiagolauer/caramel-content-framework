using System.Globalization;

namespace CaramelContentFramework.Core.SaveGuard;

public sealed record StorageSlot(int Slot, string ItemId, int Quantity)
{
    private const char Separator = '|';
    private const int SlotField = 0;
    private const int IdField = 1;
    private const int QuantityField = 2;
    private const int FieldCount = 3;

    public StoredStack AsStack() => new(ItemId, Quantity);

    public static StorageSlot? TryParse(string? entry)
    {
        if (string.IsNullOrEmpty(entry))
        {
            return null;
        }

        var fields = entry!.Split(Separator);
        if (fields.Length < FieldCount ||
            string.IsNullOrEmpty(fields[IdField]) ||
            !int.TryParse(fields[SlotField], NumberStyles.Integer, CultureInfo.InvariantCulture, out var slot) || slot < 0 ||
            !int.TryParse(fields[QuantityField], NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity) || quantity <= 0)
        {
            return null;
        }

        return new StorageSlot(slot, fields[IdField], quantity);
    }
}
