using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Foreigner : IAuditable, ISoftDeletable
{

    public required Guid PersonId { get; set; } = Guid.NewGuid();

    public Person Person { get; set; } = null!;

    public string BirthCountry { get; set; } = string.Empty;

    public DateOnly? NaturalizationDate { get; set; }

    public string PassportNumber { get; private set; } = string.Empty;

    public string PassportIssuerCountry { get; private set; } = string.Empty;

    public DateOnly PassportIssueDate { get; private set; }

    public DateOnly PassportExpirationDate { get; private set; }

    public void SetPassportDetails(
        string passportNumber,
        string passportIssuerCountry,
        DateOnly passportIssueDate,
        DateOnly passportExpirationDate)
    {

        if (string.IsNullOrWhiteSpace(passportNumber))
             throw new ArgumentException("Passport number cannot be null or empty.", nameof(passportNumber));

        if (string.IsNullOrWhiteSpace(passportIssuerCountry))
            throw new ArgumentException("Passport issuer country cannot be null or empty.", nameof(passportIssuerCountry));

        if (passportExpirationDate <= passportIssueDate)
            throw new ArgumentException("The passport expiration date must be after the issue date.");

        PassportNumber = passportNumber;
        PassportIssuerCountry = passportIssuerCountry;
        PassportIssueDate = passportIssueDate;
        PassportExpirationDate = passportExpirationDate;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
