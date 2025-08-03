using UnityEngine;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System.IO;
using System.Linq;

public class AddressableRemoteConfig
{
    // 配置GitHub Pages
    private const string GITHUB_USERNAME = "YOUR_GITHUB_USERNAME"; // 修改为你的GitHub用户名
    private const string REPO_NAME = "AddressableTest"; // 修改为你的仓库名
    
    [MenuItem("Addressables/Setup Remote Loading")]
    public static void SetupRemoteLoading()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("❌ Addressables Settings not found! Please create Addressables settings first.");
            Debug.LogError("   Go to Window > Asset Management > Addressables > Groups");
            return;
        }

        // 配置远程路径
        string remotePath = $"https://{GITHUB_USERNAME}.github.io/{REPO_NAME}";
        ConfigureRemotePaths(settings, remotePath);
        
        // 创建或配置Remote Group
        CreateRemoteGroup(settings);
        
        Debug.Log($"✅ Addressables configured for remote loading");
        Debug.Log($"🌐 Remote URL: {remotePath}");
        Debug.Log($"📋 Next steps:");
        Debug.Log($"   1. Move your assets to the 'Remote' group");
        Debug.Log($"   2. Build addressables: Addressables > Build Remote Assets");
        Debug.Log($"   3. Upload to GitHub: Addressables > Deploy to GitHub");
        
        EditorUtility.SetDirty(settings);
    }
    
    private static void ConfigureRemotePaths(AddressableAssetSettings settings, string remotePath)
    {
        var profileSettings = settings.profileSettings;
        string profileId = profileSettings.GetProfileId("Default");
        
        // 确保RemoteBuildPath和RemoteLoadPath变量存在
        if (!profileSettings.GetVariableNames().Contains("RemoteBuildPath"))
        {
            profileSettings.CreateValue("RemoteBuildPath", "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
        }
        
        if (!profileSettings.GetVariableNames().Contains("RemoteLoadPath"))
        {
            profileSettings.CreateValue("RemoteLoadPath", $"{remotePath}/[BuildTarget]");
        }
        
        // 设置构建路径（本地）
        profileSettings.SetValue(profileId, "RemoteBuildPath", 
            "[UnityEngine.AddressableAssets.Addressables.BuildPath]/[BuildTarget]");
        
        // 设置加载路径（远程GitHub Pages）
        profileSettings.SetValue(profileId, "RemoteLoadPath", 
            $"{remotePath}/[BuildTarget]");
        
        Debug.Log($"📁 Build Path: [BuildPath]/[BuildTarget]");
        Debug.Log($"🌐 Load Path: {remotePath}/[BuildTarget]");
    }
    
    private static AddressableAssetGroup CreateRemoteGroup(AddressableAssetSettings settings)
    {
        // 查找或创建Remote Group
        var remoteGroup = settings.FindGroup("Remote");
        if (remoteGroup == null)
        {
            // 创建新的Remote Group
            var groupTemplate = settings.GetGroupTemplateObject(0);
            if (groupTemplate != null)
            {
                remoteGroup = settings.CreateGroup("Remote", false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            }
            else
            {
                // 如果没有模板，创建基本的Remote Group
                remoteGroup = settings.CreateGroup("Remote", false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            }
            Debug.Log("📦 Created new 'Remote' group");
        }
        
        // 配置Group Schema
        var bundledSchema = remoteGroup.GetSchema<BundledAssetGroupSchema>();
        if (bundledSchema != null)
        {
            bundledSchema.BuildPath.SetVariableByName(settings, "RemoteBuildPath");
            bundledSchema.LoadPath.SetVariableByName(settings, "RemoteLoadPath");
            
            // 启用远程加载相关设置
            bundledSchema.UseAssetBundleCache = true;
            bundledSchema.UseAssetBundleCrc = true;
            bundledSchema.UseUnityWebRequestForLocalBundles = false;
            
            Debug.Log("⚙️ Configured Remote group schema");
        }
        
        return remoteGroup;
    }
    
    [MenuItem("Addressables/Build Remote Assets")]
    public static void BuildRemoteAssets()
    {
        Debug.Log("🔨 Building Addressables for remote deployment...");
        
        // 清理之前的构建
        AddressableAssetSettings.CleanPlayerContent();
        
        // 构建所有Addressables
        AddressableAssetSettings.BuildPlayerContent();
        
        Debug.Log("✅ Remote assets build completed!");
        
        // 显示构建文件夹
        string buildPath = Path.Combine(Directory.GetCurrentDirectory(), "ServerData");
        if (Directory.Exists(buildPath))
        {
            EditorUtility.RevealInFinder(buildPath);
            Debug.Log($"📁 Build files location: {buildPath}");
            Debug.Log($"📋 Ready for deployment to GitHub Pages");
        }
        else
        {
            Debug.LogError("❌ Build folder not found!");
        }
    }
    
    [MenuItem("Addressables/Deploy to GitHub")]
    public static void DeployToGitHub()
    {
        string sourcePath = Path.Combine(Directory.GetCurrentDirectory(), "ServerData");
        
        if (!Directory.Exists(sourcePath))
        {
            Debug.LogError("❌ Build files not found! Please build addressables first.");
            Debug.LogError("   Use: Addressables > Build Remote Assets");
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
        
        foreach (string file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(sourceDir, file);
            string destFile = Path.Combine(destDir, relativePath);
            
            Directory.CreateDirectory(Path.GetDirectoryName(destFile));
            File.Copy(file, destFile, true);
        }
        
        Debug.Log($"📁 Copied all files from {sourceDir} to {destDir}");
    }
    
    private static void CreateDeploymentFiles(string deployPath)
    {
        // 创建 .nojekyll 文件（防止GitHub Pages使用Jekyll处理）
        File.WriteAllText(Path.Combine(deployPath, ".nojekyll"), "");
        
        // 创建 index.html
        string indexContent = GenerateIndexHtml();
        File.WriteAllText(Path.Combine(deployPath, "index.html"), indexContent);
        
        // 创建 CORS 配置说明
        string corsInfo = GenerateCorsInfo();
        File.WriteAllText(Path.Combine(deployPath, "CORS_INFO.txt"), corsInfo);
        
        Debug.Log("📄 Created deployment configuration files");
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
        .platform {{ 
            margin: 20px 0; 
            padding: 15px; 
            border: 2px solid #e1e1e1; 
            border-radius: 8px;
            transition: border-color 0.3s;
        }}
        .platform:hover {{ border-color: #007acc; }}
        .file-list {{ margin-left: 20px; }}
        a {{ 
            display: inline-block; 
            margin: 8px 12px 8px 0; 
            padding: 8px 12px;
            background: #007acc;
            color: white;
            text-decoration: none;
            border-radius: 4px;
            transition: background 0.3s;
        }}
        a:hover {{ background: #005999; }}
        .status {{ 
            background: #e8f5e8; 
            border: 1px solid #4caf50; 
            padding: 15px; 
            border-radius: 5px; 
            margin: 20px 0;
        }}
        .info {{ color: #666; font-size: 14px; }}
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
            <div class=""file-list"">
                <a href=""./StandaloneWindows64/"">🖥️ Windows</a>
                <a href=""./Android/"">📱 Android</a>
                <a href=""./iOS/"">🍎 iOS</a>
                <a href=""./WebGL/"">🌐 WebGL</a>
            </div>
        </div>
        
        <div class=""platform"">
            <h3>🔗 Direct Catalog Access</h3>
            <div class=""file-list"">
                <a href=""./StandaloneWindows64/catalog.json"">Windows Catalog</a>
                <a href=""./Android/catalog.json"">Android Catalog</a>
                <a href=""./iOS/catalog.json"">iOS Catalog</a>
                <a href=""./WebGL/catalog.json"">WebGL Catalog</a>
            </div>
        </div>
        
        <div class=""platform"">
            <h3>ℹ️ Integration Info</h3>
            <p><strong>Base URL:</strong> <code>https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/</code></p>
            <p><strong>Load Path:</strong> <code>https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/[BuildTarget]</code></p>
            <p class=""info"">Configure this URL in your Unity Addressables Remote Load Path</p>
        </div>
        
        <hr style=""margin: 30px 0; border: 1px solid #e1e1e1;"">
        <p class=""info""><small>🛠️ Generated by Unity Addressables Remote Configuration Tool</small></p>
    </div>
</body>
</html>";
    }
    
    private static string GenerateCorsInfo()
    {
        return $@"CORS Configuration for Unity Addressables
==========================================

GitHub Pages automatically provides proper CORS headers for static file hosting.
This allows Unity WebGL builds to load addressable assets without CORS issues.

Configuration Details:
- Repository: {GITHUB_USERNAME}/{REPO_NAME}
- GitHub Pages URL: https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/
- CORS Policy: Automatically handled by GitHub Pages
- Content-Type: Automatically detected based on file extensions

Unity Settings:
- Remote Load Path: https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/[BuildTarget]
- Build Target Support: All platforms (Windows, Android, iOS, WebGL)

Test URLs:
- Catalog: https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/StandaloneWindows64/catalog.json
- Assets: https://{GITHUB_USERNAME}.github.io/{REPO_NAME}/StandaloneWindows64/[bundle_name]

Notes:
- GitHub Pages has a 100GB bandwidth limit per month (free tier)
- Individual files should not exceed 100MB
- HTTPS is enforced by GitHub Pages
- CDN caching is automatically enabled for better performance

Last Updated: {System.DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
";
    }
    
    [MenuItem("Addressables/Open Remote Settings")]
    public static void OpenRemoteSettings()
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
    
    [MenuItem("Addressables/Validate Remote Configuration")]
    public static void ValidateRemoteConfiguration()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("❌ Addressables Settings not found!");
            return;
        }
        
        Debug.Log("🔍 Validating remote configuration...");
        
        // 检查Remote Group
        var remoteGroup = settings.FindGroup("Remote");
        if (remoteGroup == null)
        {
            Debug.LogWarning("⚠️ No 'Remote' group found. Create one with: Addressables > Setup Remote Loading");
        }
        else
        {
            Debug.Log("✅ Remote group found");
            
            // 检查Group中的资源
            if (remoteGroup.entries.Count == 0)
            {
                Debug.LogWarning("⚠️ Remote group is empty. Add some assets to test remote loading.");
            }
            else
            {
                Debug.Log($"✅ Remote group contains {remoteGroup.entries.Count} assets");
            }
        }
        
        // 检查路径配置
        var profileSettings = settings.profileSettings;
        string profileId = profileSettings.GetProfileId("Default");
        string remotePath = profileSettings.GetValueByName(profileId, "RemoteLoadPath");
        
        if (string.IsNullOrEmpty(remotePath) || remotePath.Contains("YOUR_GITHUB_USERNAME"))
        {
            Debug.LogError("❌ RemoteLoadPath not configured properly!");
            Debug.LogError("   Run: Addressables > Setup Remote Loading");
        }
        else
        {
            Debug.Log($"✅ RemoteLoadPath configured: {remotePath}");
        }
        
        Debug.Log("🔍 Configuration validation complete");
    }
}
