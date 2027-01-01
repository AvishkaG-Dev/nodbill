using Microsoft.EntityFrameworkCore;
using Nodbill.Api;
using Nodbill.Api.Authentication;
using Nodbill.Infrastructure;
using Nodbill.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Operator commands. They use the owner connection; the running API uses the restricted one.
switch (args)
{
    case ["migrate", ..]:
        await using (var db = DependencyInjection.OwnerDb(builder.Configuration)) await db.Database.MigrateAsync();
        return;
    case ["create-agency", var name, var ownerEmail, ..]:
        await using (var db = DependencyInjection.OwnerDb(builder.Configuration))
        {
            var invitation = await AgencySetup.CreateAsync(db, name, ownerEmail, DateTimeOffset.UtcNow);
            Console.WriteLine($"Send this link to {invitation.To}. It works once, for 7 days:\n{invitation.Link(builder.Configuration["App:PublicOrigin"]!)}");
        }
        return;
}

builder.AddNodbill();
builder.AddEntraAuthentication();
var app = builder.Build();
app.UseNodbill();
app.Run();
