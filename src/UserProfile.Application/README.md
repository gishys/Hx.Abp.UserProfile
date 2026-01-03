# UserProfile.Application 用户资料应用层

## 功能说明

本模块扩展了 ABP vNext 的用户管理功能，提供用户头像上传和管理功能。

## 主要功能

1. **头像上传**：支持上传用户头像图片
2. **头像存储**：使用 ABP Blob 存储功能保存头像文件
3. **扩展属性**：将头像 URL 保存到用户的扩展属性中
4. **头像管理**：支持获取和删除用户头像

## 配置说明

### 1. 配置 Blob 存储

在 Host 项目的`appsettings.json`中配置 Blob 存储：

```json
{
  "BlobStoring": {
    "Default": {
      "FileSystem": {
        "BasePath": "D:\\Storage\\Avatars"
      }
    }
  }
}
```

**注意**：根据 ABP vNext 最佳实践，容器声明应在应用层（`UserProfileApplicationModule`），存储提供程序的具体实现应在 Host 层配置。

应用层只声明容器（不配置存储提供程序）：

```csharp
// 在 UserProfileApplicationModule 中
Configure<AbpBlobStoringOptions>(options =>
{
    options.Containers.Configure("avatars", container =>
    {
        // 只声明容器，不配置存储提供程序
    });
});
```

Host 层配置存储提供程序：

```csharp
// 在 Host 模块中
Configure<AbpBlobStoringOptions>(options =>
{
    options.Containers.Configure("avatars", container =>
    {
        container.UseFileSystem(fileSystem =>
        {
            fileSystem.BasePath = "D:\\Storage\\Avatars";
        });
    });
});
```

这样设计的好处：

- 应用层不依赖具体的存储实现，可以灵活切换存储方式（文件系统、Azure、AWS 等）
- 符合关注点分离原则：业务逻辑在应用层，基础设施配置在 Host 层

### 2. 在 Host 项目中引用模块

在 Host 项目的模块类中添加依赖：

```csharp
[DependsOn(
    // ... 其他依赖
    typeof(UserProfileApplicationModule),
    typeof(UserProfileHttpApiModule)
)]
public class YourHostModule : AbpModule
{
    // ...
}
```

## 使用说明

### 上传头像

通过 HTTP API 上传头像：

```
POST /api/user-profile/users/{userId}/avatar
Content-Type: multipart/form-data

file: [图片文件]
```

### 获取用户资料

```
GET /api/user-profile/users/{userId}
```

### 删除头像

```
DELETE /api/user-profile/users/{userId}/avatar
```

### 获取头像文件

```
GET /api/user-profile/avatars/{blobName}
```

## 文件限制

- 支持的文件格式：.jpg, .jpeg, .png, .gif, .bmp, .webp
- 最大文件大小：5MB
