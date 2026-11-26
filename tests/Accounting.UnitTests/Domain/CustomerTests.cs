
using Accounting.Domain.Entities;
using Accounting.Domain.Exceptions;
using Xunit;

namespace Accounting.UnitTests.Domain;

public class CustomerTests
{
    [Fact]
    public void CreateCustomer_WithValidData_ShouldSucceed()
    {
        var customer = new Customer(
            "Example Company",
            "contact@example.com",
            "12345678901234");

        Assert.NotEqual(Guid.Empty, customer.Id);
        Assert.Equal("Example Company", customer.Name);
        Assert.Equal("contact@example.com", customer.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateCustomer_WithInvalidName_ShouldThrow(string name)
    {
        Assert.Throws<DomainException>(() =>
            new Customer(name, "contact@example.com"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    public void CreateCustomer_WithInvalidEmail_ShouldThrow(string email)
    {
        Assert.Throws<DomainException>(() =>
            new Customer("Example Company", email));
    }

    [Fact]
    public void CreateCustomer_WithInvalidSiret_ShouldThrow()
    {
        Assert.Throws<DomainException>(() =>
            new Customer(
                "Example Company",
                "contact@example.com",
                "12345"));
    }

    [Fact]
    public void UpdateCustomer_WithValidData_ShouldUpdateProperties()
    {
        var customer = new Customer(
            "Old Company",
            "old@example.com");

        customer.Update(
            "New Company",
            "new@example.com",
            null);

        Assert.Equal("New Company", customer.Name);
        Assert.Equal("new@example.com", customer.Email);
    }
}
