using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;

public class RemoteAssetLoader : MonoBehaviour
{
    [Header("GitHub Pages Settings")]
    [SerializeField] private string githubUsername = "YOUR_GITHUB_USERNAME";
    [SerializeField] private string repoName = "AddressableTest";
    [SerializeField] private Text statusText;
    [SerializeField] private Slider downloadProgress;
    
    [Header("Test Assets")]
    [SerializeField] private string[] testAssetKeys = {"Cube1", "Cube2", "Cube3"};
    [SerializeField] private string testLabel = "RemoteAssets";
    
    [Header("UI Buttons")]
    [SerializeField] private Button btnTestConnection;
    [SerializeField] private Button btnCheckUpdates;
    [SerializeField] private Button btnLoadAssets;
    [SerializeField] private Button btnClearAll;
    
    private string RemoteURL => $"https://{githubUsername}.github.io/{repoName}";
    private List<AsyncOperationHandle> loadedHandles = new List<AsyncOperationHandle>();
    private List<GameObject> spawnedObjects = new List<GameObject>();
    
    private void Start()
    {
        SetupUI();
        InitializeRemoteLoading();
    }
    
    private void SetupUI()
    {
        if (btnTestConnection != null)
            btnTestConnection.onClick.AddListener(TestRemoteConnection);
        if (btnCheckUpdates != null)
            btnCheckUpdates.onClick.AddListener(CheckForUpdates);
        if (btnLoadAssets != null)
            btnLoadAssets.onClick.AddListener(LoadRemoteAssets);
        if (btnClearAll != null)
            btnClearAll.onClick.AddListener(ClearAllAssets);
            
        if (downloadProgress != null)
            downloadProgress.gameObject.SetActive(false);
    }
    
    private async void InitializeRemoteLoading()
    {
        UpdateStatus("🚀 正在初始化远程资源加载系统...");
        
        try
        {
            // 初始化Addressables系统
            var initHandle = Addressables.InitializeAsync();
            await initHandle.Task;
            
            UpdateStatus("✅ Addressables系统初始化完成");
            
            // 自动检查远程更新
            await CheckRemoteUpdates();
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 初始化失败: {e.Message}");
            Debug.LogError($"Initialization failed: {e.Message}");
        }
    }
    
    // 测试远程连接
    public void TestRemoteConnection()
    {
        StartCoroutine(TestConnectionCoroutine());
    }
    
