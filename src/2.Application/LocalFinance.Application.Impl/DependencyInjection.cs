using Microsoft.Extensions.DependencyInjection;

namespace LocalFinance.Application.Impl;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
