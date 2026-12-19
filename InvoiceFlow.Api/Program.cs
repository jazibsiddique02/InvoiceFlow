using Azure.Core;
using Azure.Identity;
using InvoiceFlow.Api.Options;
using InvoiceFlow.Api.Services;
using InvoiceFlow.Core.Entities;
using InvoiceFlow.Infrastructure;
using InvoiceFlow.Infrastructure.Messaging;
using InvoiceFlow.Infrastructure.Realtime;
using InvoiceFlow.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddOpenApi();
// Which ID card? My login on the PC, the app's Managed Identity in Azure
TokenCredential credential = builder.Environment.IsDevelopment()
    ? new VisualStudioCredential(new VisualStudioCredentialOptions
    {
        TenantId = builder.Configuration["Azure:TenantId"]
    })
    : new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);

builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("DefaultConnection")!,
    new StorageSettings(
        new Uri(builder.Configuration["Storage:BlobEndpoint"]!),
        builder.Configuration["Storage:ContainerName"]!),
     new ServiceBusSettings(                                        
        builder.Configuration["ServiceBus:FullyQualifiedNamespace"]!,
        builder.Configuration["ServiceBus:QueueName"]!),
      new SignalRSettings(                          
        new Uri(builder.Configuration["SignalR:Endpoint"]!),
        builder.Configuration["SignalR:HubName"]!),
    credential);
builder.Services.AddScoped<IInvoiceService, InvoiceService>();

// ---------- JWT ----------
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();

// Stop immediately if the secret key is missing (better than strange errors later)
if (jwt is null || string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 characters.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

// ---------- Services ----------
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();
var app = builder.Build();

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.MapOpenApi();
//    app.MapScalarApiReference();

//}
// Show the API documentation page everywhere (this is a public portfolio project)
app.MapOpenApi();
app.MapScalarApiReference();

// Visiting the home page "/" sends people to the API page
app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();

app.UseHttpsRedirection();

app.UseAuthentication();  
app.UseAuthorization();
app.UseStaticFiles();   // serve files from the wwwroot folder
app.MapControllers();

app.Run();
