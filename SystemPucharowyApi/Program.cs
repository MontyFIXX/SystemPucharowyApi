using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using HotChocolate.Authorization;
using System.Text;
using SystemPucharowyApi.Data;
using SystemPucharowyApi.GraphQL;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=tournament.db"));

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("Jakistestowykluczboniewiemcowpisac!@#"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "TournamentApp",
            ValidAudience = "TournamentUsers",
            IssuerSigningKey = signingKey
        };
    });

builder.Services.AddAuthorization();

builder.Services
    .AddGraphQLServer()
    .AddAuthorization()
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddProjections()
    .AddFiltering()
    .AddSorting()
    .AddHttpRequestInterceptor(async (context, executor, builder, ct) =>
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            builder.SetGlobalState("currentUser", context.User);
        }
    });

var app = builder.Build();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapGraphQL();

app.Run();