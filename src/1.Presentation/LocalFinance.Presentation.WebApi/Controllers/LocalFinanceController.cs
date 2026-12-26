using LocalFinance.XCutting;

using Microsoft.AspNetCore.Mvc;

namespace LocalFinance.Presentation.WebApi.Controllers;

public abstract class LocalFinanceController : Controller
{
    protected IActionResult RedirectWithResult(string actionName, OperationResult result, string successMessage)
    {
        SetResultMessage(result.IsSuccess, result.IsSuccess ? successMessage : result.Error?.Message ?? "Error");
        return RedirectToAction(actionName);
    }

    protected IActionResult RedirectWithResult<T>(string actionName, OperationResult<T> result, string successMessage)
    {
        SetResultMessage(result.IsSuccess, result.IsSuccess ? successMessage : result.Error?.Message ?? "Error");
        return RedirectToAction(actionName);
    }

    private void SetResultMessage(bool isSuccess, string message)
    {
        TempData[isSuccess ? "Message" : "Error"] = message;
    }
}
