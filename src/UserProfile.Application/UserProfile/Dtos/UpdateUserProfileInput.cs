using System;
using System.ComponentModel.DataAnnotations;

namespace UserProfile.UserProfile.Dtos;

/// <summary>
/// 更新用户资料输入DTO
/// </summary>
public class UpdateUserProfileInput
{
    /// <summary>
    /// 姓名
    /// </summary>
    [StringLength(64)]
    public string? Name { get; set; }

    /// <summary>
    /// 姓氏
    /// </summary>
    [StringLength(64)]
    public string? Surname { get; set; }

    /// <summary>
    /// 手机号码
    /// </summary>
    [StringLength(16)]
    [Phone]
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// 昵称/显示名称
    /// </summary>
    [StringLength(64)]
    public string? NickName { get; set; }

    /// <summary>
    /// 个人简介
    /// </summary>
    [StringLength(500)]
    public string? Bio { get; set; }

    /// <summary>
    /// 性别（Male, Female, Other）
    /// </summary>
    [StringLength(20)]
    public string? Gender { get; set; }

    /// <summary>
    /// 生日
    /// </summary>
    public DateTime? BirthDate { get; set; }

    /// <summary>
    /// 地址
    /// </summary>
    [StringLength(200)]
    public string? Address { get; set; }

    /// <summary>
    /// 城市
    /// </summary>
    [StringLength(50)]
    public string? City { get; set; }

    /// <summary>
    /// 省份/州
    /// </summary>
    [StringLength(50)]
    public string? Province { get; set; }

    /// <summary>
    /// 国家
    /// </summary>
    [StringLength(50)]
    public string? Country { get; set; }

    /// <summary>
    /// 邮政编码
    /// </summary>
    [StringLength(20)]
    public string? ZipCode { get; set; }
}

