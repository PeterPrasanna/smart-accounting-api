
using Accounting.Application.Interfaces;
using Accounting.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Accounting.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<ICustomerService, CustomerService>();

        services.AddScoped<IInvoiceService, InvoiceService>();

        return services;
    }
}
