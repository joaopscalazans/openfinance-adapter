using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

public sealed class ConnectionSession
{
    // ── Atributos ────────────────────────────────────────────────────────────
    public string Id { get; private set; } = default!;
    public string ConnectionId { get; private set; } = default!;
    public string UserId { get; private set; } = default!;
    public ConnectionSessionStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // ── Construtor privado (força uso do factory method) ─────────────────────
    private ConnectionSession() { }

    // ── Factory Method ───────────────────────────────────────────────────────
    /// <summary>
    /// Cria uma nova sessão no estado inicial ACTIVE com TTL de 30 minutos.
    /// ConnectionId e UserId são imutáveis após a criação.
    /// </summary>
    public static ConnectionSession Create(
        string id,
        string connectionId,
        string userId,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Id cannot be empty.", nameof(id));

        if (string.IsNullOrWhiteSpace(connectionId))
            throw new ArgumentException("ConnectionId cannot be empty.", nameof(connectionId));

        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));

        return new ConnectionSession
        {
            Id = id,
            ConnectionId = connectionId,
            UserId = userId,
            Status = ConnectionSessionStatus.Active,
            CreatedAt = createdAt,
            ExpiresAt = createdAt.AddMinutes(30),
            UpdatedAt = createdAt
        };
    }

    // ── Transições de estado ─────────────────────────────────────────────────

    /// <summary>
    /// Marca a sessão como consumida. Exige que a sessão esteja ACTIVE e dentro do prazo de validade.
    /// Dispara SessionExpiredException se updatedAt >= ExpiresAt.
    /// Dispara InvalidConnectionSessionTransitionException se o status não for ACTIVE.
    /// </summary>
    public void Consume(DateTime updatedAt)
    {
        if (Status != ConnectionSessionStatus.Active)
            throw new InvalidConnectionSessionTransitionException(Status, ConnectionSessionStatus.Consumed);

        if (updatedAt >= ExpiresAt)
            throw new SessionExpiredException();

        Status = ConnectionSessionStatus.Consumed;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Revoga a sessão permanentemente. Permitido apenas a partir de ACTIVE.
    /// </summary>
    public void Revoke(DateTime updatedAt)
    {
        if (Status != ConnectionSessionStatus.Active)
            throw new InvalidConnectionSessionTransitionException(Status, ConnectionSessionStatus.Revoked);

        Status = ConnectionSessionStatus.Revoked;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Retorna true se a sessão está ACTIVE e o horário atual é estritamente anterior à data de expiração.
    /// </summary>
    public bool IsValid(DateTime currentUtcTime)
    {
        return Status == ConnectionSessionStatus.Active && currentUtcTime < ExpiresAt;
    }
}
