using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UserProfile.UserProfile;
using UserProfile.UserProfile.Dtos;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.BlobStoring;

namespace UserProfile.Controllers;

/// <summary>
/// 用户资料控制器
/// 提供用户头像上传、查询和删除功能
/// </summary>
[RemoteService(Name = "UserProfile")]
[Area("user-profile")]
[ControllerName("UserProfile")]
[Route("api/user-profile")]
[Authorize]
public class UserProfileController(
    IUserProfileAppService userProfileAppService,
    IBlobContainerFactory blobContainerFactory) : AbpControllerBase
{
    protected IUserProfileAppService UserProfileAppService { get; } = userProfileAppService;

    protected IBlobContainer AvatarBlobContainer { get; } = blobContainerFactory.Create("avatars");

    /// <summary>
    /// 上传用户头像
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <param name="file">头像图片文件</param>
    /// <returns>用户资料信息</returns>
    [HttpPost]
    [Route("users/{userId}/avatar")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<UserProfileDto> UploadAvatarAsync(Guid userId, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException("请选择要上传的文件");
        }

        var input = new UploadAvatarInput
        {
            FileStream = file.OpenReadStream(),
            FileName = file.FileName,
            FileSize = file.Length,
            ContentType = file.ContentType
        };

        try
        {
            return await UserProfileAppService.UploadAvatarAsync(userId, input);
        }
        finally
        {
            input.FileStream?.Dispose();
        }
    }

    /// <summary>
    /// 获取用户资料信息
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <returns>用户资料信息</returns>
    [HttpGet]
    [Route("users/{userId}")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(404)]
    public Task<UserProfileDto> GetUserProfileAsync(Guid userId)
    {
        return UserProfileAppService.GetUserProfileAsync(userId);
    }

    /// <summary>
    /// 删除用户头像
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <returns>无返回值</returns>
    [HttpDelete]
    [Route("users/{userId}/avatar")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public Task DeleteAvatarAsync(Guid userId)
    {
        return UserProfileAppService.DeleteAvatarAsync(userId);
    }

    /// <summary>
    /// 更新用户资料信息
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <param name="input">更新用户资料输入</param>
    /// <returns>更新后的用户资料信息</returns>
    [HttpPut]
    [Route("users/{userId}")]
    [ProducesResponseType(typeof(UserProfileDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public Task<UserProfileDto> UpdateUserProfileAsync(Guid userId, [FromBody] UpdateUserProfileInput input)
    {
        return UserProfileAppService.UpdateUserProfileAsync(userId, input);
    }

    /// <summary>
    /// 获取头像文件
    /// </summary>
    /// <param name="blobName">Blob名称（文件名）</param>
    /// <returns>头像文件流</returns>
    [HttpGet]
    [Route("avatars/{blobName}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(FileResult), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetAvatarAsync(string blobName)
    {
        if (string.IsNullOrEmpty(blobName))
        {
            return NotFound();
        }

        try
        {
            var blob = await AvatarBlobContainer.GetAsync(blobName);
            if (blob == null)
            {
                return NotFound();
            }

            var contentType = GetContentType(blobName);
            return File(blob, contentType);
        }
        catch
        {
            return NotFound();
        }
    }

    /// <summary>
    /// 根据文件扩展名获取Content-Type
    /// </summary>
    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }
}

