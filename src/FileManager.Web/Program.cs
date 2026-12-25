
using Amazon.Runtime;
using Amazon.S3;
using FileManager.Service;
using FileManager.Web.Exceptions;
using FileNest.Service.DbInstaller;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
namespace FileManager.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var r2Section = builder.Configuration.GetSection("CloudflareR2");
            var accountId = r2Section["AccountId"]
                ?? throw new InvalidOperationException("Missing CloudflareR2:AccountId configuration.");
            var accessKeyId = r2Section["AccessKeyId"]
                ?? throw new InvalidOperationException("Missing CloudflareR2:AccessKeyId configuration.");
            var secretAccessKey = r2Section["SecretAccessKey"]
                ?? throw new InvalidOperationException("Missing CloudflareR2:SecretAccessKey configuration.");

            builder.Services.AddSingleton<IAmazonS3>(_ =>
            {
                var credentials = new BasicAWSCredentials(accessKeyId, secretAccessKey);
                var config = new AmazonS3Config
                {
                    ServiceURL = $"https://{accountId}.r2.cloudflarestorage.com",
                    ForcePathStyle = true,
                    AuthenticationRegion = "auto"
                };

                return new AmazonS3Client(credentials, config);
            });
            builder.Services.AddDatabases(builder.Configuration);
            builder.Services.AddSingleton<FileService>();
            BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            var app = builder.Build();

            app.UseExceptionHandler();
            // Configure the HTTP request pipeline.
            if (app.Environment.IsProduction() || app.Environment.IsStaging() || app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            app.UseHttpsRedirection();
            app.UseAuthorization();
            app.MapControllers();
            app.Run();
        }
    }
}
