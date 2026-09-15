namespace Medora.Domain.Enums;

public static class DocumentCategorySlug
{
    public const string MedicalRecord = "prontuario";

    public const string Prescription = "receita";

    public static string For(DocumentCategory category) => category switch
    {
        DocumentCategory.MedicalRecord => MedicalRecord,
        DocumentCategory.Prescription => Prescription,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Categoria de documento sem identificador textual definido.")
    };
}
