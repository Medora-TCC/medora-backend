using Medora.Application.Dtos.Documents;
using Medora.Application.Interfaces.Services.Documents;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Medora.Infrastructure.Documents;

/// <summary>
/// De forma resumida, é o que transforma o texto em JSON enviado pelo frontend
/// em PDF de fato, com as informações estabelecidas no backend (CRM, por exemplo).
/// </summary>
public class ClinicalPdfGenerator : IClinicalPdfGenerator
{
    // Anexo II da especificação SBIS/ITI.
    private const string OidPrescription = "2.16.76.1.12.1.1";
    private const string OidClinicalRecord = "2.16.76.1.12.1.6";

    // Anexo I da especificação SBIS/ITI.
    private const string OidCouncilNumber = "2.16.76.1.4.2.2.1";
    private const string OidCouncilState = "2.16.76.1.4.2.2.2";
    private const string OidSpecialty = "2.16.76.1.4.2.2.3";

    static ClinicalPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateMedicalRecord(MedicalRecordPdfInput input)
    {
        var metadata = BaseMetadata("Prontuario Eletronico", BuildKeywords(input.DocumentPublicId, OidClinicalRecord, input.CouncilNumber, input.CouncilState, input.Rqe));

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                Frame(page);

                page.Header().Element(h => Header(h, "PRONTUARIO ELETRONICO"));

                page.Content().PaddingVertical(10).Column(column =>
                {
                    column.Spacing(8);
                    PatientAndDoctor(column, input.PatientName, input.PatientCpf, input.PatientBirthDate,
                        input.DoctorName, input.CouncilNumber, input.CouncilState, input.Rqe);

                    column.Item().Text($"Atendimento: {input.AppointmentAt:dd/MM/yyyy HH:mm} (UTC)");

                    column.Item().PaddingTop(6).Text("Registro clinico").Bold();
                    LexicalContentRenderer.Render(column, input.ContentJson);
                });

                page.Footer().Element(f => Footer(f, input.DocumentPublicId));
            });
        })
        .WithMetadata(metadata)
        .WithSettings(new DocumentSettings
        {
            PDFA_Conformance = PDFA_Conformance.PDFA_2B,
            CompressDocument = false
        })
        .GeneratePdf();
    }

    public byte[] GeneratePrescription(PrescriptionPdfInput input)
    {
        ValidateQrTargetUrl(input.QrTargetUrl);

        var metadata = BaseMetadata("Receita Digital", BuildKeywords(input.DocumentPublicId, OidPrescription, input.CouncilNumber, input.CouncilState, input.Rqe));

        var qr = RenderQrCode(input.QrTargetUrl);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                Frame(page);

                page.Header().Element(h => Header(h, "RECEITA DIGITAL"));

                page.Content().PaddingVertical(10).Column(column =>
                {
                    column.Spacing(8);
                    PatientAndDoctor(column, input.PatientName, input.PatientCpf, input.PatientBirthDate,
                        input.DoctorName, input.CouncilNumber, input.CouncilState, input.Rqe);

                    column.Item().Text($"Emissao: {input.IssuedAt:dd/MM/yyyy HH:mm} (UTC)");
                    column.Item().Text($"Validade: {input.ExpiresAt:dd/MM/yyyy}");

                    column.Item().PaddingTop(6).Text("Prescricao").Bold();
                    column.Item().Text(input.ContentText);

                    column.Item().PaddingTop(16).Row(row =>
                    {
                        row.ConstantItem(110).Image(qr);
                        row.RelativeItem().PaddingLeft(10).AlignMiddle().Text(text =>
                        {
                            text.Span("Verificacao: ").Bold();
                            text.Span(input.QrTargetUrl).FontSize(8);
                            text.Line(string.Empty);
                            text.Span("O codigo de acesso foi enviado separadamente ao paciente.")
                                .FontSize(8).Italic();
                        });
                    });
                });

                page.Footer().Element(f => Footer(f, input.DocumentPublicId));
            });
        })
        .WithMetadata(metadata)
        .WithSettings(new DocumentSettings
        {
            PDFA_Conformance = PDFA_Conformance.PDFA_2B,
            CompressDocument = false
        })
        .GeneratePdf();
    }

    private static void Frame(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(2, Unit.Centimetre);
        page.DefaultTextStyle(style => style.FontSize(10).FontFamily(Fonts.Calibri));
    }

    private static void Header(IContainer container, string title) =>
        container.Column(column =>
        {
            column.Item().Text("MEDORA").Bold().FontSize(16);
            column.Item().Text(title).FontSize(12);
            column.Item().PaddingTop(4).Text(PdfWatermark.Text)
                .FontSize(8).Bold().FontColor(Colors.Red.Medium);
            column.Item().PaddingTop(4).LineHorizontal(1);
        });

    private static void Footer(IContainer container, Guid publicId) =>
        container.Column(column =>
        {
            column.Item().LineHorizontal(1);
            column.Item().PaddingTop(4).Text(PdfWatermark.Text).FontSize(7).FontColor(Colors.Red.Medium);
            column.Item().Text($"Documento {publicId}").FontSize(7);
        });

    private static void PatientAndDoctor(
        ColumnDescriptor column,
        string patientName, string patientCpf, DateOnly patientBirthDate,
        string doctorName, string councilNumber, string councilState, string? rqe)
    {
        column.Item().Text("Paciente").Bold();
        column.Item().Text($"{patientName} - CPF {patientCpf} - nascimento {patientBirthDate:dd/MM/yyyy}");

        column.Item().PaddingTop(6).Text("Profissional").Bold();
        var registration = $"CRM {councilNumber}/{councilState}";

        if (!string.IsNullOrWhiteSpace(rqe))
            registration += $" - RQE {rqe}";
        
        column.Item().Text($"{doctorName} - {registration}");
    }

    private static DocumentMetadata BaseMetadata(string title, string keywords) =>
        new()
        {
            Title = title,
            Author = "Medora",
            Subject = PdfWatermark.Text,
            Creator = "Medora",
            Producer = "Medora",
            Keywords = keywords
        };

    private static string BuildKeywords(
        Guid publicId, string documentOid,
        string? councilNumber = null, string? councilState = null, string? rqe = null)
    {
        var partes = new List<string>
        {
            "medora",
            "demonstracao",
            publicId.ToString(),
            $"tipo={documentOid}"
        };

        if (!string.IsNullOrWhiteSpace(councilNumber))
            partes.Add($"{OidCouncilNumber}={councilNumber}");

        if (!string.IsNullOrWhiteSpace(councilState))
            partes.Add($"{OidCouncilState}={councilState}");

        if (!string.IsNullOrWhiteSpace(rqe))
            partes.Add($"{OidSpecialty}={rqe}");

        return string.Join(';', partes);
    }

    /// <summary>
    /// Valida a URL de destino do QR Code da receita (especificação ITI/SBIS)
    /// </summary>
    private static void ValidateQrTargetUrl(string? qrTargetUrl)
    {
        if (string.IsNullOrWhiteSpace(qrTargetUrl))
            throw new ArgumentException("A URL do QR Code não pode ser nula ou vazia.", nameof(qrTargetUrl));

        if (!Uri.TryCreate(qrTargetUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException(
                "A URL do QR Code precisa ser absoluta e usar o esquema http ou https.",
                nameof(qrTargetUrl));

        if (!string.IsNullOrEmpty(uri.Query))
            throw new ArgumentException(
                "A URL do QR Code não pode conter parâmetros: a especificação SBIS/ITI " +
                "(item 9.2.2) passaria a exigir o parâmetro 'type'.", nameof(qrTargetUrl));
    }

    private static byte[] RenderQrCode(string target)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(target, QRCodeGenerator.ECCLevel.M);
        using var png = new PngByteQRCode(data);
        return png.GetGraphic(pixelsPerModule: 8);
    }
}
