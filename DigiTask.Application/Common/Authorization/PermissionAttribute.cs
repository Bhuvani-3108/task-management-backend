using Microsoft.AspNetCore.Authorization;

namespace DigiTask.Application.Common.Authorization
{
    public class PermissionAttribute : AuthorizeAttribute
    {
        public PermissionAttribute(string permission)
        {
            Policy = permission;
        }
    }
}