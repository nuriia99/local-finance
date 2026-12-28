using FluentAssertions;

using LocalFinance.Presentation.WebApi.Extensions;

using Microsoft.AspNetCore.Http;

using Xunit;

namespace LocalFinance.Presentation.Tests;

public sealed class SecurityHeadersTests
{
    [Fact]
    public void Apply_should_set_strict_headers()
    {
        var headers = new HeaderDictionary();

        SecurityHeaders.Apply(headers);

        headers["Content-Security-Policy"].ToString().Should().Contain("default-src 'self'");
        headers["Content-Security-Policy"].ToString().Should().Contain("frame-ancestors 'none'");
        headers["Content-Security-Policy"].ToString().Should().NotContain("unsafe-inline");
        headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        headers["X-Frame-Options"].ToString().Should().Be("DENY");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers["Cache-Control"].ToString().Should().Be("no-store");
    }
}
