using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NeoCinema.Data;
using Microsoft.EntityFrameworkCore;

namespace NeoCinema.Admin.Attributes
{
    public class RequirePermissionAttribute : ActionFilterAttribute
    {
        private readonly string _controller;
        private readonly string _action;

        public RequirePermissionAttribute(string controller, string action)
        {
            _controller = controller;
            _action = action;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var userId = context.HttpContext.Session.GetString("UserId");
            
            if (string.IsNullOrEmpty(userId))
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<NeoCinemaDBContext>();
            
            var hasPermission = await dbContext.Users
                .Where(u => u.Id == int.Parse(userId) && u.IsActive)
                .SelectMany(u => u.UserRoles)
                .SelectMany(ur => ur.Role.RolePermissions)
                .AnyAsync(rp => rp.Permission.Controller == _controller && 
                               rp.Permission.Action == _action && 
                               rp.Permission.IsActive);

            if (!hasPermission)
            {
                context.Result = new ViewResult
                {
                    ViewName = "AccessDenied",
                    StatusCode = 403
                };
                return;
            }

            await next();
        }
    }
}
