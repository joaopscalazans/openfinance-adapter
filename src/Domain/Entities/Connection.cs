using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

public sealed class Connection
{
    // ── Atributos ────────────────────────────────────────────────────────────
    public Guid Id { get; private set; }
    public string UserId { get; private set; } = default!;
    public string? FinancialInstitutionId { get; private set; }
    public string ProviderId { get; private set; } = default!;
    public string? ExternalConnectionId { get; private set; }
    public ConnectionStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // ── Construtor privado (força uso do factory method) ─────────────────────
    private Connection() { }

    // ── Factory Method ───────────────────────────────────────────────────────
    /// <summary>
    /// Cria uma nova conexão no estado inicial PENDING.
    /// FinancialInstitutionId pode ser nulo inicialmente caso a instituição ainda não tenha sido confirmada.
    /// A geração do Id e a data de criação são responsabilidade de quem chama.
    /// </summary>
    public static Connection Create(
        Guid id,
        string userId,
        string providerId,
        DateTime createdAt,
        string? financialInstitutionId = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));

        if (string.IsNullOrWhiteSpace(providerId))
            throw new ArgumentException("ProviderId cannot be empty.", nameof(providerId));

        return new Connection
        {
            Id = id,
            UserId = userId,
            FinancialInstitutionId = string.IsNullOrWhiteSpace(financialInstitutionId) ? null : financialInstitutionId,
            ProviderId = providerId,
            ExternalConnectionId = null,
            Status = ConnectionStatus.Pending,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
    }

    // ── Transições de estado ─────────────────────────────────────────────────

    /// <summary>
    /// Transições permitidas: PENDING → ACTIVE, REQUIRES_REAUTHORIZATION → ACTIVE.
    /// A presença de ExternalConnectionId e FinancialInstitutionId são regras de negócio obrigatórias para ativação.
    /// </summary>
    public void Activate(string externalConnectionId, string? financialInstitutionId, DateTime updatedAt)
    {
        var effectiveInstitutionId = !string.IsNullOrWhiteSpace(financialInstitutionId)
            ? financialInstitutionId
            : FinancialInstitutionId;

        if (string.IsNullOrWhiteSpace(externalConnectionId))
            throw new ArgumentException(
                "ExternalConnectionId is required to activate a connection.", nameof(externalConnectionId));

        if (string.IsNullOrWhiteSpace(effectiveInstitutionId))
            throw new ArgumentException(
                "FinancialInstitutionId is required to activate a connection.", nameof(financialInstitutionId));

        EnsureTransitionAllowed(ConnectionStatus.Active);

        ExternalConnectionId = externalConnectionId;
        FinancialInstitutionId = effectiveInstitutionId;
        Status = ConnectionStatus.Active;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Sobrecarga para ativação quando o FinancialInstitutionId já foi definido previamente.
    /// </summary>
    public void Activate(string externalConnectionId, DateTime updatedAt)
    {
        Activate(externalConnectionId, null, updatedAt);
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
