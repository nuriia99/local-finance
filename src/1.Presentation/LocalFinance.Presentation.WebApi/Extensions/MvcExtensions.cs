using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Extensions;

internal static class MvcExtensions
{
    public static IServiceCollection AddLocalFinanceMvc(this IServiceCollection services)
    {
        services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        return services;
    }

    public static WebApplication UseLocalFinanceMvc(this WebApplication app)
    {
        app.UseStaticFiles();
        app.UseRouting();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Dashboard}/{action=Index}/{id?}");
        return app;
    }
}