    private IEnumerator TestConnectionCoroutine()
    {
        UpdateStatus("🔗 正在测试远程连接...");
        
        string testURL = $"{RemoteURL}/StandaloneWindows64/";
        Debug.Log($"Testing remote URL: {testURL}");
        
        using (UnityWebRequest request = UnityWebRequest.Get(testURL))
        {
            request.timeout = 10; // 10秒超时
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                UpdateStatus($"✅ 远程连接成功！\n📡 {RemoteURL}");
                Debug.Log("Remote connection successful!");
            }
            else
            {
                UpdateStatus($"❌ 远程连接失败: {request.error}\n🌐 检查URL: {RemoteURL}");
                Debug.LogError($"Remote connection failed: {request.error}");
                
                // 显示详细错误信息
                Debug.LogError($"Response Code: {request.responseCode}");
                Debug.LogError($"URL: {testURL}");
            }
        }
    }
    
    // 检查远程更新
    public async void CheckForUpdates()
    {
        await CheckRemoteUpdates();
    }
    
    private async System.Threading.Tasks.Task CheckRemoteUpdates()
    {
        UpdateStatus("📋 正在检查远程目录更新...");
        
        try
        {
            var checkHandle = Addressables.CheckForCatalogUpdates();
            var catalogsToUpdate = await checkHandle.Task;
            
            if (catalogsToUpdate.Count > 0)
            {
                UpdateStatus($"📦 发现 {catalogsToUpdate.Count} 个目录更新，正在下载...");
                
                if (downloadProgress != null)
                {
                    downloadProgress.gameObject.SetActive(true);
                    downloadProgress.value = 0;
                }
                
                var updateHandle = Addressables.UpdateCatalogs(catalogsToUpdate);
                
                // 监控更新进度
                while (!updateHandle.IsDone)
                {
                    if (downloadProgress != null)
                        downloadProgress.value = updateHandle.PercentComplete;
                    await System.Threading.Tasks.Task.Yield();
                }
                
                if (downloadProgress != null)
                {
                    downloadProgress.value = 1f;
                    downloadProgress.gameObject.SetActive(false);
                }
                
                UpdateStatus("✅ 远程目录更新完成！");
                Addressables.Release(updateHandle);
            }
            else
            {
                UpdateStatus("ℹ️ 远程目录已是最新版本");
            }
            
            Addressables.Release(checkHandle);
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 目录更新失败: {e.Message}");
            Debug.LogError($"Catalog update failed: {e.Message}");
            
            if (downloadProgress != null)
                downloadProgress.gameObject.SetActive(false);
        }
    }
    
    // 加载远程资源
    public async void LoadRemoteAssets()
    {
        UpdateStatus("⬇️ 正在加载远程资源...");
        
        if (downloadProgress != null)
        {
            downloadProgress.gameObject.SetActive(true);
            downloadProgress.value = 0;
        }
        
        try
        {
            int totalAssets = testAssetKeys.Length;
            int loadedCount = 0;
            
            foreach (string assetKey in testAssetKeys)
            {
                await LoadSingleRemoteAsset(assetKey);
                loadedCount++;
                
                if (downloadProgress != null)
                    downloadProgress.value = (float)loadedCount / totalAssets;
            }
            
            UpdateStatus($"✅ 成功加载 {loadedCount} 个远程资源！");
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 远程资源加载失败: {e.Message}");
        }
        finally
        {
            if (downloadProgress != null)
                downloadProgress.gameObject.SetActive(false);
        }
    }
    
    private async System.Threading.Tasks.Task LoadSingleRemoteAsset(string assetKey)
    {
        try
        {
            Debug.Log($"Loading remote asset: {assetKey}");
            
            var handle = Addressables.LoadAssetAsync<GameObject>(assetKey);
            loadedHandles.Add(handle);
            
            GameObject prefab = await handle.Task;
            
            if (prefab != null)
            {
                // 实例化对象
                GameObject instance = Instantiate(prefab);
                spawnedObjects.Add(instance);
                
                // 设置随机位置
                instance.transform.position = new Vector3(
                    Random.Range(-8f, 8f), 
                    0, 
                    Random.Range(-8f, 8f)
                );
                
                // 添加标识
                instance.name = $"{assetKey}_Remote";
                
                Debug.Log($"✅ Successfully loaded remote asset: {assetKey}");
            }
            else
            {
                Debug.LogError($"❌ Remote asset is null: {assetKey}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to load remote asset {assetKey}: {e.Message}");
        }
    }
    
    // 按标签加载远程资源
    public async void LoadRemoteAssetsByLabel()
    {
        UpdateStatus($"🏷️ 正在按标签加载远程资源: {testLabel}");
        
        try
        {
            var handle = Addressables.LoadAssetsAsync<GameObject>(testLabel, null);
            loadedHandles.Add(handle);
            
            var gameObjects = await handle.Task;
            
            UpdateStatus($"✅ 成功按标签加载 {gameObjects.Count} 个远程资源");
            
            foreach (GameObject obj in gameObjects)
            {
                GameObject instance = Instantiate(obj);
                spawnedObjects.Add(instance);
                
                instance.transform.position = new Vector3(
                    Random.Range(-8f, 8f), 
                    0, 
                    Random.Range(-8f, 8f)
                );
                
                instance.name = $"{obj.name}_RemoteByLabel";
            }
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 按标签加载远程资源失败: {e.Message}");
            Debug.LogError($"Failed to load remote assets by label: {e.Message}");
        }
    }
    
    // 清理所有资源
    public void ClearAllAssets()
    {
        // 销毁实例化的对象
        foreach (GameObject obj in spawnedObjects)
        {
            if (obj != null)
                DestroyImmediate(obj);
        }
        spawnedObjects.Clear();
        
        // 释放Addressable资源
        foreach (var handle in loadedHandles)
        {
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
        }
        loadedHandles.Clear();
        
        UpdateStatus("🧹 已清理所有远程资源");
        Debug.Log("All remote assets cleared");
    }
    
    // 获取下载大小
    public async void CheckDownloadSize()
    {
        UpdateStatus("📏 正在检查下载大小...");
        
        try
        {
            long totalSize = 0;
            
            foreach (string assetKey in testAssetKeys)
            {
                var sizeHandle = Addressables.GetDownloadSizeAsync(assetKey);
                long size = await sizeHandle.Task;
                totalSize += size;
                Addressables.Release(sizeHandle);
            }
            
            if (totalSize > 0)
            {
                float sizeMB = totalSize / (1024f * 1024f);
                UpdateStatus($"📦 需要下载: {sizeMB:F2} MB");
            }
            else
            {
                UpdateStatus("ℹ️ 所有资源已缓存，无需下载");
            }
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 检查下载大小失败: {e.Message}");
        }
    }
    
    private void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log($"[RemoteAssetLoader] {message}");
    }
    
    private void OnDestroy()
    {
        ClearAllAssets();
    }
    
    // 编辑器中的快捷菜单
    [ContextMenu("Test Remote Connection")]
    private void TestConnectionMenu()
    {
        TestRemoteConnection();
    }
    
    [ContextMenu("Clear All Assets")]
    private void ClearAssetsMenu()
    {
        ClearAllAssets();
    }
    
    [ContextMenu("Check Download Size")]
    private void CheckDownloadSizeMenu()
    {
        CheckDownloadSize();
    }
}
