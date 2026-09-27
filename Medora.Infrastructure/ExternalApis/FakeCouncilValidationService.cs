using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.UseCases.Doctors.Register.CrmRqeData;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Medora.Infrastructure.ExternalApis;

public class FakeCouncilValidationService : ICouncilValidationService
{
    public async Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(string inscription, string name, string uf)
    {
        await Task.Delay(500);

        if (string.IsNullOrEmpty(inscription) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(uf))
            throw new ArgumentException("Inscrição, nome e UF são obrigatórios para validação.");

        if (inscription is not ("12345678" or "12345679"))
            return null;

        var otherRegistrations = inscription == "12345679"
            ? "PR - 654321; SC - 765432"
            : "PR - 54320; SC - 187650";

        var multipleRqesJson = @"
                {
                  ""code"": 200,
                  ""data"": [
                    {
                      ""nome"": ""Teste"",
                      ""inscricao"": ""__INSCRIPTION__"",
                      ""inscricao_tipo"": ""Principal"",
                      ""primeira_inscricao_uf_data"": ""SP"",
                      ""outras_inscricoes"": ""__OTHER_REGISTRATIONS__"",
                      ""situacao"": ""Regular"",
                      ""especialidade_lista"": [
                        ""CARDIOLOGIA - RQE Nº: 88889"",
                        ""CLÍNICA MÉDICA - RQE Nº: 99999"",
                        ""MEDICINA INTENSIVA - RQE Nº: 77779""
                      ]
                    }
                  ]
                }"
            .Replace("__INSCRIPTION__", inscription)
            .Replace("__OTHER_REGISTRATIONS__", otherRegistrations);

        var cfmResponse = JsonSerializer.Deserialize<CfmApiResponse>(multipleRqesJson);
        var data = cfmResponse!.Data.FirstOrDefault();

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
