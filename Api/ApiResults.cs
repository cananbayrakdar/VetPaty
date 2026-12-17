using Microsoft.AspNetCore.Mvc;
using VetPaty.Common;

namespace VetPaty.Api;

// Servis hatası → HTTP durum kodu + ProblemDetails. API controller'larının ortak eşlemesi.
public static class ApiResults
{
    public static ObjectResult ToProblem(this ControllerBase controller, ServiceResult result) =>
        controller.Problem(detail: result.ErrorMessage, statusCode: result.ErrorType switch
        {
            ServiceErrorType.NotFound => StatusCodes.Status404NotFound,
            ServiceErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        });
}
