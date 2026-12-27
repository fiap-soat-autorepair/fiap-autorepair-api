using Fiap.Workshop.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Fiap.Workshop.IntegrationTests.Schema;

[Collection("Integration")]
public sealed class AuthReaderPermissionsTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string AuthUser = "autorepair_auth";

    public async Task InitializeAsync() =>
        await ExecuteAsync($"IF DATABASE_PRINCIPAL_ID('{AuthUser}') IS NULL CREATE USER [{AuthUser}] WITHOUT LOGIN;");

    public async Task DisposeAsync() =>
        await ExecuteAsync($"IF DATABASE_PRINCIPAL_ID('{AuthUser}') IS NOT NULL DROP USER [{AuthUser}];");

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(fixture.TestConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<bool> CanSelectColumnAsync(string column)
    {
        await using var connection = new SqlConnection(fixture.TestConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            $"EXECUTE AS USER = '{AuthUser}'; SELECT HAS_PERMS_BY_NAME('dbo.Customers', 'OBJECT', 'SELECT', @Column, 'COLUMN'); REVERT;",
            connection);
        command.Parameters.AddWithValue("@Column", column);
        return Convert.ToInt32(await command.ExecuteScalarAsync()) == 1;
    }

    [Theory(DisplayName = "init.sql >> Should grant the auth function the columns it reads >> When the auth user exists")]
    [InlineData("Id")]
    [InlineData("Document")]
    [InlineData("IsActive")]
    public async Task InitScript_ShouldGrantTheAuthFunctionTheColumnsItReads_WhenTheAuthUserExists(string column)
    {
        // Act
        await fixture.ApplyInitScriptAgainAsync();

        // Assert
        (await CanSelectColumnAsync(column)).Should().BeTrue();
    }

    [Theory(DisplayName = "init.sql >> Should not grant any other customer column >> When the auth user exists")]
    [InlineData("Name")]
    [InlineData("Email")]
    [InlineData("Phone")]
    public async Task InitScript_ShouldNotGrantAnyOtherCustomerColumn_WhenTheAuthUserExists(string column)
    {
        // Act
        await fixture.ApplyInitScriptAgainAsync();

        // Assert
        (await CanSelectColumnAsync(column)).Should().BeFalse();
    }
}
