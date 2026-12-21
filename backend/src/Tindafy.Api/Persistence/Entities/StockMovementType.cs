namespace Tindafy.Api.Persistence.Entities;

public enum StockMovementType
{
    PoReceive = 0,
    Adjust = 1,
    TransferOut = 2,
    TransferIn = 3,
    Sale = 4,
    SaleVoid = 5,
}
