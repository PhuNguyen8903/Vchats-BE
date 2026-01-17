using Amazon.CognitoIdentityProvider;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.S3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Vchats_BE.HUB;
using Vchats_BE.IService;
using Vchats_BE.Mapping;
using Vchats_BE.Models;
using Vchats_BE.Service;

var builder = WebApplication.CreateBuilder(args);

IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

builder.Services.AddDbContext<WebDbContext>(options =>
    options.UseNpgsql(configuration.GetConnectionString("ConnectDbString")));

builder.Services.AddAutoMapper(typeof(Program));
builder.Services.AddSingleton<DefaultAvatar>();
builder.Services.AddScoped<Iuserservice, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IAuthorizationService, AuthorizationService>();
builder.Services.AddScoped<IAddfriendRequest, FriendService>();
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IPostService, PostService>(); // Cần IMapper
builder.Services.AddAWSService<IAmazonS3>();
builder.Services.AddAWSService<IAmazonDynamoDB>();
builder.Services.AddScoped<IDynamoDBContext, DynamoDBContext>();
builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());
builder.Services.AddAWSService<IAmazonCognitoIdentityProvider>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, UserIdProvider>();
builder.Services.AddSingleton<DefaultAvatar>();
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = "https://cognito-idp.ap-southeast-1.amazonaws.com/ap-southeast-1_7PIRi9sG3";
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "https://cognito-idp.ap-southeast-1.amazonaws.com/ap-southeast-1_7PIRi9sG3",
            ValidateAudience = false,

            NameClaimType = "sub",
            RoleClaimType = ClaimTypes.Role,

            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(5)
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"[JWT ERROR] {context.Exception.Message}");
                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                var sub = context.Principal.FindFirst("sub")?.Value;
                if (string.IsNullOrEmpty(sub)) return;

                var db = context.HttpContext.RequestServices.GetRequiredService<WebDbContext>();

                var user = await db.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.CognitoSub == sub);

                if (user?.Role != null)
                {
                    var identity = context.Principal.Identity as ClaimsIdentity;
                    identity.AddClaim(new Claim(ClaimTypes.Role, user.Role.Rolename));
                    identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
                    identity?.AddClaim(new Claim("userId", user.Id.ToString()));
                    Console.WriteLine($"[JWT] User: {user.UserName}, Role: {user.Role.Rolename}, ID: {user.Id}");
                }
            },

            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/ChatHub"))
                    context.Token = token;

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await Vchats_BE.DataSeed.DataSeeder.SeedAsync(services);
        Console.WriteLine("[Seeder] Database seeded successfully.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[DataSeeder] Error: {ex.Message}\n{ex.StackTrace}");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/ChatHub");
app.Run();