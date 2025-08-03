using UnityEngine;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System.IO;
using System.Linq;

public class AddressableRemoteConfigFixed
{
    // 配置GitHub Pages - 请修改这里的值
    private const string GITHUB_USERNAME = "YOUR_GITHUB_USERNAME"; // 修改为你的GitHub用户名
    private const string REPO_NAME = "AddressableTest"; // 修改为你的仓库名
    
    [MenuItem("Addressables/Fixed/Setup Remote Loading")]
    public static void SetupRemoteLoading()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("❌ Addressables Settings not found! Please create Addressables settings first.");
            Debug.LogError("   Go to Window > Asset Management > Addressables > Groups");
            Debug.LogError("   Click 'Create Addressables Settings' button");
            return;
        }

        // 检查GitHub配置
        if (GITHUB_USERNAME == "YOUR_GITHUB_USERNAME")
        {
            Debug.LogError("❌ Please configure GitHub username in AddressableRemoteConfigFixed.cs");
            Debug.LogError("   Change GITHUB_USERNAME constant to your actual GitHub username");
            return;
        }

        // 配置远程路径
        string remotePath = $"https://{GITHUB_USERNAME}.github.io/{REPO_NAME}";
        ConfigureRemotePaths(settings, remotePath);
        
        // 创建或配置Remote Group
        var remoteGroup = CreateRemoteGroup(settings);
        
        if (remoteGroup != null)
        {
            Debug.Log($"✅ Addressables configured for remote loading");
            Debug.Log($"🌐 Remote URL: {remotePath}");
            Debug.Log($"📋 Next steps:");
            Debug.Log($"   1. Move your assets to the 'Remote' group");
            Debug.Log($"   2. Build addressables: Addressables/Fixed > Build Remote Assets");
            Debug.Log($"   3. Upload to GitHub: Addressables/Fixed > Deploy to GitHub");
            
            EditorUtility.SetDirty(settings);
        }
        else
        {
            Debug.LogError("❌ Failed to create Remote group");
        }
    }
    
    private static void ConfigureRemotePaths(AddressableAssetSettings settings, string remotePath)
    {
        var profileSettings = settings.profileSettings;
        string profileId = profileSettings.GetProfileId("Default");
        
        if (string.IsNullOrEmpty(profileId))
        {
            Debug.LogError("❌ Default profile not found");
            return;
        }
        
        try
        {
            // 获取现有变量名
            var variableNames = profileSettings.GetVariableNames();
            
            // 确保RemoteBuildPath变量存在
            if (!variableNames.Contains("RemoteBuildPath"))
            {
                profileSettings.CreateValue("RemoteBuildPath", "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
                Debug.Log("📁 Created RemoteBuildPath variable");
            }
            
            // 确保RemoteLoadPath变量存在
            if (!variableNames.Contains("RemoteLoadPath"))
            {
                profileSettings.CreateValue("RemoteLoadPath", $"{remotePath}/[BuildTarget]");
                Debug.Log("🌐 Created RemoteLoadPath variable");
            }
            
            // 设置构建路径（本地）
            profileSettings.SetValue(profileId, "RemoteBuildPath", 
                "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
            
            // 设置加载路径（远程GitHub Pages）
            profileSettings.SetValue(profileId, "RemoteLoadPath", 
                $"{remotePath}/[BuildTarget]");
            
            Debug.Log($"📁 Build Path configured: [BuildPath]/[BuildTarget]");
            Debug.Log($"🌐 Load Path configured: {remotePath}/[BuildTarget]");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to configure paths: {e.Message}");
        }
    }
    
    private static AddressableAssetGroup CreateRemoteGroup(AddressableAssetSettings settings)
    {
        try
        {
            // 查找现有的Remote Group
            var remoteGroup = settings.FindGroup("Remote");
            if (remoteGroup != null)
            {
                Debug.Log("📦 Found existing 'Remote' group");
            }
            else
            {
                // 创建新的Remote Group
                Debug.Log("📦 Creating new 'Remote' group...");
                
                // 使用基本的Schema类型创建Group
                remoteGroup = settings.CreateGroup("Remote", false, false, true, null, 
                    typeof(BundledAssetGroupSchema), 
                    typeof(ContentUpdateGroupSchema));
                
                if (remoteGroup != null)
                {
                    Debug.Log("✅ Created new 'Remote' group successfully");
                }
                else
                {
                    Debug.LogError("❌ Failed to create Remote group");
                    return null;
                }
            }
            
            // 配置Group Schema
            ConfigureGroupSchema(remoteGroup, settings);
            
            return remoteGroup;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error creating Remote group: {e.Message}");
            return null;
        }
    }
    
    private static void ConfigureGroupSchema(AddressableAssetGroup remoteGroup, AddressableAssetSettings settings)
    {
        try
        {
            var bundledSchema = remoteGroup.GetSchema<BundledAssetGroupSchema>();
            if (bundledSchema != null)
            {
                // 设置构建和加载路径
                bundledSchema.BuildPath.SetVariableByName(settings, "RemoteBuildPath");
                bundledSchema.LoadPath.SetVariableByName(settings, "RemoteLoadPath");
                
                // 配置远程加载相关设置
                bundledSchema.UseAssetBundleCache = true;
                bundledSchema.UseAssetBundleCrc = true;
                bundledSchema.UseUnityWebRequestForLocalBundles = false;
                bundledSchema.Timeout = 30; // 30秒超时
                bundledSchema.RetryCount = 3; // 重试3次
                
                Debug.Log("⚙️ Configured Remote group schema successfully");
            }
            else
            {
                Debug.LogWarning("⚠️ BundledAssetGroupSchema not found in Remote group");
            }
            
            // 配置ContentUpdateGroupSchema
            var contentUpdateSchema = remoteGroup.GetSchema<ContentUpdateGroupSchema>();
            if (contentUpdateSchema != null)
            {
                contentUpdateSchema.StaticContent = false; // 允许内容更新
                Debug.Log("⚙️ Configured ContentUpdateGroupSchema");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error configuring group schema: {e.Message}");
        }
    }
    
    [MenuItem("Addressables/Fixed/Build Remote Assets")]
    public static void BuildRemoteAssets()
    {
        Debug.Log("🔨 Building Addressables for remote deployment...");
        
        try
        {
            // 清理之前的构建
            AddressableAssetSettings.CleanPlayerContent();
            Debug.Log("🧹 Cleaned previous build");
            
            // 构建所有Addressables
            AddressableAssetSettings.BuildPlayerContent();
            Debug.Log("✅ Remote assets build completed!");
            
            // 检查构建结果
            string buildPath = Path.Combine(Directory.GetCurrentDirectory(), "ServerData");
            if (Directory.Exists(buildPath))
            {
                var files = Directory.GetFiles(buildPath, "*", SearchOption.AllDirectories);
                Debug.Log($"📊 Build statistics: {files.Length} files generated");
                
                EditorUtility.RevealInFinder(buildPath);
                Debug.Log($"📁 Build files location: {buildPath}");
                Debug.Log($"📋 Ready for deployment to GitHub Pages");
            }
            else
            {
                Debug.LogError("❌ Build folder not found!");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Build failed: {e.Message}");
        }
    }
    
    [MenuItem("Addressables/Fixed/Deploy to GitHub")]
    public static void DeployToGitHub()
    {
        string sourcePath = Path.Combine(Directory.GetCurrentDirectory(), "ServerData");
        
        if (!Directory.Exists(sourcePath))
        {
            Debug.LogError("❌ Build files not found! Please build addressables first.");
            Debug.LogError("   Use: Addressables/Fixed > Build Remote Assets");
            return;
        }
        
        string gitRepoPath = EditorUtility.OpenFolderPanel("Select GitHub Repository Folder", "", "");
        
        if (string.IsNullOrEmpty(gitRepoPath))
        {
            Debug.LogError("❌ No folder selected!");
            return;
        }
        
        string destPath = Path.Combine(gitRepoPath, "docs");
        
        try
        {
            // 清理目标文件夹
            if (Directory.Exists(destPath))
            {
                Directory.Delete(destPath, true);
                Debug.Log("🧹 Cleaned existing deployment folder");
            }
            
            // 复制文件
            CopyDirectory(sourcePath, destPath);
            
            // 创建必要的配置文件
            CreateDeploymentFiles(destPath);
            
            Debug.Log($"✅ Files deployed to: {destPath}");
            Debug.Log($"📋 Next steps:");
            Debug.Log($"   1. Commit changes: git add . && git commit -m 'Update addressables'");
            Debug.Log($"   2. Push to GitHub: git push origin main");
            Debug.Log($"   3. Enable GitHub Pages in repository settings");
            Debug.Log($"   4. Test loading in Unity");
            
            EditorUtility.RevealInFinder(destPath);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Deployment failed: {e.Message}");
        }
    }
    
    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        
        int fileCount = 0;
        foreach (string file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(sourceDir, file);
            string destFile = Path.Combine(destDir, relativePath);
            
            Directory.CreateDirectory(Path.GetDirectoryName(destFile));
            File.Copy(file, destFile, true);
            fileCount++;
        }
        
        Debug.Log($"📁 Copied {fileCount} files from {sourceDir} to {destDir}");
    }
    
    private static void CreateDeploymentFiles(string deployPath)
    {
        try
        {
            // 创建 .nojekyll 文件（防止GitHub Pages使用Jekyll处理）
            File.WriteAllText(Path.Combine(deployPath, ".nojekyll"), "");
            
            // 创建 index.html
            string indexContent = GenerateIndexHtml();
            File.WriteAllText(Path.Combine(deployPath, "index.html"), indexContent);
            
            // 创建 README.md
            string readmeContent = GenerateReadme();
            File.WriteAllText(Path.Combine(deployPath, "README.md"), readmeContent);
            
            Debug.Log("📄 Created deployment configuration files");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to create deployment files: {e.Message}");
        }
    }
    
    private static string GenerateIndexHtml()
    {
        return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Unity Addressables CDN - {REPO_NAME}</title>
    <style>
        body {{ 
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; 
            max-width: 800px; 
            margin: 40px auto; 
            padding: 20px;
            background-color: #f5f5f5;
        }}
        .container {{ 
            background: white; 
            padding: 30px; 
            border-radius: 10px; 
            box-shadow: 0 2px 10px rgba(0,0,0,0.1);
        }}
        .status {{ 
            background: #e8f5e8; 
            border: 1px solid #4caf50; 
            padding: 15px; 
            border-radius: 5px; 
            margin: 20px 0;
        }}
        .platform {{ 
            margin: 20px 0; 
            padding: 15px; 
            border: 2px solid #e1e1e1; 
            border-radius: 8px;
        }}
        a {{ 
            display: inline-block; 
            margin: 8px 12px 8px 0; 
            padding: 8px 12px;
            background: #007acc;
            color: white;
            text-decoration: none;
            border-radius: 4px;
        }}
        a:hover {{ background: #005999; }}
        .info {{ color: #666; font-size: 14px; }}
        code {{ background: #f0f0f0; padding: 2px 4px; border-radius: 3px; }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>🎮 Unity Addressables CDN</h1>
        <div class=""status"">
            <h3>✅ CDN Status: Active</h3>
            <p>Remote assets for <strong>{REPO_NAME}</strong></p>
            <p class=""info"">Last updated: {System.DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
        </div>
        
        <div class=""platform"">
            <h3>📱 Available Platforms</h3>
            <a href=""./StandaloneWindows64/"">🖥️ Windows</a>
            <a href=""./Android/"">📱 Android</a>
            <a href=""./iOS/"">🍎 iOS</a>
            <a href=""./WebGL/"">🌐 WebGL</a>
        </div>
        
        <div class=""platform"">
            <h3>ℹ️ Configuration</h3>
            <p><strong>Base URL:</strong> <code>https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/</code></p>
            <p><strong>Load Path:</strong> <code>https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/[BuildTarget]</code></p>
        </div>
    </div>
</body>
</html>";
    }
    
    private static string GenerateReadme()
    {
        return $@"# Unity Addressables CDN

This repository hosts Unity Addressable assets for the {REPO_NAME} project.

## Configuration

- **Repository**: {GITHUB_USERNAME}/{REPO_NAME}
- **GitHub Pages URL**: https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/
- **Unity Remote Load Path**: https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/[BuildTarget]

## Supported Platforms

- Windows (StandaloneWindows64)
- Android
- iOS  
- WebGL

## Usage

Configure your Unity Addressables settings with the Remote Load Path above.

Last Updated: {System.DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
";
    }
    
    [MenuItem("Addressables/Fixed/Validate Configuration")]
    public static void ValidateConfiguration()
    {
        Debug.Log("🔍 Validating Addressables remote configuration...");
        
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("❌ Addressables Settings not found!");
            return;
        }
        
        bool isValid = true;
        
        // 检查GitHub配置
        if (GITHUB_USERNAME == "YOUR_GITHUB_USERNAME")
        {
            Debug.LogError("❌ GitHub username not configured");
            isValid = false;
        }
        else
        {
            Debug.Log($"✅ GitHub username: {GITHUB_USERNAME}");
        }
        
        // 检查Remote Group
        var remoteGroup = settings.FindGroup("Remote");
        if (remoteGroup == null)
        {
            Debug.LogWarning("⚠️ No 'Remote' group found");
            isValid = false;
        }
        else
        {
            Debug.Log($"✅ Remote group found with {remoteGroup.entries.Count} assets");
        }
        
        // 检查路径配置
        var profileSettings = settings.profileSettings;
        string profileId = profileSettings.GetProfileId("Default");
        
        if (!string.IsNullOrEmpty(profileId))
        {
            string remotePath = profileSettings.GetValueByName(profileId, "RemoteLoadPath");
            if (string.IsNullOrEmpty(remotePath) || remotePath.Contains("YOUR_GITHUB_USERNAME"))
            {
                Debug.LogError("❌ RemoteLoadPath not configured properly");
                isValid = false;
            }
            else
            {
                Debug.Log($"✅ RemoteLoadPath: {remotePath}");
            }
        }
        
        if (isValid)
        {
            Debug.Log("🎉 Configuration validation passed!");
        }
        else
        {
            Debug.LogWarning("⚠️ Configuration has issues. Please fix them before building.");
        }
    }
    
    [MenuItem("Addressables/Fixed/Open Settings")]
    public static void OpenSettings()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings != null)
        {
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }
        else
        {
            Debug.LogError("❌ Addressables Settings not found!");
        }
    }
}
