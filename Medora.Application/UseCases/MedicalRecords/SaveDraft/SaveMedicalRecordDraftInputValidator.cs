using System.Text.Json;
using FluentValidation;

namespace Medora.Application.UseCases.MedicalRecords.SaveDraft;

public class SaveMedicalRecordDraftInputValidator : AbstractValidator<SaveMedicalRecordDraftInput>
{
    public const int MaxContentLength = 500_000;

    public SaveMedicalRecordDraftInputValidator()
    {
        RuleFor(input => input.AppointmentId)
            .GreaterThan(0)
            .WithMessage("Informe a consulta.");

        RuleFor(input => input.ContentJson)
            .NotEmpty().WithMessage("O conteúdo do prontuário é obrigatório.")
            .MaximumLength(MaxContentLength).WithMessage("O prontuário passou do tamanho máximo.")
            .Must(IsEditorState).WithMessage("O conteúdo do prontuário não está no formato do editor.");
    }

    private static bool IsEditorState(string? contentJson)
    {
        if (string.IsNullOrWhiteSpace(contentJson))
            return true;

        try
        {
            using var document = JsonDocument.Parse(contentJson);

            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty("root", out var root)
                   && root.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
