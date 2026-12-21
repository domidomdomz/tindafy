using Tindafy.Api.Features.Suppliers;

namespace Tindafy.UnitTests.Features.Suppliers;

public class SupplierValidatorsTests
{
    [Fact]
    public void Create_rejects_empty_name()
    {
        var validator = new CreateSupplierValidator();
        var result = validator.Validate(new CreateSupplierRequest(Name: "  "));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
    }

    [Fact]
    public void Create_rejects_invalid_email()
    {
        var validator = new CreateSupplierValidator();
        var result = validator.Validate(new CreateSupplierRequest(
            Name: "Acme Pharma",
            Email: "not-an-email"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Email");
    }

    [Fact]
    public void Create_accepts_valid_supplier()
    {
        var validator = new CreateSupplierValidator();
        var result = validator.Validate(new CreateSupplierRequest(
            Name: "Acme Pharma",
            Phone: "+63 917 123 4567",
            Email: "orders@acme.ph",
            Address: "123 Rizal Ave",
            Notes: "Net 30"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Update_rejects_empty_name_and_invalid_email()
    {
        var validator = new UpdateSupplierValidator();
        var result = validator.Validate(new UpdateSupplierRequest(
            Name: "",
            Email: "bad"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
        Assert.Contains(result.Errors, e => e.PropertyName == "Email");
    }
}
