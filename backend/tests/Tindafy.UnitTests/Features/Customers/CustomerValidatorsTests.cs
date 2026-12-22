using Tindafy.Api.Features.Customers;

namespace Tindafy.UnitTests.Features.Customers;

public class CustomerValidatorsTests
{
    [Fact]
    public void Create_rejects_empty_name()
    {
        var validator = new CreateCustomerValidator();
        var result = validator.Validate(new CreateCustomerRequest(Name: "  "));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
    }

    [Fact]
    public void Create_rejects_oversized_phone_and_notes()
    {
        var validator = new CreateCustomerValidator();
        var result = validator.Validate(new CreateCustomerRequest(
            Name: "Ana Reyes",
            Phone: new string('1', 51),
            Notes: new string('n', 2001)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Phone");
        Assert.Contains(result.Errors, e => e.PropertyName == "Notes");
    }

    [Fact]
    public void Create_accepts_valid_customer()
    {
        var validator = new CreateCustomerValidator();
        var result = validator.Validate(new CreateCustomerRequest(
            Name: "Ana Reyes",
            Phone: "+63 917 123 4567",
            Notes: "Prefers SMS"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Update_rejects_empty_name()
    {
        var validator = new UpdateCustomerValidator();
        var result = validator.Validate(new UpdateCustomerRequest(Name: ""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
    }
}
