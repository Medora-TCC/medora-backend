using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class ConsentTerm : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Content { get; private set; } = string.Empty;

    public ConsentTermType Type { get; private set; } 

    public string Version { get; private set; } = string.Empty;

    public void SetConsentTerm(string title, string content, string version, ConsentTermType type)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("The title cannot be empty.");

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("The content cannot be empty.");

        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("The version cannot be empty.");

        Title = title.Trim();
        Content = content.Trim();
        Version = version.Trim();
        Type = type;
    }
    public DateTimeOffset? InvalidatedAt { get; private set; }

    public void InvalidateTerm()
    {
        InvalidatedAt = DateTime.UtcNow;
    }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
