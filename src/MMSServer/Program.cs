using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MmsFormat;

namespace MmsServer
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddSingleton<RegistarFiltera>();
            builder.Services.AddSingleton<UpravljacSesija>();
            builder.Services.AddSingleton(new Logger(Path.Combine(builder.Environment.ContentRootPath, "logovi", "server.log")));
            builder.Services.AddSingleton<ServisObrade>();

            builder.Services.Configure<FormOptions>(o =>
            {
                o.MultipartBodyLengthLimit = 20L * 1024 * 1024;
            });

            builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
            builder.WebHost.UseUrls("http://localhost:5050");

            var app = builder.Build();
            app.UseCors();
            app.MapControllers();

            var log = app.Services.GetRequiredService<Logger>();
            log.Info("MMS server pokrenut na http://localhost:5050");

            app.Run();
        }
    }
}
