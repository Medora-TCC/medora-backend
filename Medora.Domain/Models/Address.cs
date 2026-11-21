using Medora.Domain.Interfaces;
using NetTopologySuite.Geometries;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Address : IAuditable, ISoftDeletable
{

    public long Id { get; set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public string? Street { get; private set; }

    public string? Number { get; private set; }

    public string? Neighborhood { get; private set; }

    public string? City { get; private set; }

    public string? State { get; private set; }

    public string? PostalCode { get; private set; }

    public string? Complement {  get; set; }

    public Point? Location { get; private set; }

    public void SetAddress(
        string street,
        string number,
        string neighborhood,
        string city,
        string state,
        string postalCode,
        string completement)
    {
        if (string.IsNullOrEmpty(street))
            throw new ArgumentNullException("Street cannot be null or empty");

        if (string.IsNullOrEmpty(number))
            throw new ArgumentNullException("number cannot be null or empty");

        if (string.IsNullOrEmpty(neighborhood))
            throw new ArgumentNullException("neighborhood cannot be null or empty");

        if (string.IsNullOrEmpty (city))
            throw new ArgumentNullException("city cannot be null or empty");

        if (string.IsNullOrEmpty(postalCode))
            throw new ArgumentNullException("postalCode cannot be null or empty");

        if (string.IsNullOrEmpty(state))
            throw new ArgumentNullException("state cannot be null or empty");

        if (state.Length > 2)
            throw new ArgumentException("State must be 2 character like (PR)");

        Street = street.Trim();
        Number = number.Trim();
        Neighborhood = neighborhood.Trim();
        City = city.Trim();
        PostalCode = postalCode.Trim();
        State = state.Trim();
        Complement = completement.Trim();
    }

    public void SetLocation(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));

        Location = new Point(longitude, latitude)
        {
            SRID = 4326
        };
    }

    public void ClearLocation() => Location = null;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
