using Tindafy.Api.Features.Products;

namespace Tindafy.UnitTests.Features.Products;

public class ProductValidatorsTests
{
    [Fact]
    public void Create_rejects_track_expiry_without_track_stock()
    {
        var validator = new CreateProductValidator();
        var result = validator.Validate(new CreateProductRequest(
            Name: "X",
            Sku: "X-1",
            Barcode: null,
            Price: 1m,
            Cost: 1m,
            TrackStock: false,
            TrackExpiry: true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "TrackExpiry");
    }

    [Fact]
    public void Create_accepts_track_expiry_with_track_stock()
    {
        var validator = new CreateProductValidator();
        var result = validator.Validate(new CreateProductRequest(
            Name: "X",
            Sku: "X-1",
            Barcode: null,
            Price: 1m,
            Cost: 0m,
            TrackStock: true,
            TrackExpiry: true));

        Assert.True(result.IsValid);
    }
}
