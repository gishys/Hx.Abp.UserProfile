using UserProfile.UserProfile.Dtos;
using Volo.Abp.Application.Services;

namespace UserProfile.UserProfile;

/// <summary>
/// 用户资料应用服务接口
/// </summary>
public interface IUserProfileAppService : IApplicationService
{
    /// <summary>
    /// 上传用户头像
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <param name="input">上传头像输入</param>
    /// <returns>用户资料信息</returns>
    Task<UserProfileDto> UploadAvatarAsync(Guid userId, UploadAvatarInput input);

    /// <summary>
    /// 获取用户资料信息
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <returns>用户资料信息</returns>
    Task<UserProfileDto> GetUserProfileAsync(Guid userId);

    /// <summary>
    /// 删除用户头像
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <returns>无返回值</returns>
    Task DeleteAvatarAsync(Guid userId);

    /// <summary>
    /// 更新用户资料信息
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <param name="input">更新用户资料输入</param>
    /// <returns>更新后的用户资料信息</returns>
    Task<UserProfileDto> UpdateUserProfileAsync(Guid userId, UpdateUserProfileInput input);
}

