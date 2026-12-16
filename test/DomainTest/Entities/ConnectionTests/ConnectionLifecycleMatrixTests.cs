using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace DomainTest.Entities.ConnectionTests;

public class ConnectionLifecycleMatrixTests
{
    private static Connection CreateConnectionInStatus(ConnectionStatus targetStatus)
    {
        // Connection.Create não recebe providerId (doc: connection-rules.md)
        var connection = Connection.Create(
            "user-matrix",
            new DateTime(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc)
        );

        switch (targetStatus)
        {
            case ConnectionStatus.Pending:
                return connection;

            case ConnectionStatus.Active:
                connection.SetProviderDetails("provider-matrix", "institution-matrix", new DateTime(2026, 1, 1, 8, 15, 0, DateTimeKind.Utc));
                connection.Activate("ext-id", new DateTime(2026, 1, 1, 8, 30, 0, DateTimeKind.Utc));
                return connection;

            case ConnectionStatus.RequiresReauthorization:
                connection.SetProviderDetails("provider-matrix", "institution-matrix", new DateTime(2026, 1, 1, 8, 15, 0, DateTimeKind.Utc));
                connection.Activate("ext-id", new DateTime(2026, 1, 1, 8, 30, 0, DateTimeKind.Utc));
                connection.RequireReauthorization(new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc));
                return connection;

            case ConnectionStatus.Disconnected:
                connection.Disconnect(new DateTime(2026, 1, 1, 9, 30, 0, DateTimeKind.Utc));
                return connection;

            default:
                throw new ArgumentOutOfRangeException(nameof(targetStatus));
        }
    }

    [Fact]
    public void FullLifecycle_SuccessJourney_ShouldTransitionThroughAllValidStates()
    {
        // 1. Pending (ProviderId, FinancialInstitutionId e ExternalConnectionId nulos na criação)
        var createdAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var connection = Connection.Create("user-full", createdAt);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Null(connection.ProviderId);
        Assert.Null(connection.ExternalConnectionId);
        Assert.Null(connection.FinancialInstitutionId);

        // 2. Preenchimento dos detalhes em Pending
        var detailsSetAt = new DateTime(2026, 1, 1, 10, 2, 0, DateTimeKind.Utc);
        connection.SetProviderDetails("provider-full", "banco-inter", detailsSetAt);
        Assert.Equal(ConnectionStatus.Pending, connection.Status);
        Assert.Equal("provider-full", connection.ProviderId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Equal(detailsSetAt, connection.UpdatedAt);

        // 3. Active (Primeira ativação — exige detalhes já preenchidos + externalConnectionId)
        var activatedAt = new DateTime(2026, 1, 1, 10, 5, 0, DateTimeKind.Utc);
        connection.Activate("ext-1", activatedAt);
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal("provider-full", connection.ProviderId);
        Assert.Equal("ext-1", connection.ExternalConnectionId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Equal(activatedAt, connection.UpdatedAt);

        // 4. RequiresReauthorization
        var reauthRequiredAt = new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc);
        connection.RequireReauthorization(reauthRequiredAt);
        Assert.Equal(ConnectionStatus.RequiresReauthorization, connection.Status);
        Assert.Equal("ext-1", connection.ExternalConnectionId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Equal(reauthRequiredAt, connection.UpdatedAt);

        // 5. Active (Reativação com novo externalId mantendo provider e instituição)
        var reauthorizedAt = new DateTime(2026, 1, 1, 11, 15, 0, DateTimeKind.Utc);
        connection.Activate("ext-1-renewed", reauthorizedAt);
        Assert.Equal(ConnectionStatus.Active, connection.Status);
        Assert.Equal("ext-1-renewed", connection.ExternalConnectionId);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
        Assert.Equal(reauthorizedAt, connection.UpdatedAt);

        // 5. Disconnected (estado terminal)
        var disconnectedAt = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        connection.Disconnect(disconnectedAt);
        Assert.Equal(ConnectionStatus.Disconnected, connection.Status);
        Assert.Equal(disconnectedAt, connection.UpdatedAt);
        Assert.Equal(createdAt, connection.CreatedAt);
        Assert.Equal("banco-inter", connection.FinancialInstitutionId);
    }

    [Theory]
    // Forbidden from Pending
    [InlineData(ConnectionStatus.Pending, "RequireReauthorization", ConnectionStatus.RequiresReauthorization)]
    // Forbidden from Active
    [InlineData(ConnectionStatus.Active, "Activate", ConnectionStatus.Active)]
    // Forbidden from RequiresReauthorization
    [InlineData(ConnectionStatus.RequiresReauthorization, "RequireReauthorization", ConnectionStatus.RequiresReauthorization)]
    // Forbidden from Disconnected (terminal state)
    [InlineData(ConnectionStatus.Disconnected, "Activate", ConnectionStatus.Active)]
    [InlineData(ConnectionStatus.Disconnected, "RequireReauthorization", ConnectionStatus.RequiresReauthorization)]
    [InlineData(ConnectionStatus.Disconnected, "Disconnect", ConnectionStatus.Disconnected)]
    public void InvalidTransition_ShouldThrowInvalidConnectionTransitionException_WithExpectedMessage(
        ConnectionStatus initialStatus,
        string attemptedAction,
        ConnectionStatus targetStatus)
    {
        // Arrange
        var connection = CreateConnectionInStatus(initialStatus);
        var actionTime = DateTime.UtcNow;

        // Act & Assert
        var exception = Assert.Throws<InvalidConnectionTransitionException>(() =>
        {
            switch (attemptedAction)
            {
                case "Activate":
                    connection.Activate("any-ext-id", actionTime);
                    break;
                case "RequireReauthorization":
                    connection.RequireReauthorization(actionTime);
                    break;
                case "Disconnect":
                    connection.Disconnect(actionTime);
                    break;
                default:
                    throw new InvalidOperationException($"Unknown action {attemptedAction}");
            }
        });

        var expectedMessage = $"Invalid status transition from '{initialStatus}' to '{targetStatus}'.";
        Assert.Equal(expectedMessage, exception.Message);
    }
}
