using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Users.Dtos;

public record AdminUserItem
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string? Name { get; init; }
    public string Role { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? LastAccessAt { get; init; }
    public bool IsOnline { get; init; }
}