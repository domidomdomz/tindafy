namespace Tindafy.Api.Domain.Pos;

public sealed record LotQuantity(Guid LotId, DateOnly ExpiryDate, decimal Quantity);

public sealed record LotAllocation(Guid LotId, decimal Quantity);
