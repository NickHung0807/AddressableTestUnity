using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections.Generic;

public class Manager : MonoBehaviour
{
    [Header("UI Buttons")]
    [SerializeField] Button btnCube1, btnCube2, btnCube3;
    [SerializeField] Button btnUpdateCatalog, btnClearAssets;
    
    [Header("Remote Loading Settings")]
    [SerializeField] string assetName;
    [SerializeField] string labelName;
    [SerializeField] Text statusText;
    
    // 追踪已加载的资源
    private List<AsyncOperationHandle> loadedHandles = new List<AsyncOperationHandle>();
    private List<GameObject> spawnedObjects = new List<GameObject>();

    void Start()
    {
        btnCube1.onClick.AddListener(() => OnButtonClick("Cube1"));
        btnCube2.onClick.AddListener(() => OnButtonClick("Cube2"));
        btnCube3.onClick.AddListener(() => OnButtonClick("Cube3"));
        
        if (btnUpdateCatalog != null)
            btnUpdateCatalog.onClick.AddListener(UpdateRemoteCatalog);
        if (btnClearAssets != null)
            btnClearAssets.onClick.AddListener(ClearAllAssets);
        
        // 初始化Addressables系统
        InitializeAddressables();
    }

    private async void InitializeAddressables()
    {
        UpdateStatus("正在初始化Addressables系统...");
        
        try
        {
            Addressables.InitializeAsync();
            UpdateStatus("Addressables系统初始化完成");
            
            // 自动检查远程目录更新
            await CheckForCatalogUpdates();
        }
        catch (System.Exception e)
        {
            UpdateStatus($"初始化失败: {e.Message}");
        }
    }

    // Update is called once per frame
    void Update()
    {

    }
    void OnButtonClick(string cubeName)
    {
        LoadSingleAsset(cubeName);
        // LoadByLabel(labelName);
    }
    
    // 修复的单个资源加载方法
    async void LoadSingleAsset(string assetName)
    {
        UpdateStatus($"正在加载远程资源: {assetName}");
        
        try
        {
            var handle = Addressables.LoadAssetAsync<GameObject>(assetName);
            loadedHandles.Add(handle); // 追踪handle以便释放
            
            GameObject prefab = await handle.Task;
            
            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab);
                spawnedObjects.Add(instance);
                
                // 随机位置避免重叠
                instance.transform.position = new Vector3(
                    Random.Range(-5f, 5f), 
                    0, 
                    Random.Range(-5f, 5f)
                );
                
                UpdateStatus($"✅ 成功加载远程资源: {assetName}");
                Debug.Log($"Successfully loaded remote asset: {assetName}");
            }
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 加载失败: {assetName} - {e.Message}");
            Debug.LogError($"Failed to load remote asset {assetName}: {e.Message}");
        }
    }
    
    // 修复的标签批量加载方法
    async void LoadByLabel(string labelName)
    {
        UpdateStatus($"正在按标签加载远程资源: {labelName}");
        
        try
        {
            var handle = Addressables.LoadAssetsAsync<GameObject>(labelName, null);
            loadedHandles.Add(handle);
            
            var gameObjects = await handle.Task;
            
            UpdateStatus($"✅ 成功加载 {gameObjects.Count} 个远程资源");
            Debug.Log($"Successfully loaded {gameObjects.Count} remote assets with label: {labelName}");
            
            foreach (GameObject obj in gameObjects)
            {
                GameObject instance = Instantiate(obj);
                spawnedObjects.Add(instance);
                
                instance.transform.position = new Vector3(
                    Random.Range(-5f, 5f), 
                    0, 
                    Random.Range(-5f, 5f)
                );
            }
        }
        catch (System.Exception e)
        {
            UpdateStatus($"❌ 按标签加载失败: {labelName} - {e.Message}");
            Debug.LogError($"Failed to load remote assets by label {labelName}: {e.Message}");
        }
    }
    
    // 检查远程目录更新
    async System.Threading.Tasks.Task CheckForCatalogUpdates()
    {
        UpdateStatus("正在检查远程目录更新...");
        
        try
        {
            var checkHandle = Addressables.CheckForCatalogUpdates();
            var catalogsToUpdate = await checkHandle.Task;
            
            if (catalogsToUpdate.Count > 0)
            {
                UpdateStatus($"发现 {catalogsToUpdate.Count} 个目录更新，正在下载...");
                
                var updateHandle = Addressables.UpdateCatalogs(catalogsToUpdate);
                await updateHandle.Task;
                
                UpdateStatus("✅ 远程目录更新完成");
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
        }
    }
    
    // 手动更新远程目录
    public async void UpdateRemoteCatalog()
    {
        await CheckForCatalogUpdates();
    }
    
    // 清理所有资源
    public void ClearAllAssets()
    {
        // 销毁所有实例化的对象
        foreach (GameObject obj in spawnedObjects)
        {
            if (obj != null)
                DestroyImmediate(obj);
        }
        spawnedObjects.Clear();
        
        // 释放所有Addressable资源
        foreach (var handle in loadedHandles)
        {
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
        }
        loadedHandles.Clear();
        
        UpdateStatus("🧹 已清理所有资源");
        Debug.Log("All assets cleared");
    }
    
    // 更新状态显示
    private void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log($"[Manager] {message}");
    }
    
    private void OnDestroy()
    {
        ClearAllAssets();
    }
}
