using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Medora.Infrastructure.Storage;

/// <summary>
/// Garante que o bucket dos documentos clínicos (prontuários e receitas) existe no MinIO.
/// Roda em segundo plano para não travar a subida da API/Worker quando o MinIO demora a responder.
/// </summary>
public class ClinicalBucketInitializer(
    IAmazonS3 s3Client,
    IConfiguration configuration,
    ILogger<ClinicalBucketInitializer> logger
) : BackgroundService
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(2);

    private readonly string _bucketName = configuration["Storage:ClinicalBucket"] ?? "medora-clinical";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = InitialDelay;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                await EnsureBucketExistsAsync(stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception) when (attempt < MaxAttempts)
            {
                logger.LogWarning(exception,
                    "Tentativa {Attempt}/{MaxAttempts} de garantir o bucket {Bucket} falhou. Nova tentativa em {Delay}.",
                    attempt, MaxAttempts, _bucketName, delay);

                await Task.Delay(delay, stoppingToken);
                delay *= 2;
            }
            catch (Exception exception)
            {
                logger.LogError(exception,
                    "Não foi possível garantir o bucket {Bucket} após {MaxAttempts} tentativas. " +
                    "Finalizar prontuário e emitir receita vão falhar até o bucket existir.",
                    _bucketName, MaxAttempts);
            }
        }
    }

    private async Task EnsureBucketExistsAsync(CancellationToken cancellationToken)
    {
        if (await AmazonS3Util.DoesS3BucketExistV2Async(s3Client, _bucketName))
        {
            logger.LogInformation("Bucket {Bucket} já existe.", _bucketName);
            return;
        }

        try
        {
            await s3Client.PutBucketAsync(new PutBucketRequest { BucketName = _bucketName }, cancellationToken);
            logger.LogInformation("Bucket {Bucket} criado.", _bucketName);
        }
        catch (AmazonS3Exception exception) when (exception.ErrorCode == "BucketAlreadyOwnedByYou")
        {
            // A API e o Worker sobem juntos; o outro processo criou o bucket primeiro.
            logger.LogInformation("Bucket {Bucket} criado por outro processo.", _bucketName);
        }
    }
}
