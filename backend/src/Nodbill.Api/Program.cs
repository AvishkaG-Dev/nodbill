using Microsoft.EntityFrameworkCore;
using Nodbill.Api;
using Nodbill.Api.Authentication;
using Nodbill.Api.Swagger;
using Nodbill.Infrastructure;
using Nodbill.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Operator commands. They use the owner connection; the running API uses the restricted one.
switch (args)
{
    case ["migrate", ..]:
        await using (var db = DependencyInjection.OwnerDb(builder.Configuration)) await db.Database.MigrateAsync();
        return;
    case ["create-organization" or "create-agency", var name, var ownerEmail, ..]:
        await using (var db = DependencyInjection.OwnerDb(builder.Configuration))
        {
            var invitation = await AgencySetup.CreateAsync(db, name, ownerEmail, DateTimeOffset.UtcNow);
            Console.WriteLine($"Send this link to {invitation.To}. It works once, for 7 days:\n{invitation.Link(builder.Configuration["App:PublicOrigin"]!)}");
        }
        return;
}

builder.AddNodbill();
builder.AddEntraAuthentication();
builder.AddDevelopmentSwagger();
var app = builder.Build();
// Development only: creates the database if it is missing, then updates its tables. Elsewhere, run "migrate" before the new version starts.
if (app.Environment.IsDevelopment())
    await using (var db = DependencyInjection.OwnerDb(app.Configuration)) await db.Database.MigrateAsync();
app.UseDevelopmentSwagger();
app.UseNodbill();
app.Run();
