using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PrintFlow.Api.Data;

public sealed class PrintFlowDbContextFactory : IDesignTimeDbContextFactory<PrintFlowDbContext>
{
    public PrintFlowDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PrintFlow")
            ?? "Server=localhost;Database=PrintFlowAI;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<PrintFlowDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new PrintFlowDbContext(options);
    }
}
