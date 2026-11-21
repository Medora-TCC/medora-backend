using System.Text.Json.Serialization;

namespace Medora.Application.UseCases.Doctors.Register.CrmRqeData;

public class CfmDoctorData
{
    [JsonPropertyName("nome")]
    public string? Name { get; set; }

    [JsonPropertyName("especialidade_lista")]
    public List<string?>? Specialties { get; set; }

    [JsonPropertyName("situacao")]
    public string? Situation{ get; set; }

    [JsonPropertyName("outras_inscricoes")]
    public string? OthersInscriptions { get; set; }
    
    [JsonPropertyName("inscricao")]
    public string? Inscription { get; set; }
}
