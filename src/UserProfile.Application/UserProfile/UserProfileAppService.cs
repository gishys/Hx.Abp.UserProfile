using Microsoft.AspNetCore.Http;
using UserProfile.UserProfile.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.BlobStoring;
using Volo.Abp.Identity;
using Volo.Abp.Validation;

namespace UserProfile.UserProfile;

/// <summary>
/// 用户资料应用服务
/// </summary>
public class UserProfileAppService(
    IBlobContainerFactory blobContainerFactory,
    IdentityUserManager userManager,
    IIdentityUserRepository userRepository,
    IHttpContextAccessor httpContextAccessor) : ApplicationService, IUserProfileAppService
{
    protected IBlobContainer AvatarBlobContainer { get; } = blobContainerFactory.Create(AvatarContainerName);
    protected IdentityUserManager UserManager { get; } = userManager;
    protected IIdentityUserRepository UserRepository { get; } = userRepository;
    protected IHttpContextAccessor HttpContextAccessor { get; } = httpContextAccessor;

    private const string AvatarExtensionPropertyKey = "AvatarUrl";
    private const string AvatarContainerName = "avatars";
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp"];
    private const long MaxFileSize = 5 * 1024 * 1024; // 5MB

    /// <summary>
    /// 上传用户头像
    /// </summary>
    [DisableValidation] // 禁用自动验证，因为 UploadAvatarInput.FileStream (Stream) 的验证会导致 ReadTimeout 异常，文件验证已在 ValidateImageFile 方法中手动处理
    public virtual async Task<UserProfileDto> UploadAvatarAsync(Guid userId, UploadAvatarInput input)
    {
        // 验证用户是否存在
        // 使用 FindAsync 而不是 GetAsync，FindAsync 不会抛出异常，而是返回 null
        var user = await UserRepository.FindAsync(userId) ?? throw new UserFriendlyException($"用户 {userId} 不存在");

        // 验证文件
        ValidateImageFile(input);

        // 生成唯一文件名
        var fileExtension = Path.GetExtension(input.FileName).ToLowerInvariant();
        var fileName = $"{userId}_{GuidGenerator.Create()}{fileExtension}";
        var blobName = fileName;

        // 删除旧头像（如果存在）
        var oldAvatarUrl = user.ExtraProperties.TryGetValue(AvatarExtensionPropertyKey, out object? value) 
            ? value?.ToString() 
            : null;
        if (!string.IsNullOrEmpty(oldAvatarUrl))
        {
            try
            {
                var oldBlobName = ExtractBlobNameFromUrl(oldAvatarUrl);
                if (!string.IsNullOrEmpty(oldBlobName))
                {
                    await AvatarBlobContainer.DeleteAsync(oldBlobName);
                }
            }
            catch
            {
                // 忽略删除旧文件时的错误
            }
        }

        // 保存新头像
        await AvatarBlobContainer.SaveAsync(blobName, input.FileStream, overrideExisting: true);

        // 生成头像URL（相对路径，保存到数据库）
        var relativePath = $"/api/user-profile/avatars/{blobName}";

        // 更新用户扩展属性（保存相对路径，便于迁移和配置）
        user.ExtraProperties[AvatarExtensionPropertyKey] = relativePath;
        await UserManager.UpdateAsync(user);
        await CurrentUnitOfWork!.SaveChangesAsync();

        // 返回完整URL给前端
        var fullAvatarUrl = GetFullAvatarUrl(relativePath);

        return new UserProfileDto
        {
            UserId = userId,
            AvatarUrl = fullAvatarUrl
        };
    }

    /// <summary>
    /// 获取用户资料信息
    /// </summary>
    public virtual async Task<UserProfileDto> GetUserProfileAsync(Guid userId)
    {
        // 使用 FindAsync 而不是 GetAsync，FindAsync 不会抛出异常，而是返回 null
        // 如果需要绕过数据过滤器（如软删除），可以使用 DataFilter.Disable<ISoftDelete>()
        var user = await UserRepository.FindAsync(userId) ?? throw new UserFriendlyException($"用户 {userId} 不存在");
        var relativePath = user.ExtraProperties.TryGetValue(AvatarExtensionPropertyKey, out object? value) 
            ? value?.ToString() 
            : null;

        // 返回完整URL给前端
        var fullAvatarUrl = !string.IsNullOrEmpty(relativePath) ? GetFullAvatarUrl(relativePath) : null;

        return new UserProfileDto
        {
            UserId = userId,
            AvatarUrl = fullAvatarUrl
        };
    }

    /// <summary>
    /// 删除用户头像
    /// </summary>
    public virtual async Task DeleteAvatarAsync(Guid userId)
    {
        var user = await UserRepository.FindAsync(userId) ?? throw new UserFriendlyException($"用户 {userId} 不存在");
        var avatarUrl = user.ExtraProperties.TryGetValue(AvatarExtensionPropertyKey, out object? value) 
            ? value?.ToString() 
            : null;

        if (!string.IsNullOrEmpty(avatarUrl))
        {
            try
            {
                var blobName = ExtractBlobNameFromUrl(avatarUrl);
                if (!string.IsNullOrEmpty(blobName))
                {
                    await AvatarBlobContainer.DeleteAsync(blobName);
                }
            }
            catch
            {
                // 忽略删除文件时的错误
            }

            // 清除用户扩展属性中的头像URL
            user.ExtraProperties.Remove(AvatarExtensionPropertyKey);
            await UserManager.UpdateAsync(user);
            await CurrentUnitOfWork!.SaveChangesAsync();
        }
    }

    /// <summary>
    /// 验证图片文件
    /// </summary>
    protected virtual void ValidateImageFile(UploadAvatarInput input)
    {
        if (input == null || input.FileStream == null || input.FileSize == 0)
        {
            throw new UserFriendlyException("请选择要上传的文件");
        }

        if (input.FileSize > MaxFileSize)
        {
            throw new UserFriendlyException($"文件大小不能超过 {MaxFileSize / 1024 / 1024}MB");
        }

        var fileExtension = Path.GetExtension(input.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(fileExtension) || !Array.Exists(AllowedImageExtensions, ext => ext == fileExtension))
        {
            throw new UserFriendlyException($"不支持的文件格式。支持的格式：{string.Join(", ", AllowedImageExtensions)}");
        }

        // 验证文件内容类型
        if (!string.IsNullOrEmpty(input.ContentType) && !input.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException("文件必须是图片格式");
        }
    }

    /// <summary>
    /// 从URL中提取Blob名称
    /// </summary>
    protected virtual string? ExtractBlobNameFromUrl(string url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return null;
        }

        // 从URL中提取文件名，支持完整URL和相对路径
        // 例如：https://example.com/api/user-profile/avatars/{blobName} 或 /api/user-profile/avatars/{blobName}
        var lastSlashIndex = url.LastIndexOf('/');
        if (lastSlashIndex >= 0 && lastSlashIndex < url.Length - 1)
        {
            return url[(lastSlashIndex + 1)..];
        }

        return null;
    }

    /// <summary>
    /// 获取完整的头像URL
    /// </summary>
    /// <param name="relativePath">相对路径，例如：/api/user-profile/avatars/{blobName}</param>
    /// <returns>完整的URL，例如：https://example.com/api/user-profile/avatars/{blobName}</returns>
    protected virtual string GetFullAvatarUrl(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath))
        {
            return string.Empty;
        }

        // 如果已经是完整URL，直接返回
        if (relativePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            relativePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return relativePath;
        }

        // 从HTTP上下文中获取基础URL
        var httpContext = HttpContextAccessor.HttpContext;
        if (httpContext != null)
        {
            var request = httpContext.Request;
            var baseUrl = $"{request.Scheme}://{request.Host}";
            return $"{baseUrl}{relativePath}";
        }

        // 如果没有HTTP上下文（例如后台任务），返回相对路径
        return relativePath;
    }
}

