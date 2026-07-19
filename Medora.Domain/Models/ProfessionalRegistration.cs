using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class ProfessionalRegistration : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public CouncilType CouncilType { get; private set; }

    public string CouncilNumber { get; private set; } = string.Empty;

    public string CouncilState { get; private set; } = string.Empty;

    public string CboCode { get; private set; } = string.Empty;

    public void SetRegistration(
        CouncilType councilType,
        string councilNumber,
        string councilState,
        string cboCode)
    {
        if (string.IsNullOrEmpty(councilNumber) || string.IsNullOrEmpty(councilState))
            throw new ArgumentException("Council number, and state cannot be null or empty.");

        if (string.IsNullOrWhiteSpace(cboCode))
            throw new ArgumentException("The CBO code is required for professional practice.");

        if (councilState.Length is not 2)
            throw new ArgumentException("The council state must be a valid two-letter abbreviation.");

        CouncilType = councilType;
        CouncilNumber = councilNumber.Trim();
        CouncilState = councilState.Trim().ToUpper();
        CboCode = cboCode.Trim();
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
