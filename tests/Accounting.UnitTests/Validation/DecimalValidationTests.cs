
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Accounting.Application.DTOs.Invoices;
using Accounting.Application.DTOs.Payments;
using Xunit;

namespace Accounting.UnitTests.Validation;

public class DecimalValidationTests
{
    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void UnitPrice_ShouldBeValid_RegardlessOfCulture(
        string culture)
    {
        RunWithCulture(culture, () =>
        {
            var attribute = GetRangeAttribute(
                typeof(AddInvoiceLineRequest),
                "UnitPrice");

            Assert.True(attribute.IsValid(150.50m));
            Assert.False(attribute.IsValid(-1m));
        });
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void VatRate_ShouldBeValid_RegardlessOfCulture(
        string culture)
    {
        RunWithCulture(culture, () =>
        {
            var attribute = GetRangeAttribute(
                typeof(AddInvoiceLineRequest),
                "VatRate");

            Assert.True(attribute.IsValid(20.50m));
            Assert.False(attribute.IsValid(101m));
        });
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void PaymentAmount_ShouldBeValid_RegardlessOfCulture(
        string culture)
    {
        RunWithCulture(culture, () =>
        {
            var attribute = GetRangeAttribute(
                typeof(RegisterPaymentRequest),
                "Amount");

            Assert.True(attribute.IsValid(150.50m));
            Assert.False(attribute.IsValid(0m));
        });
    }

    private static RangeAttribute GetRangeAttribute(
        Type type,
        string parameterName)
    {
        return type.GetConstructors()
            .SelectMany(x => x.GetParameters())
            .Single(x => x.Name == parameterName)
            .GetCustomAttribute<RangeAttribute>()
            ?? throw new InvalidOperationException(
                "RangeAttribute not found.");
    }

    private static void RunWithCulture(
        string cultureName,
        Action action)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);

            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
