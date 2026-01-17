
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Vchats_BE.Models;
using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;

namespace Vchats_BE.DataSeed
{

    public static class DataSeeder
    {

        private const string UserPoolId = "xxx";
        private const string AdminEmail = "xxx";
        private const string AdminUsername = "xxx";
        private const string AdminPhone = "xxx";
        private const string AdminTempPassword = "xxxx";

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<WebDbContext>();
            var cognitoClient = scope.ServiceProvider.GetRequiredService<IAmazonCognitoIdentityProvider>();

            // Migrate DB
            try
            {
                if (context.Database.GetPendingMigrations().Any())
                    await context.Database.MigrateAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Seeder] Migration skipped: {ex.Message}");
            }

 
            SeedRolesAndPermissions(context);

            await SeedAdminUser(context, cognitoClient);

            Console.WriteLine("[Seeder] Completed successfully.");
        }

        private static void SeedRolesAndPermissions(WebDbContext context)
        {
            // Roles
            var roles = new[] { "Admin", "User" };
            foreach (var name in roles)
            {
                if (!context.Roles.Any(r => r.Rolename == name))
                    context.Roles.Add(new Roles { Rolename = name });
            }
            context.SaveChanges();

            // Permissions
            var permissions = new[] { "AdminPermission", "UserPermission" };
            foreach (var perm in permissions)
            {
                if (!context.Permissions.Any(p => p.Permissionname == perm))
                    context.Permissions.Add(new Permissions { Permissionname = perm });
            }
            context.SaveChanges();

            // Gán quyền
            var adminRole = context.Roles.Include(r => r.RolePermissions).First(r => r.Rolename == "Admin");
            var allPerms = context.Permissions.ToList();
            foreach (var perm in allPerms)
            {
                if (!adminRole.RolePermissions.Any(rp => rp.PermissionId == perm.Id))
                {
                    context.Rolepermissions.Add(new Rolepermission
                    {
                        RoleId = adminRole.RoleId,
                        PermissionId = perm.Id
                    });
                }
            }
            context.SaveChanges();

            var userRole = context.Roles.Include(r => r.RolePermissions).First(r => r.Rolename == "User");
            var userPerms = context.Permissions.First(up => up.Permissionname == "UserPermission");

            if(!userRole.RolePermissions.Any(up => up.PermissionId == userPerms.Id))
            {
                context.Rolepermissions.Add(new Rolepermission
                {
                       RoleId = userRole.RoleId,
                       PermissionId = userPerms.Id,
                });
            }
            context.SaveChanges();
        }

        private static async Task SeedAdminUser(WebDbContext context, IAmazonCognitoIdentityProvider cognitoClient)
        {
            string cognitoSub = null;

            try
            {
                // Kiểm tra admin đã tồn tại trên Cognito chưa
                var listUsersResponse = await cognitoClient.ListUsersAsync(new ListUsersRequest
                {
                    UserPoolId = UserPoolId,
                    Filter = $"email = \"{AdminEmail}\""
                });

                if (listUsersResponse.Users.Count > 0)
                {
                    cognitoSub = listUsersResponse.Users[0].Attributes
                        .FirstOrDefault(a => a.Name == "sub")?.Value;
                    Console.WriteLine($"[Seeder] Admin exists in Cognito: {cognitoSub}");
                }
                else
                {
                    //Tạo user trên Cognito
                    var createResponse = await cognitoClient.AdminCreateUserAsync(new AdminCreateUserRequest
                    {
                        UserPoolId = UserPoolId,
                        Username = AdminUsername,
                        TemporaryPassword = AdminTempPassword,
                        UserAttributes = new List<AttributeType>
                {
                    new() { Name = "email", Value = AdminEmail },
                    new() { Name = "phone_number", Value = $"+{AdminPhone}" },
                    new() { Name = "email_verified", Value = "true" },
                    new() { Name = "phone_number_verified", Value = "true" }
                },
                        MessageAction = "SUPPRESS"
                    });

                    cognitoSub = createResponse.User.Attributes
                        .FirstOrDefault(a => a.Name == "sub")?.Value;

                    // Đặt mật khẩu vĩnh viễn
                    await cognitoClient.AdminSetUserPasswordAsync(new AdminSetUserPasswordRequest
                    {
                        UserPoolId = UserPoolId,
                        Username = AdminUsername,
                        Password = AdminTempPassword,
                        Permanent = true
                    });

                    Console.WriteLine($"[Seeder] Admin created in Cognito: {cognitoSub}");
                }

                // Lấy Admin Role
                var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Rolename == "Admin");
                if (adminRole == null)
                {
                    throw new Exception("[Seeder] Admin role not found! Please seed roles first.");
                }

                // Sync vào DB
                var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == AdminEmail);
                if (adminUser == null)
                {
                    // TẠO USER MỚI VỚI ROLEID
                    adminUser = new User
                    {
                        UserName = AdminUsername,
                        Email = AdminEmail,
                        Phonenumber = AdminPhone,
                        Password = null,
                        CognitoSub = cognitoSub,
                        EmailVerified = true,
                        RoleId = adminRole.RoleId 
                    };
                    context.Users.Add(adminUser);
                    await context.SaveChangesAsync();
                    Console.WriteLine($"[Seeder] Admin user created in DB with RoleId: {adminRole.RoleId}");
                }
                else
                {

                    adminUser.CognitoSub = cognitoSub;
                    adminUser.EmailVerified = true;
                    adminUser.RoleId = adminRole.RoleId;  
                    await context.SaveChangesAsync();
                    Console.WriteLine($"[Seeder] Admin user updated in DB with RoleId: {adminRole.RoleId}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Seeder] Error seeding admin: {ex.Message}");
                throw;
            }
        }
    }
}