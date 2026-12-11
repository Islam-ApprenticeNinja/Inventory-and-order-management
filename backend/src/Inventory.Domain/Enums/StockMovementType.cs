namespace Inventory.Domain.Enums;

public enum StockMovementType
{
    StockIn = 1,
    StockOut = 2,
    Adjustment = 3,
    TransferOut = 4,
    TransferIn = 5,
    OrderDeduction = 6,
    OrderRestoration = 7
}
