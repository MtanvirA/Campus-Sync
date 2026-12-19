using Microsoft.AspNetCore.Identity;

namespace CampusSync.Web.Models.Entities;

public class ApplicationRole : IdentityRole<int>
{
    public ApplicationRole() : base()
    {
    }

    public ApplicationRole(string roleName) : base(roleName)
    {
    }
}
