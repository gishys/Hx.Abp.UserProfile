using Volo.Abp.AutoMapper;
using Volo.Abp.BlobStoring;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;

namespace UserProfile.UserProfile;

/// <summary>
/// 用户资料应用模块
/// </summary>
[DependsOn(
    typeof(AbpIdentityApplicationModule),
    typeof(AbpBlobStoringModule)
)]
public class UserProfileApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<UserProfileApplicationModule>();
        });


        // 配置头像 Blob 容器
        // 注意：应用层只声明容器，不配置具体的存储提供程序
        // 存储提供程序的具体实现（如文件系统路径）应在 Host 层配置
        // 这样应用层不依赖具体的存储实现，可以灵活切换存储方式（文件系统、Azure、AWS等）
        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.Configure("avatars", container =>
            {
                // 容器配置可以在这里添加业务相关的设置
                // 例如：命名策略、访问策略等
                // 但不配置存储提供程序（UseFileSystem、UseAzure等），这些应在 Host 层配置
            });
        });
    }
}

