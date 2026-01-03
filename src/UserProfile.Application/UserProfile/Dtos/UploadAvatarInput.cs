using System.ComponentModel.DataAnnotations;

namespace UserProfile.UserProfile.Dtos;

/// <summary>
/// 上传头像输入DTO
/// </summary>
public class UploadAvatarInput
{
    /// <summary>
    /// 文件流
    /// 注意：不使用 [Required] 特性，因为 Stream 类型在 ABP 验证框架中会导致 ReadTimeout 异常
    /// 文件验证已在 UserProfileAppService.ValidateImageFile 方法中手动处理
    /// </summary>
    public Stream FileStream { get; set; } = null!;

    /// <summary>
    /// 文件名
    /// </summary>
    [Required]
    public string FileName { get; set; } = null!;

    /// <summary>
    /// 文件大小（字节）
    /// </summary>
    [Required]
    public long FileSize { get; set; }

    /// <summary>
    /// 内容类型
    /// </summary>
    public string? ContentType { get; set; }
}
