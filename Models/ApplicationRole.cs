using Microsoft.AspNetCore.Identity;

namespace Assignment.Models
{
    public class ApplicationRole : IdentityRole
    {
        public int MyProperty { get; set; }
    }
}
