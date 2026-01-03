using System;
using System.Linq;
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
        
        return MapToUserProfileDto(user);
    }

    /// <summary>
    /// 更新用户资料信息
    /// </summary>
    public virtual async Task<UserProfileDto> UpdateUserProfileAsync(Guid userId, UpdateUserProfileInput input)
    {
        // 验证用户是否存在
        var user = await UserRepository.FindAsync(userId) ?? throw new UserFriendlyException($"用户 {userId} 不存在");

        // 更新标准字段（如果提供）
        if (input.Name != null)
        {
            user.Name = input.Name;
        }

        if (input.Surname != null)
        {
            user.Surname = input.Surname;
        }

        if (input.PhoneNumber != null)
        {
            // 验证手机号码格式
            var phoneNumberResult = await UserManager.SetPhoneNumberAsync(user, input.PhoneNumber);
            if (!phoneNumberResult.Succeeded)
            {
                throw new UserFriendlyException($"手机号码格式不正确：{string.Join(", ", phoneNumberResult.Errors.Select(e => e.Description))}");
            }
        }

        // 更新扩展属性
        UpdateExtraProperties(user, input);

        // 保存更改
        var updateResult = await UserManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            throw new UserFriendlyException($"更新用户资料失败：{string.Join(", ", updateResult.Errors.Select(e => e.Description))}");
        }

        await CurrentUnitOfWork!.SaveChangesAsync();

        return MapToUserProfileDto(user);
    }

    /// <summary>
    /// 更新用户扩展属性
    /// 说明：null 表示不更新该字段，空字符串表示清空该字段，有值表示更新该字段
    /// </summary>
    protected virtual void UpdateExtraProperties(Volo.Abp.Identity.IdentityUser user, UpdateUserProfileInput input)
    {
        // 昵称
        if (input.NickName != null)
        {
            if (string.IsNullOrWhiteSpace(input.NickName))
            {
                user.ExtraProperties.Remove("NickName");
            }
            else
            {
                user.ExtraProperties["NickName"] = input.NickName;
            }
        }

        // 个人简介
        if (input.Bio != null)
        {
            if (string.IsNullOrWhiteSpace(input.Bio))
            {
                user.ExtraProperties.Remove("Bio");
            }
            else
            {
                user.ExtraProperties["Bio"] = input.Bio;
            }
        }

        // 性别
        if (input.Gender != null)
        {
            if (string.IsNullOrWhiteSpace(input.Gender))
            {
                user.ExtraProperties.Remove("Gender");
            }
            else
            {
                // 验证性别值
                var validGenders = new[] { "Male", "Female", "Other" };
                if (!validGenders.Contains(input.Gender, StringComparer.OrdinalIgnoreCase))
                {
                    throw new UserFriendlyException($"性别值无效，必须是：{string.Join(", ", validGenders)}");
                }
                user.ExtraProperties["Gender"] = input.Gender;
            }
        }

        // 生日
        if (input.BirthDate.HasValue)
        {
            // 验证生日不能是未来日期
            if (input.BirthDate.Value > DateTime.UtcNow)
            {
                throw new UserFriendlyException("生日不能是未来日期");
            }
            user.ExtraProperties["BirthDate"] = input.BirthDate.Value.ToString("yyyy-MM-dd");
        }

        // 地址
        if (input.Address != null)
        {
            if (string.IsNullOrWhiteSpace(input.Address))
            {
                user.ExtraProperties.Remove("Address");
            }
            else
            {
                user.ExtraProperties["Address"] = input.Address;
            }
        }

        // 城市
        if (input.City != null)
        {
            if (string.IsNullOrWhiteSpace(input.City))
            {
                user.ExtraProperties.Remove("City");
            }
            else
            {
                user.ExtraProperties["City"] = input.City;
            }
        }

        // 省份
        if (input.Province != null)
        {
            if (string.IsNullOrWhiteSpace(input.Province))
            {
                user.ExtraProperties.Remove("Province");
            }
            else
            {
                user.ExtraProperties["Province"] = input.Province;
            }
        }

        // 国家
        if (input.Country != null)
        {
            if (string.IsNullOrWhiteSpace(input.Country))
            {
                user.ExtraProperties.Remove("Country");
            }
            else
            {
                user.ExtraProperties["Country"] = input.Country;
            }
        }

        // 邮政编码
        if (input.ZipCode != null)
        {
            if (string.IsNullOrWhiteSpace(input.ZipCode))
            {
                user.ExtraProperties.Remove("ZipCode");
            }
            else
            {
                user.ExtraProperties["ZipCode"] = input.ZipCode;
            }
        }
    }

    /// <summary>
    /// 将 IdentityUser 映射到 UserProfileDto
    /// </summary>
    protected virtual UserProfileDto MapToUserProfileDto(Volo.Abp.Identity.IdentityUser user)
    {
        var relativePath = user.ExtraProperties.TryGetValue(AvatarExtensionPropertyKey, out object? avatarValue) 
            ? avatarValue?.ToString() 
            : null;

        // 返回完整URL给前端
        var fullAvatarUrl = !string.IsNullOrEmpty(relativePath) ? GetFullAvatarUrl(relativePath) : null;

        // 解析生日
        DateTime? birthDate = null;
        if (user.ExtraProperties.TryGetValue("BirthDate", out object? birthDateValue) && birthDateValue != null)
        {
            if (DateTime.TryParse(birthDateValue.ToString(), out var parsedDate))
            {
                birthDate = parsedDate;
            }
        }

        return new UserProfileDto
        {
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            AvatarUrl = fullAvatarUrl,
            NickName = user.ExtraProperties.TryGetValue("NickName", out object? nickNameValue) ? nickNameValue?.ToString() : null,
            Bio = user.ExtraProperties.TryGetValue("Bio", out object? bioValue) ? bioValue?.ToString() : null,
            Gender = user.ExtraProperties.TryGetValue("Gender", out object? genderValue) ? genderValue?.ToString() : null,
            BirthDate = birthDate,
            Address = user.ExtraProperties.TryGetValue("Address", out object? addressValue) ? addressValue?.ToString() : null,
            City = user.ExtraProperties.TryGetValue("City", out object? cityValue) ? cityValue?.ToString() : null,
            Province = user.ExtraProperties.TryGetValue("Province", out object? provinceValue) ? provinceValue?.ToString() : null,
            Country = user.ExtraProperties.TryGetValue("Country", out object? countryValue) ? countryValue?.ToString() : null,
            ZipCode = user.ExtraProperties.TryGetValue("ZipCode", out object? zipCodeValue) ? zipCodeValue?.ToString() : null,
            IsActive = user.IsActive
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

