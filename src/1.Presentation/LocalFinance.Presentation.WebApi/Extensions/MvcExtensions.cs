namespace LocalFinance.Presentation.WebApi.Extensions;

internal static class MvcExtensions
{
    public static IServiceCollection AddLocalFinanceMvc(this IServiceCollection services)
    {
        services.AddControllersWithViews();
        return services;
    }

    public static WebApplication UseLocalFinanceMvc(this WebApplication app)
    {
        app.UseStaticFiles();
        app.UseRouting();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");
        return app;
    }
}
