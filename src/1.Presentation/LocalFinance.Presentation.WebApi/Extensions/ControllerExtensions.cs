using LocalFinance.XCutting;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Extensions;

public static class ControllerExtensions
{
    public static IActionResult RedirectWithResult(
        this Controller controller,
        string actionName,
        OperationResult result,
        string successMessage)
    {
        SetResultMessage(controller, result.IsSuccess, result.IsSuccess ? successMessage : result.Error?.Message);
        return controller.RedirectToAction(actionName);
    }

    public static IActionResult RedirectWithResult<T>(
        this Controller controller,
        string actionName,
        OperationResult<T> result,
        string successMessage)
    {
        SetResultMessage(controller, result.IsSuccess, result.IsSuccess ? successMessage : result.Error?.Message);
        return controller.RedirectToAction(actionName);
    }

    private static void SetResultMessage(Controller controller, bool isSuccess, string? message)
    {
        controller.TempData[isSuccess ? "Message" : "Error"] = message ?? "Error";
    }
}
