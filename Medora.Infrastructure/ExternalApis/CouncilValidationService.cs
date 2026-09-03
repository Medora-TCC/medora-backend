using Amazon.S3.Model;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.UseCases.Doctors.Register.CrmRqeData;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Medora.Infrastructure.ExternalApis;

public class CouncilValidationService(
    HttpClient httpClient,
    IConfiguration configuration) : ICouncilValidationService
{
    public async Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(string inscription, string name, string uf)
    {
        var baseUrl = configuration["InfoSimples:BaseUrl"];
        var token = configuration["InfoSimples:Token"];

        var url = $"{baseUrl}?token={token}&crm={inscription}&estado={uf}";

        var response = await httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
            return null;

        var json = await response.Content.ReadAsStringAsync();

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        var infoSimplesResponse = JsonSerializer.Deserialize<CfmApiResponse>(json, options);

        var data = infoSimplesResponse!.Data.FirstOrDefault();

#pragma warning disable CS8604 // Possible null reference argument.
        return TreatedJsonCrmRqe(data);
#pragma warning restore CS8604 // Possible null reference argument.
    }

    private CrmRqeResponse? TreatedJsonCrmRqe(CfmDoctorData data)
    {
        var specialties = data.Specialties![0]!.Split(",");
        List<string> rqes = new List<string>();
        foreach (var specialty in specialties)
        {
            if (string.IsNullOrEmpty(specialty))
                return null!;

            var spe = specialty.Replace("- RQE Nº: ", ";");

            rqes.Add(spe);
        }
        var inscriptions = data.OthersInscriptions!.Split(";");
        List<string> crms = new List<string>();
        foreach (var inscription in inscriptions)
        {
            if (string.IsNullOrEmpty(inscription))
                return null!;

            crms.Add(inscription);
        }
        bool isValid = data.Situation == "Regular" ? true : false;

        return new CrmRqeResponse(crms.AsEnumerable(), rqes.AsEnumerable(), isValid);
    }
}
