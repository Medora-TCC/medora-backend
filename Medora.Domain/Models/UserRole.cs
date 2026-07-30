using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class UserRole : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public Guid UserId { get; private set; }

    public User User { get; set; } = null!;

    public long RoleId { get; private set; }

    public Role Role { get; set; } = null!;

    public void AssignRole(Guid userId, long roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
