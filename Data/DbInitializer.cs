using Assignment.Models;
using Assignment.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.EnsureCreatedAsync();

            await SeedUser(userManager, "superadmin@dha.com", "Super Admin", "00000-0000000-0", "+923001234567", PortalType.SuperAdmin, null, null, "Admin@123", true);

            await SeedUser(userManager, "owner1@dha.com", "Mubashar Khan", "35201-1111111-1", "03001111111", PortalType.Owner, null, null, "Owner@123", false);
            await SeedUser(userManager, "owner2@dha.com", "Ali Ahmed", "35201-2222222-2", "+923002222222", PortalType.Owner, null, null, "Owner@123", false);
            await SeedUser(userManager, "owner3@dha.com", "Mohsin Khan", "35201-3333333-3", "03003333333", PortalType.Owner, null, null, "Owner@123", false);

            await SeedDealer(context, userManager, "dealer1@dha.com", "Dealer Admin One", "35201-4444444-4", "+923004444444", "Global Estates", "REG-001", false);
            await SeedDealer(context, userManager, "dealer2@dha.com", "Dealer Admin Two", "35201-5555555-5", "03005555555", "Modern Properties", "REG-002", false);
            await SeedDealer(context, userManager, "dealer3@dha.com", "Dealer Admin Three", "35201-6666666-6", "+923006666666", "Prime Realtors", "REG-003", false);
            
            await SeedBranchUsers(context, userManager);

            await context.SaveChangesAsync();
        }

        private static async Task SeedUser(UserManager<ApplicationUser> userManager, string email, string name, string cnic, string phoneNumber, PortalType portalType, int? userType, int? dealerId, string password, bool emailConfirmed)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = name,
                    CNIC = cnic,
                    PhoneNumber = phoneNumber,
                    Portal_Id = (int)portalType,
                    UserType = userType,
                    DealerId = dealerId,
                    EmailConfirmed = emailConfirmed,
                    IsActive = true
                };

                await userManager.CreateAsync(user, password);
            }
            //else
            //{
            //    user.PhoneNumber = phoneNumber;
            //    user.EmailConfirmed = emailConfirmed;
            //    await userManager.UpdateAsync(user);
            //}
        }

        private static async Task SeedDealer(ApplicationDbContext context, UserManager<ApplicationUser> userManager, string email, string adminName, string cnic, string phoneNumber, string orgName, string license, bool emailConfirmed)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = adminName,
                    CNIC = cnic,
                    PhoneNumber = phoneNumber,
                    Portal_Id = (int)PortalType.Dealer,
                    UserType = (int)UserType.Admin,
                    EmailConfirmed = emailConfirmed,
                    IsActive = true
                };
                await userManager.CreateAsync(user, "Dealer@123");
            }
            //else
            //{
            //    user.PhoneNumber = phoneNumber;
            //    user.EmailConfirmed = emailConfirmed;
            //    await userManager.UpdateAsync(user);
            //}

            if (!await context.Dealers.AnyAsync(d => d.AdminUserId == user.Id))
            {
                var dealer = new Dealer
                {
                    Name = orgName,
                    LicenseNumber = license,
                    AdminUserId = user.Id,
                    CreatedDate = DateTime.Now
                };
                context.Dealers.Add(dealer);
                await context.SaveChangesAsync();
                
                user.DealerId = dealer.Id;
                await userManager.UpdateAsync(user);
            }
        }

        private static async Task SeedBranchUsers(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            var transferBranch = await context.Branches.FirstOrDefaultAsync(b => b.Name == "Transfer Branch");
            if (transferBranch == null)
            {
                transferBranch = new Branch { Name = "Transfer Branch", Code = "TB-01", Description = "Handles property transfers" };
                context.Branches.Add(transferBranch);
                await context.SaveChangesAsync();
            }

            await SeedUser(userManager, "transfer@dha.com", "Transfer Officer", "35201-9999999-9", "03009999999", PortalType.Branch, null, null, "Branch@123", true);
            var transferUser = await userManager.FindByEmailAsync("transfer@dha.com");
            if (transferUser != null && transferUser.BranchId == null)
            {
                transferUser.BranchId = transferBranch.Id;
                await userManager.UpdateAsync(transferUser);
            }

            var planBranch = await context.Branches.FirstOrDefaultAsync(b => b.Name == "Plan Branch");
            if (planBranch == null)
            {
                planBranch = new Branch { Name = "Plan Branch", Code = "PB-01", Description = "Handles layout and plan approvals" };
                context.Branches.Add(planBranch);
                await context.SaveChangesAsync();
            }

            await SeedUser(userManager, "plan@dha.com", "Plan Officer", "35201-8888888-8", "03008888888", PortalType.Branch, null, null, "Branch@123", true);
            var planUser = await userManager.FindByEmailAsync("plan@dha.com");
            if (planUser != null && planUser.BranchId == null)
            {
                planUser.BranchId = planBranch.Id;
                await userManager.UpdateAsync(planUser);
            }
        }
    }
}
