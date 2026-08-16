using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Medora.Application.UseCases.Doctors.Register.CrmRqeData;

public class CfmDoctorData
{
    [JsonPropertyName("nome")]
    public string? Nome { get; set; }

    [JsonPropertyName("especialidade_lista")]
    public List<string?>? Specialties { get; set; }

    [JsonPropertyName("situacao")]
    public string? Situation{ get; set; }

    [JsonPropertyName("outras_inscricoes")]
    public string? OthersInscriptions { get; set; }

    public string? Inscription { get; set; }
}
