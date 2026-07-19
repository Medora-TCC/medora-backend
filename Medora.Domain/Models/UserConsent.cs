using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class UserConsent : IAuditable, ISoftDeletable
{

    public long Id { get; private set; }

    public Guid UserId { get; private set; }

    public User User { get; set; } = null!;

    public long TermId { get; private set; }

    public ConsentTerm Term { get; set; } = null!;

    public  DateTimeOffset AcceptedAt { get; set; }

    public string IpAddress { get; private set; } = string.Empty;  

    public string UserAgent { get; private set; } = string.Empty;

    public DateTime? RevokedAt { get; set; }

    public void AcceptTerm(Guid userId, long termId, string ipAddress, string userAgent)
    {

        UserId = userId;
        TermId = termId;
        IpAddress = ipAddress.Trim();
        UserAgent = userAgent.Trim();
        AcceptedAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }

    public void RevokeConsent()
    {
        if (RevokedAt != null)
            throw new InvalidOperationException("The consent is already revoked.");

        RevokedAt = DateTime.UtcNow;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
