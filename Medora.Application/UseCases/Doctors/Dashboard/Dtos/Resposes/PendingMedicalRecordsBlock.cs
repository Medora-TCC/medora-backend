using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;

public record PendingMedicalRecordsBlock(long Total, IReadOnlyList<PendingMedicalRecordItem> Items);