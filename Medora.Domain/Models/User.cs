using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class User : IAuditable, ISoftDeletable
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public long RoleId { get; private set; }
    public Role Role { get; private set; } = null!;

    public string? TotpSecret { get; set; }

    //public bool TwoFactorEnabled { get; private set; } = false;

    public string Email { get; set; } = string.Empty;

    public string HashedPassword { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public bool IsEmailVerified { get; set; } = false;

    public Person Person { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public void SetRole(Role role)
    {
        Role = role ?? throw new ArgumentNullException(nameof(role));
        RoleId = role.Id;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new InvalidOperationException("O usuário já está inativo.");
        IsActive = false;
    }

    public void Reactivate()
    {
        if (IsActive)
            throw new InvalidOperationException("O usuário já está ativo.");
        IsActive = true;
    }

}
