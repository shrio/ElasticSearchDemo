using Elastic.Clients.Elasticsearch;
using Elastic.Transport;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSingleton(sp =>
{
    var settings = new ElasticsearchClientSettings(new Uri("https://localhost:9200"))
                .Authentication(new BasicAuthentication("elastic", "es123456"))
                //.NET 不信任 Elasticsearch 的自签名证书, 忽略证书验证（开发阶段）
                .ServerCertificateValidationCallback((_, _, _, _) => true);
    return new ElasticsearchClient(settings);
});

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
