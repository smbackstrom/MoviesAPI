using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Movies.Api.Data;

namespace Movies.Api.Tests.Integration;

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            ServiceDescriptor? descriptor =
                services.SingleOrDefault(
                    service =>
                        service.ServiceType ==
                        typeof(DbContextOptions<MoviesDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<MoviesDbContext>(options =>
            {
                options.UseSqlServer(
                    "Server=SBCOMPUTER;Database=MoviesDB_Test;Trusted_Connection=True;TrustServerCertificate=True;");
            });
        });
    }
}