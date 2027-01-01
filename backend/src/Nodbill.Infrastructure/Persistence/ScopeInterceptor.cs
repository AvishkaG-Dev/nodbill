using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Nodbill.Application.Authorization;

namespace Nodbill.Infrastructure.Persistence;

/// <summary>
/// Tells PostgreSQL who is asking each time a connection opens. With no values set, the policies return no rows.
/// Change the organization before opening a transaction: an open connection keeps the values it started with.
/// </summary>
public sealed class ScopeInterceptor(UserContext user) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = Create(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken ct = default)
    {
        await using var command = Create(connection);
        await command.ExecuteNonQueryAsync(ct);
    }

    private DbCommand Create(DbConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = "SELECT set_config('app.user_id', @u, false), set_config('app.org_id', @o, false), set_config('app.email', @e, false)";
        Add(command, "u", user.CurrentUserId?.ToString());
        Add(command, "o", user.FilterOrganizationId?.ToString());
        Add(command, "e", user.SignInEmail);
        return command;
    }

    private static void Add(DbCommand command, string name, string? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? "";
        command.Parameters.Add(parameter);
    }
}
