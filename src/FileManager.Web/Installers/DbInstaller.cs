using MongoDB.Driver;

namespace FileNest.Service.DbInstaller;

public static class DbInstaller
{
    public static IServiceCollection AddDatabases(
        this IServiceCollection services, IConfiguration config)
    {
        // MongoDB
        services.AddSingleton<IMongoClient>(_ => new MongoClient(config.GetConnectionString("MongoDb")));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(config["MongoDb:DatabaseName"]));
        return services;
    }
}