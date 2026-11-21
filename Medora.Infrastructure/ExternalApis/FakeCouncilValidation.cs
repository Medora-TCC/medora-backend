using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.UseCases.Doctors.Register.CrmRqeData;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Medora.Infrastructure.ExternalApis;

public class FakeCouncilValidation : ICouncilValidationService
{
    public async Task<CrmRqeResponse?> ValidateCrmAndRqeAsync(string inscription,
        string name,
        string uf,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(500);

        if (string.IsNullOrEmpty(inscription) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(uf))
            throw new ArgumentException("Inscrição, nome e UF são obrigatórios para validação.");

        if (inscription != "12345678")
            return null;

        var multipleRqesJson = @"
                {
                  ""code"": 200,
                  ""data"": [
                    {
                      ""nome"": ""Teste"",
                      ""inscricao"": ""12345678"",
                      ""inscricao_tipo"": ""Principal"",
                      ""primeira_inscricao_uf_data"": ""SP"",
                      ""outras_inscricoes"": ""PR - 54320; SC - 187650"",
                      ""situacao"": ""Regular"",
                      ""especialidade_lista"": [
                        ""CARDIOLOGIA - RQE Nº: 88889"",
                        ""CLÍNICA MÉDICA - RQE Nº: 99999"",
                        ""MEDICINA INTENSIVA - RQE Nº: 77779""
                      ]
                    }
                  ]
                }";

        var cfmResponse = JsonSerializer.Deserialize<CfmApiResponse>(multipleRqesJson);
        var data = cfmResponse!.Data.FirstOrDefault();

#pragma warning disable CS8604 // Possible null reference argument.
        return TreatedJsonCrmRqe(data);
#pragma warning restore CS8604 // Possible null reference argument.
    }

    public Task<CouncilLookupResult> LookupAsync(string inscription, string name, string uf, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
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