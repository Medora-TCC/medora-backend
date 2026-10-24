using System.Globalization;
using Medora.Application.Dtos.Documents;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Services.Documents;
using Medora.Domain.Enums;
using QRCoder;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DoctorSchedule = Medora.Domain.Models.DoctorSchedule;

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

    private const string FontFamily = "Plus Jakarta Sans";

    // Cores do design system do Medora.
    private const string Primary = "#2563EB";
    private const string TextPrimary = "#1E293B";
    private const string TextSecondary = "#475569";
    private const string TextFooter = "#64748B";
    private const string SurfaceAlt = "#F8FAFC";
    private const string Border = "#E2E8F0";
    private const string BorderStrong = "#CBD5E1";
    private const string Danger = "#B91C1C";

    private const string ShieldSvg =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 30 34\">" +
        "<path d=\"M15 1 L28 6 V16 C28 25 22 31 15 33 C8 31 2 25 2 16 V6 Z\" fill=\"" + Primary + "\"/>" +
        "<path d=\"M12.5 10 H17.5 V14.5 H22 V19.5 H17.5 V24 H12.5 V19.5 H8 V14.5 H12.5 Z\" fill=\"#FFFFFF\"/>" +
        "</svg>";

    static ClinicalPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseEnvironmentFonts = false;

        var assembly = typeof(ClinicalPdfGenerator).Assembly;

        foreach (var resource in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".ttf")))
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            FontManager.RegisterFont(stream);
        }
    }

    public byte[] GenerateMedicalRecord(MedicalRecordPdfInput input)
    {
        var metadata = BaseMetadata("Prontuário Eletrônico", BuildKeywords(input.DocumentPublicId, OidClinicalRecord, input.CouncilNumber, input.CouncilState, input.Rqe));

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                Frame(page);

                page.Header().Element(h => Header(h, "PRONTUÁRIO ELETRÔNICO", "Registro de atendimento"));

                page.Content().PaddingVertical(16).Column(column =>
                {
                    column.Spacing(16);

                    column.Item().Row(row =>
                    {
                        row.Spacing(10);
                        row.RelativeItem().Element(c => PatientBox(c, input.PatientName, input.PatientCpf, input.PatientBirthDate));
                        row.RelativeItem().Element(c => InfoBox(c, "PROFISSIONAL", input.DoctorName,
                            $"CRM {input.CouncilNumber}/{input.CouncilState}",
                            string.IsNullOrWhiteSpace(input.Rqe) ? null : $"RQE {input.Rqe}",
                            input.Specialty));
                        row.RelativeItem().Element(c => InfoBox(c, "ATENDIMENTO",
                            FormatLocalDateTime(input.AppointmentAt, input.TimeZoneId),
                            Capitalize(TimeZoneLabel(input.TimeZoneId)),
                            ModalityLabel(input.AppointmentType)));
                    });

                    column.Item().Column(content =>
                    {
                        content.Spacing(6);
                        content.Item().Element(SectionLabel).Text("REGISTRO CLÍNICO");
                        LexicalContentRenderer.Render(content, input.ContentJson);
                    });

                    column.Item().ShowEntire().Element(Seal).Column(seal =>
                    {
                        seal.Spacing(2);
                        seal.Item().Text($"Emitido por {input.DoctorName}").SemiBold();
                        seal.Item().Text($"CRM {input.CouncilNumber}/{input.CouncilState} — em {LocalDateTime(input.SignedAt, input.TimeZoneId)}")
                            .FontSize(8).FontColor(TextSecondary);
                        seal.Item().Text("Documento com assinatura digital no próprio arquivo PDF; qualquer alteração no documento a invalida.")
                            .FontSize(8).FontColor(TextSecondary);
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

                page.Header().Element(h => Header(h, "RECEITA DIGITAL", "Receituário simples"));

                page.Content().PaddingVertical(16).Column(column =>
                {
                    column.Spacing(16);

                    var registration = $"CRM {input.CouncilNumber}/{input.CouncilState}";
                    if (!string.IsNullOrWhiteSpace(input.Rqe))
                        registration += $" — RQE {input.Rqe}";

                    column.Item().Row(row =>
                    {
                        row.Spacing(12);
                        row.RelativeItem().Element(c => PatientBox(c, input.PatientName, input.PatientCpf, input.PatientBirthDate));
                        row.RelativeItem().Element(c => InfoBox(c, "PROFISSIONAL", input.DoctorName, registration, input.Specialty));
                    });

                    column.Item().Column(content =>
                    {
                        content.Spacing(6);
                        content.Item().Element(SectionLabel).Text("PRESCRIÇÃO");
                        content.Item().Text(input.ContentText).FontSize(11).LineHeight(1.5f);
                    });

                    column.Item().Text(text =>
                    {
                        text.Span("Emissão: ").SemiBold();
                        text.Span(LocalDateTime(input.IssuedAt, input.TimeZoneId));
                        text.Span("     ");
                        text.Span("Validade: ").SemiBold();
                        text.Span(LocalDate(input.ExpiresAt, input.TimeZoneId));
                    });

                    column.Item().ShowEntire().Element(Seal).Row(row =>
                    {
                        row.ConstantItem(72).Image(qr);
                        row.RelativeItem().PaddingLeft(12).AlignMiddle().Column(seal =>
                        {
                            seal.Spacing(2);
                            seal.Item().Text($"Emitido por {input.DoctorName}").SemiBold();
                            seal.Item().Text($"CRM {input.CouncilNumber}/{input.CouncilState} — em {LocalDateTime(input.IssuedAt, input.TimeZoneId)}")
                                .FontSize(8).FontColor(TextSecondary);
                            seal.Item().Text("Documento com assinatura digital no próprio arquivo PDF. Para conferir, aponte a câmera para o QR Code ou acesse:")
                                .FontSize(8).FontColor(TextSecondary);
                            seal.Item().Text(input.QrTargetUrl).FontSize(8).FontColor(Primary);
                            seal.Item().Text("O código de acesso foi enviado separadamente ao paciente.")
                                .FontSize(8).Italic().FontColor(TextSecondary);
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
        page.PageColor(Colors.White);
        page.DefaultTextStyle(style => style.FontSize(10).FontFamily(FontFamily).FontColor(TextPrimary).LineHeight(1.3f));
    }

    private static void Header(IContainer container, string title, string subtitle) =>
        container.Column(column =>
        {
            column.Item().PaddingBottom(10).Row(row =>
            {
                row.ConstantItem(22).Svg(ShieldSvg);
                row.RelativeItem().PaddingLeft(8).Column(brand =>
                {
                    brand.Item().Text("Medora").FontSize(15).Bold();
                    brand.Item().Text("Telemedicina").FontSize(7.5f).FontColor(TextSecondary);
                });
                row.RelativeItem().AlignRight().Column(heading =>
                {
                    heading.Item().AlignRight().Text(title).FontSize(13).Bold().LetterSpacing(0.06f);
                    heading.Item().AlignRight().Text(subtitle).FontSize(7.5f).FontColor(TextSecondary);
                });
            });

            column.Item().LineHorizontal(1.5f).LineColor(Primary);

            column.Item().PaddingTop(10)
                .Border(0.75f).BorderColor(Danger).CornerRadius(3)
                .PaddingVertical(4).PaddingHorizontal(8)
                .AlignCenter().Text(PdfWatermark.Text)
                .FontSize(7).Bold().FontColor(Danger).LetterSpacing(0.04f);
        });

    private static void Footer(IContainer container, Guid publicId) =>
        container.Column(column =>
        {
            column.Item().LineHorizontal(0.75f).LineColor(Border);
            column.Item().PaddingTop(6).DefaultTextStyle(style => style.FontSize(7).FontColor(TextFooter)).Row(row =>
            {
                row.RelativeItem().Text($"Documento {publicId}");
                row.AutoItem().Text(text =>
                {
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        });

    private static void PatientBox(IContainer container, string name, string cpf, DateOnly birthDate) =>
        InfoBox(container, "PACIENTE", name,
            string.IsNullOrWhiteSpace(cpf) ? null : $"CPF {cpf}",
            $"Nascimento {birthDate:dd/MM/yyyy}");

    private static void InfoBox(IContainer container, string label, string title, params string?[] lines) =>
        container
            .Background(SurfaceAlt).Border(0.75f).BorderColor(Border).CornerRadius(4)
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(1);
                column.Item().Element(SectionLabel).Text(label);
                column.Item().PaddingTop(2).Text(title).FontSize(10.5f).SemiBold();

                foreach (var line in lines.Where(line => !string.IsNullOrWhiteSpace(line)))
                    column.Item().Text(line!).FontSize(9);
            });

    private static IContainer SectionLabel(IContainer container) =>
        container.DefaultTextStyle(style => style.FontSize(7).Bold().FontColor(TextSecondary).LetterSpacing(0.08f));

    private static IContainer Seal(IContainer container) =>
        container.Background(SurfaceAlt).Border(0.75f).BorderColor(BorderStrong).CornerRadius(4).Padding(10);

    private static string FormatLocalDateTime(DateTimeOffset utc, string timeZoneId) =>
        ScheduleTime.FormatLocal(utc, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));

    private static string LocalDateTime(DateTimeOffset utc, string timeZoneId) =>
        $"{FormatLocalDateTime(utc, timeZoneId)} ({TimeZoneLabel(timeZoneId)})";

    private static string LocalDate(DateTimeOffset utc, string timeZoneId) =>
        ScheduleTime.LocalDate(utc, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId)).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    private static string TimeZoneLabel(string timeZoneId) =>
        timeZoneId == DoctorSchedule.DefaultTimeZoneId ? "horário de Brasília" : timeZoneId;

    private static string Capitalize(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string ModalityLabel(AvailabilityType type) => type switch
    {
        AvailabilityType.Online => "Teleconsulta",
        AvailabilityType.InPerson => "Presencial",
        _ => "Teleconsulta ou presencial"
    };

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
