using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace proiect_dotnet.Filters
{
    // Safety net for the whole site: a visitor who is NOT logged in can only READ pages (GET).
    // Any action that sends data (POST, PUT, DELETE...) requires a login, even if somebody forgets
    // to write [Authorize] on a new action. Login, Register and the Google login stay open
    // because they are marked [AllowAnonymous].
    public class RequireLoginForActionsFilter : IAsyncAuthorizationFilter
    {
        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var request = context.HttpContext.Request;

            if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) ||
                HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method))
                return Task.CompletedTask;

            if (context.HttpContext.User.Identity?.IsAuthenticated == true)
                return Task.CompletedTask;

            if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                return Task.CompletedTask;

            context.Result = new ChallengeResult();   // sends the visitor to the login page
            return Task.CompletedTask;
        }
    }
}
