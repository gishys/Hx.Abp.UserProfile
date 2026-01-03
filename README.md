# UserProfile 用户资料管理模块

[![.NET](https://img.shields.io/badge/.NET-8.0-purple.svg)](https://dotnet.microsoft.com/)
[![ABP Framework](https://img.shields.io/badge/ABP%20Framework-8.1.1-blue.svg)](https://abp.io/)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

基于 ABP Framework 8.1.1 开发的用户头像上传和管理模块，提供完整的用户资料管理功能。

## 📋 目录

- [功能特性](#功能特性)
- [项目结构](#项目结构)
- [快速开始](#快速开始)
- [配置说明](#配置说明)
- [API 文档](#api-文档)
- [开发指南](#开发指南)
- [NuGet 包发布](#nuget-包发布)
- [技术栈](#技术栈)
- [许可证](#许可证)

## ✨ 功能特性

- ✅ **头像上传**：支持多种图片格式（JPG、PNG、GIF、BMP、WebP）
- ✅ **头像管理**：获取、删除用户头像
- ✅ **文件验证**：自动验证文件格式和大小（最大 5MB）
- ✅ **Blob 存储**：使用 ABP Blob 存储抽象，支持多种存储提供程序
- ✅ **完整 URL**：自动生成完整的头像访问 URL
- ✅ **多租户支持**：完全支持 ABP 多租户功能
- ✅ **RESTful API**：提供标准的 REST API 接口
- ✅ **Swagger 文档**：自动生成 API 文档

## 📁 项目结构

```
UserProfile/
├── .github/
│   └── workflows/          # GitHub Actions 工作流
│       └── nuget-publish.yml
├── src/
│   ├── UserProfile.Application/    # 应用层
│   │   ├── UserProfile/
│   │   │   ├── Dtos/              # 数据传输对象
│   │   │   ├── IUserProfileAppService.cs
│   │   │   └── UserProfileAppService.cs
│   │   └── UserProfile.Application.csproj
│   ├── UserProfile.HttpApi/       # HTTP API 层
│   │   ├── Controllers/
│   │   │   └── UserProfileController.cs
│   │   └── UserProfile.HttpApi.csproj
│   └── UserProfile.Host/          # 宿主项目
│       ├── Program.cs
│       ├── UserProfileHostModule.cs
│       └── appsettings.json
├── common.props                     # 公共项目属性
└── README.md                        # 本文档
```

## 🚀 快速开始

### 前置要求

- .NET 8.0 SDK 或更高版本
- PostgreSQL 数据库（或其他 ABP 支持的数据库）
- Visual Studio 2022 / Rider / VS Code

### 安装步骤

1. **克隆仓库**

```bash
git clone https://github.com/yourusername/UserProfile.git
cd UserProfile
```

2. **配置数据库连接**

编辑 `src/UserProfile.Host/appsettings.json`：

```json
{
  "ConnectionStrings": {
    "Default": "User ID=your_user;Password=your_password;Host=localhost;Port=5432;Database=UserProfileDb;Timezone=UTC;"
  }
}
```

3. **配置 Blob 存储**

编辑 `src/UserProfile.Host/appsettings.json`：

```json
{
  "BlobStoring": {
    "Avatars": {
      "BasePath": "D:\\Storage\\Avatars"
    }
  }
}
```

4. **运行数据库迁移**

```bash
cd src/UserProfile.Host
dotnet ef database update
```

5. **启动项目**

```bash
dotnet run
```

6. **访问 Swagger UI**

打开浏览器访问：`https://localhost:44300/swagger`

## ⚙️ 配置说明

### Blob 存储配置

项目使用 ABP Blob 存储抽象层，支持多种存储提供程序：

#### 文件系统存储（默认）

```json
{
  "BlobStoring": {
    "Avatars": {
      "BasePath": "D:\\Storage\\Avatars"
    }
  }
}
```

#### Azure Blob 存储

在 `UserProfileHostModule.cs` 中配置：

```csharp
container.UseAzure(azure =>
{
    azure.ConnectionString = configuration["BlobStoring:Avatars:ConnectionString"];
    azure.ContainerName = configuration["BlobStoring:Avatars:ContainerName"];
});
```

#### AWS S3 存储

```csharp
container.UseAwsS3(aws =>
{
    aws.AccessKeyId = configuration["BlobStoring:Avatars:AccessKeyId"];
    aws.SecretAccessKey = configuration["BlobStoring:Avatars:SecretAccessKey"];
    aws.Region = configuration["BlobStoring:Avatars:Region"];
    aws.ContainerName = configuration["BlobStoring:Avatars:ContainerName"];
});
```

### 多租户配置

项目已启用多租户功能，如需禁用，在 `UserProfileHostModule.cs` 中修改：

```csharp
Configure<AbpMultiTenancyOptions>(options =>
{
    options.IsEnabled = false; // 禁用多租户
});
```

### 日志配置

项目使用 Serilog 进行日志记录，日志文件保存在 `Logs/logs.txt`。

## 📚 API 文档

### 上传用户头像

```http
POST /api/user-profile/users/{userId}/avatar
Content-Type: multipart/form-data

file: [图片文件]
```

**请求参数：**

- `userId` (路径参数): 用户 GUID
- `file` (表单数据): 图片文件

**响应示例：**

```json
{
  "userId": "80b7614e-eda2-adae-2d7a-3a1e8ef1632d",
  "avatarUrl": "https://localhost:44300/api/user-profile/avatars/80b7614e-eda2-adae-2d7a-3a1e8ef1632d_xxx.jpg"
}
```

**文件限制：**

- 支持格式：`.jpg`, `.jpeg`, `.png`, `.gif`, `.bmp`, `.webp`
- 最大大小：5MB

### 获取用户资料

```http
GET /api/user-profile/users/{userId}
```

**响应示例：**

```json
{
  "userId": "80b7614e-eda2-adae-2d7a-3a1e8ef1632d",
  "avatarUrl": "https://localhost:44300/api/user-profile/avatars/80b7614e-eda2-adae-2d7a-3a1e8ef1632d_xxx.jpg"
}
```

### 删除用户头像

```http
DELETE /api/user-profile/users/{userId}/avatar
```

### 获取头像文件

```http
GET /api/user-profile/avatars/{blobName}
```

**说明：** 此端点允许匿名访问，返回图片文件的二进制流。

## 💻 开发指南

### 项目架构

项目采用 ABP Framework 的分层架构：

- **Application 层**：包含业务逻辑和应用服务
- **HttpApi 层**：包含 HTTP API 控制器
- **Host 层**：应用程序入口，配置基础设施

### 添加新功能

1. **在 Application 层定义接口**

```csharp
// IUserProfileAppService.cs
Task<CustomDto> CustomMethodAsync(Guid userId);
```

2. **实现应用服务**

```csharp
// UserProfileAppService.cs
public virtual async Task<CustomDto> CustomMethodAsync(Guid userId)
{
    // 实现逻辑
}
```

3. **在 HttpApi 层添加控制器方法**

```csharp
// UserProfileController.cs
[HttpGet]
[Route("users/{userId}/custom")]
public Task<CustomDto> CustomMethodAsync(Guid userId)
{
    return UserProfileAppService.CustomMethodAsync(userId);
}
```

### 运行测试

```bash
# 运行所有测试
dotnet test

# 运行特定项目测试
dotnet test src/UserProfile.Tests
```

## 📦 NuGet 包发布

项目支持通过 GitHub Actions 自动发布 NuGet 包。

### 发布流程

1. **配置 GitHub Secret**

   - 在 GitHub 仓库设置中添加 `NUGET_API_KEY`
   - 获取 API Key：https://www.nuget.org/account/apikeys

2. **创建 Release**

   - 在 GitHub 上创建新的 Release
   - 标签格式：`v1.0.0`（工作流会自动提取版本号）

3. **自动发布**
   - 工作流会自动构建、打包并发布到 NuGet.org

### 手动发布

```bash
# 构建项目
dotnet build -c Release

# 打包
dotnet pack src/UserProfile.Application/UserProfile.Application.csproj -c Release

# 发布到 NuGet
dotnet nuget push src/UserProfile.Application/bin/Release/*.nupkg --source https://api.nuget.org/v3/index.json --api-key YOUR_API_KEY
```

### 安装 NuGet 包

```bash
# 安装 Application 包
dotnet add package UserProfile.Application

# 安装 HttpApi 包
dotnet add package UserProfile.HttpApi
```

## 🛠️ 技术栈

- **.NET 8.0** - 开发框架
- **ABP Framework 8.1.1** - 应用框架
- **PostgreSQL** - 数据库（支持其他数据库）
- **Serilog** - 日志记录
- **Swagger/OpenAPI** - API 文档
- **AutoMapper** - 对象映射

## 📝 注意事项

### 文件验证

- 文件验证已在应用服务中手动处理，避免 ABP 验证框架访问 Stream 属性导致的异常
- 使用 `[DisableValidation]` 特性禁用自动验证

### 多租户支持

- 项目已配置多租户支持
- 在应用初始化时自动设置默认租户上下文，避免启动时的空引用异常

### URL 生成

- 数据库中保存相对路径，便于迁移
- API 返回完整 URL，前端可直接使用
- 支持从 HTTP 上下文自动生成完整 URL

## 🤝 贡献

欢迎提交 Issue 和 Pull Request！

1. Fork 本仓库
2. 创建特性分支 (`git checkout -b feature/AmazingFeature`)
3. 提交更改 (`git commit -m 'Add some AmazingFeature'`)
4. 推送到分支 (`git push origin feature/AmazingFeature`)
5. 开启 Pull Request

## 📄 许可证

本项目采用 MIT 许可证 - 查看 [LICENSE](LICENSE) 文件了解详情。

## 📞 联系方式

如有问题或建议，请通过以下方式联系：

- 提交 [Issue](https://github.com/yourusername/UserProfile/issues)
- 发送邮件至：your-email@example.com

## 🙏 致谢

- [ABP Framework](https://abp.io/) - 优秀的应用框架
- 所有贡献者和使用者

---

**⭐ 如果这个项目对你有帮助，请给个 Star！**
