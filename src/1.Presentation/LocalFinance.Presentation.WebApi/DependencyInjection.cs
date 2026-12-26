using LocalFinance.Presentation.WebApi.Extensions;

namespace LocalFinance.Presentation.WebApi;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddLocalFinanceMvc();
        return services;
    }

    public static WebApplication MapPresentation(this WebApplication app)
    {
        app.UseLocalFinanceMvc();
        return app;
    }
}
