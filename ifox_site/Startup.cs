using System;
using System.Linq;
using ifox_site.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ifox_site
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // ✅ SERVICES
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllersWithViews();
            services.AddSingleton<BlogService>();
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
            });

            // ⭐⭐⭐ ADD THIS — CORS (safe even if not needed)
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAll",
                    builder =>
                    {
                        builder.AllowAnyOrigin()
                               .AllowAnyHeader()
                               .AllowAnyMethod();
                    });
            });
        }

        // ✅ PIPELINE
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.Use(async (context, next) =>
            {
                var path = context.Request.Path.Value;

                if (string.Equals(path, "/blog", StringComparison.OrdinalIgnoreCase)
                    && context.Request.Query.TryGetValue("page", out var page)
                    && page.Count == 1
                    && page[0] == "1")
                {
                    var remainingQuery = QueryString.Create(
                        context.Request.Query.Where(parameter =>
                            !string.Equals(parameter.Key, "page", StringComparison.OrdinalIgnoreCase)));

                    context.Response.Redirect(
                        "/blog" + remainingQuery,
                        permanent: true);
                    return;
                }

                var redirectPath = path switch
                {
                    var value when string.Equals(value, "/index.html", StringComparison.OrdinalIgnoreCase) => "/",
                    var value when string.Equals(value, "/DynamicsCRM/Implementation", StringComparison.OrdinalIgnoreCase) => "/dynamics-365-crm-services/Implementation",
                    var value when string.Equals(value, "/DynamicsCRM/Customization", StringComparison.OrdinalIgnoreCase) => "/dynamics-365-crm-services/Customization",
                    _ => null
                };

                if (redirectPath != null)
                {
                    context.Response.Redirect(
                        redirectPath + context.Request.QueryString,
                        permanent: true);
                    return;
                }

                await next();
            });

            app.UseResponseCompression();
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = context =>
                {
                    context.Context.Response.Headers["Cache-Control"] = "public,max-age=604800";
                }
            });

            app.UseRouting();

            // ⭐⭐⭐ ADD THIS LINE (VERY IMPORTANT POSITION)
            app.UseCors("AllowAll");

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "project-management-solutions",
                    pattern: "project-management-solutions",
                    defaults: new { controller = "Home", action = "ProjectManagementSolutions" });

                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });
        }
    }
}
