using Microsoft.EntityFrameworkCore;
using OrderProcessingService.Business.Background;
using OrderProcessingService.Business.Services;
using OrderProcessingService.Domain;
using OrderProcessingService.MessageBus;

namespace OrderProcessingService;

public class Startup
{
    private readonly IConfiguration _configuration;

    public Startup(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers();

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        services.AddDbContext<OrdersDbContext>(opt =>
            opt.UseNpgsql(_configuration.GetConnectionString("OrdersDb"),
            b => b.MigrationsAssembly("OrderProcessingService.Domain")));

        services.AddSingleton<IMessageQueueProducer, RabbitMqProducer>();

        services.AddScoped<IOrderService, OrderService>();
        services.AddHostedService<OrderProcessingJob>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseRouting();

        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();

            endpoints.MapGet("/health", async context =>
            {
                await context.Response.WriteAsync("OK");
            });
        });
    }
}
