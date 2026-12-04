using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MedicalRecords.Api.Middleware;

[AttributeUsage(AttributeTargets.Class)]
public sealed class DoctorApprovalDeniedAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        if (context.Exception is not UnauthorizedAccessException exception)
            return;

        context.Result = new ObjectResult(new { message = exception.Message })
        {
            StatusCode = StatusCodes.Status403Forbidden
        };
        context.ExceptionHandled = true;
    }
}
