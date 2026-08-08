using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Medora.Application.UseCases.Doctors.Register.CrmRqeData;

public class CfmApiResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("data")]
    public List<CfmDoctorData> Data { get; set; } = new();
}

