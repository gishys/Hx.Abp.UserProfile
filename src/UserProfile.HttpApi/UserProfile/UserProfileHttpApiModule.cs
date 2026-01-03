using Volo.Abp.Modularity;

namespace UserProfile.UserProfile;

/// <summary>
/// 用户资料HttpApi模块
/// </summary>
[DependsOn(
    typeof(UserProfileApplicationModule)
)]
public class UserProfileHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // 配置服务
    }
}

