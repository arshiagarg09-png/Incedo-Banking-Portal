using System.Net;
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;

namespace WmBankingPortal.Services;

public sealed class S3KycStorage(IConfiguration configuration) : IKycStorage, IDisposable
{
    private readonly string bucket = configuration["Kyc:Bucket"]
        ?? throw new InvalidOperationException("Set Kyc:Bucket before using S3.");

    private readonly AmazonS3Client client = new(
        RegionEndpoint.GetBySystemName(configuration["Kyc:Region"]
            ?? throw new InvalidOperationException("Set Kyc:Region before using S3.")));

    public async Task<string[]> ListAsync(int applicationId)
    {
        var prefix = $"kyc/{applicationId}/";
        var request = new ListObjectsV2Request
        {
            BucketName = bucket,
            Prefix = prefix,
            Delimiter = "/"
        };

        var files = new List<string>();
        ListObjectsV2Response page;

        do
        {
            page = await client.ListObjectsV2Async(request);

            foreach (var item in page.S3Objects ?? [])
            {
                var name = item.Key[prefix.Length..];
                if (name.EndsWith(".png", StringComparison.Ordinal))
                {
                    files.Add(name);
                }
            }

            request.ContinuationToken = page.NextContinuationToken;
        } while (page.IsTruncated == true);

        return files.ToArray();
    }

    public async Task SaveAsync(int applicationId, Guid fileId, byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);

        await client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = $"kyc/{applicationId}/{fileId:N}.png",
            InputStream = stream,
            ContentType = "image/png",
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
        });
    }

    public async Task<byte[]?> ReadAsync(int applicationId, Guid fileId)
    {
        try
        {
            using var result = await client.GetObjectAsync(
                bucket, $"kyc/{applicationId}/{fileId:N}.png");

            using var buffer = new MemoryStream();
            await result.ResponseStream.CopyToAsync(buffer);
            return buffer.ToArray();
        }
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public void Dispose() => client.Dispose();
}