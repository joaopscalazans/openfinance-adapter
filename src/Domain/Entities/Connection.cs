using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

public sealed class Connection
{
    // ── Atributos ────────────────────────────────────────────────────────────
    public Guid Id { get; private set; }
    public string UserId { get; private set; } = default!;
    public string? FinancialInstitutionId { get; private set; }
    public string? ProviderId { get; private set; }
    public string? InstitutionName { get; private set; }
    public string? ExternalConnectionId { get; private set; }
    public ConnectionStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // ── Construtor privado (força uso do factory method) ─────────────────────
    private Connection() { }

    // ── Factory Method ───────────────────────────────────────────────────────
    /// <summary>
    /// Cria uma nova conexão no estado inicial PENDING.
    /// ProviderId, FinancialInstitutionId e ExternalConnectionId iniciam nulos.
    /// ProviderId e FinancialInstitutionId são definidos conjuntamente via SetProviderDetails()
    /// antes da ativação (doc: connection-rules.md).
    /// </summary>
    public static Connection Create(
        string userId,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));

        return new Connection
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FinancialInstitutionId = null,
            ProviderId = null,
            InstitutionName = null,
            ExternalConnectionId = null,
            Status = ConnectionStatus.Pending,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
    }

    // ── Transições de estado ─────────────────────────────────────────────────

    /// <summary>
    /// Preenche ou atualiza conjuntamente ProviderId e FinancialInstitutionId enquanto a conexão está PENDING.
    /// Mantém o status em PENDING e atualiza UpdatedAt (doc: connection-lifecycle.md, connection-rules.md).
    /// </summary>
    public void SetProviderDetails(
        string providerId,
        string financialInstitutionId,
        DateTime updatedAt,
        string? institutionName = null)
    {
        if (Status != ConnectionStatus.Pending)
            throw new InvalidConnectionOperationException(
                $"Cannot set provider details when connection status is '{Status}'.");

        if (string.IsNullOrWhiteSpace(providerId))
            throw new ArgumentException(
                "ProviderId is required.", nameof(providerId));

        if (string.IsNullOrWhiteSpace(financialInstitutionId))
            throw new ArgumentException(
                "FinancialInstitutionId is required.", nameof(financialInstitutionId));

        ProviderId = providerId;
        FinancialInstitutionId = financialInstitutionId;
        InstitutionName = institutionName;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Transições permitidas: PENDING → ACTIVE, REQUIRES_REAUTHORIZATION → ACTIVE.
    /// Valida que ProviderId e FinancialInstitutionId já estão preenchidos na entidade e exige
    /// um ExternalConnectionId válido (doc: connection-lifecycle.md, connection-rules.md).
    /// </summary>
    public void Activate(
        string externalConnectionId,
        DateTime updatedAt)
    {
        if (string.IsNullOrWhiteSpace(externalConnectionId))
            throw new ArgumentException(
                "ExternalConnectionId is required to activate a connection.", nameof(externalConnectionId));

        EnsureTransitionAllowed(ConnectionStatus.Active);

        if (string.IsNullOrWhiteSpace(ProviderId) || string.IsNullOrWhiteSpace(FinancialInstitutionId))
            throw new InvalidConnectionOperationException(
                "ProviderId and FinancialInstitutionId must be set before activating a connection.");

        ExternalConnectionId = externalConnectionId;
        Status = ConnectionStatus.Active;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Transições permitidas: ACTIVE → REQUIRES_REAUTHORIZATION.
    /// </summary>
    public void RequireReauthorization(DateTime updatedAt)
    {
        EnsureTransitionAllowed(ConnectionStatus.RequiresReauthorization);
        Status = ConnectionStatus.RequiresReauthorization;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Transições permitidas: PENDING → DISCONNECTED, ACTIVE → DISCONNECTED,
    /// REQUIRES_REAUTHORIZATION → DISCONNECTED.
    /// </summary>
    public void Disconnect(DateTime updatedAt)
    {
        EnsureTransitionAllowed(ConnectionStatus.Disconnected);
        Status = ConnectionStatus.Disconnected;
        UpdatedAt = updatedAt;
    }

    // ── Guard interno ────────────────────────────────────────────────────────
    private void EnsureTransitionAllowed(ConnectionStatus next)
    {
        var allowed = (Status, next) switch
        {
            (ConnectionStatus.Pending,                 ConnectionStatus.Active)                  => true,
            (ConnectionStatus.Pending,                 ConnectionStatus.Disconnected)            => true,
            (ConnectionStatus.Active,                  ConnectionStatus.RequiresReauthorization) => true,
            (ConnectionStatus.Active,                  ConnectionStatus.Disconnected)            => true,
            (ConnectionStatus.RequiresReauthorization, ConnectionStatus.Active)                  => true,
            (ConnectionStatus.RequiresReauthorization, ConnectionStatus.Disconnected)            => true,
            _                                                                                    => false
        };

        if (!allowed)
            throw new InvalidConnectionTransitionException(Status, next);
    }
}
