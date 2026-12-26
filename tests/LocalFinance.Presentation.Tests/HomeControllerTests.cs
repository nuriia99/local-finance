using FluentAssertions;

using LocalFinance.Presentation.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

using Xunit;

namespace LocalFinance.Presentation.Tests;

public sealed class HomeControllerTests
{
    [Fact]
    public void Index_should_return_home_view()
    {
        var controller = new HomeController();

        var result = controller.Index();

        result.Should().BeOfType<ViewResult>();
    }
}
