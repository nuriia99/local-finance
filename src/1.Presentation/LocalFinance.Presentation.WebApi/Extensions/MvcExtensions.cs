using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Extensions;

internal static class MvcExtensions
{
    public static IServiceCollection AddLocalFinanceMvc(this IServiceCollection services)
    {
        services.AddAntiforgery(options =>
        {
            options.Cookie.Name = ".LocalFinance.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
        services.AddControllersWithViews(options =>
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        return services;
    }

    public static WebApplication UseLocalFinanceMvc(this WebApplication app)
    {
        app.UseLocalFinanceSecurityHeaders();
        app.UseStaticFiles();
        app.UseRouting();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Dashboard}/{action=Index}/{id?}");
        return app;
    }
}
