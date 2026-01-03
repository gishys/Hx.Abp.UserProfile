using Microsoft.AspNetCore.Cors;
using Microsoft.IdentityModel.Tokens;
using UserProfile.UserProfile;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.Settings;
using Volo.Abp.Swashbuckle;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;

namespace UserProfile;

/// <summary>
/// Host 模块
/// </summary>
[DependsOn(
    typeof(UserProfileHttpApiModule),
    typeof(UserProfileApplicationModule),
    typeof(AbpIdentityHttpApiModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpBlobStoringModule),
    typeof(AbpBlobStoringFileSystemModule),
    typeof(AbpLocalizationModule),
    typeof(AbpSettingsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpPermissionManagementDomainModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule),
    typeof(AbpTenantManagementHttpApiModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpFeatureManagementEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpAutofacModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpAspNetCoreSerilogModule)
)]
public class UserProfileHostModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        _ = context.Services.GetHostingEnvironment();

        ConfigureConventionalControllers();
        ConfigureLocalization();
        ConfigureSettings();
        ConfigureMultiTenancy();
        ConfigureAuthentication(context, configuration);
        ConfigureDbContext();
        ConfigureBlobStoring(context, configuration);
        ConfigureSwagger(context, configuration);
        ConfigureCors(context, configuration);
    }

    private void ConfigureConventionalControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(UserProfileHttpApiModule).Assembly);
        });
    }

    private void ConfigureLocalization()
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("zh-Hans", "zh-Hans", "简体中文"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });
    }

    private void ConfigureSettings()
    {
        Configure<AbpSettingOptions>(options =>
        {
            options.ValueProviders.Add<DefaultValueSettingValueProvider>();
            options.ValueProviders.Add<ConfigurationSettingValueProvider>();
            options.ValueProviders.Add<GlobalSettingValueProvider>();
            options.ValueProviders.Add<TenantSettingValueProvider>();
            options.ValueProviders.Add<UserSettingValueProvider>();
        });
    }

    private void ConfigureMultiTenancy()
    {
        // 启用多租户功能
        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = true;
        });
    }

    private static void ConfigureAuthentication(ServiceConfigurationContext context, IConfiguration configuration)
    {
        // 配置 JWT Bearer 认证
        // 如果使用外部认证服务器，请配置 Authority
        // 如果使用本地认证，可以配置本地密钥
        context.Services.AddAuthentication("Bearer")
            .AddJwtBearer("Bearer", options =>
            {
                var authority = configuration["AuthServer:Authority"];
                if (!string.IsNullOrEmpty(authority))
                {
                    options.Authority = authority;
                    options.RequireHttpsMetadata = Convert.ToBoolean(configuration["AuthServer:RequireHttpsMetadata"] ?? "false");
                    options.Audience = configuration["AuthServer:Audience"] ?? "UserProfile";
                }
                else
                {
                    // 如果没有配置外部认证服务器，使用本地密钥（仅用于开发测试）
                    // 生产环境应该使用外部认证服务器
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        ValidateLifetime = false,
                        ValidateIssuerSigningKey = false,
                        RequireExpirationTime = false,
                        RequireSignedTokens = false
                    };
                }
            });
    }

    private void ConfigureDbContext()
    {
        Configure<AbpDbContextOptions>(options =>
        {
            options.UseNpgsql();
        });
    }

    private void ConfigureBlobStoring(ServiceConfigurationContext _, IConfiguration configuration)
    {
        // 配置 Blob 存储提供程序 - 在 Host 层配置基础设施相关设置
        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.Configure("avatars", container =>
            {
                // 配置文件系统存储提供程序
                container.UseFileSystem(fileSystem =>
                {
                    // 从配置文件读取路径，如果没有配置则使用默认路径
                    var basePath = configuration["BlobStoring:Avatars:BasePath"]
                        ?? configuration["BlobStoring:Default:FileSystem:BasePath"]
                        ?? Path.Combine(Directory.GetCurrentDirectory(), "Storage", "Avatars");

                    fileSystem.BasePath = basePath;

                    // 确保目录存在
                    if (!Directory.Exists(basePath))
                    {
                        Directory.CreateDirectory(basePath);
                    }
                });
            });
        });
    }

    private static void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration _)
    {
        context.Services.AddAbpSwaggerGen(
            options =>
            {
                options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "UserProfile API", Version = "v1" });
                options.DocInclusionPredicate((docName, description) => true);
                options.CustomSchemaIds(type => type.FullName);
            }
        );
    }

    private static void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder
                    .WithOrigins(
                        configuration["App:CorsOrigins"]?
                            .Split(",", StringSplitOptions.RemoveEmptyEntries)
                            .Select(o => o.TrimEnd('/'))
                            .ToArray() ?? []
                    )
                    .WithAbpExposedHeaders()
                    .SetIsOriginAllowedToAllowWildcardSubdomains()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });
    }
    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        //app.UseAbpRequestLocalization();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSwagger();
        app.UseAbpSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "UserProfile API");
        });
        app.UseConfiguredEndpoints();
    }

    public override async Task OnPostApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // 设置默认租户上下文，确保在保存静态数据时不会出现空引用异常
        // 使用 null 表示宿主租户（Host Tenant），这是多租户系统中的默认租户
        var currentTenant = context.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using (currentTenant.Change(null))
        {
            // 确保所有静态数据保存操作都在正确的租户上下文中执行
            await base.OnPostApplicationInitializationAsync(context);
        }
    }
}

