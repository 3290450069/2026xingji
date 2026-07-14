using System.Collections;
using System.IO;
using UnityEngine;
using XLua;
using UnityEngine.Networking;

public class HotFixManager : MonoBehaviour
{
    private LuaEnv luaEnv;
    private bool luaLoaded = false;
    private bool _disposed = false;
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        StartCoroutine(InitLua());
    }

    private void Update()
    {
        luaEnv?.Tick();
    }

    private IEnumerator InitLua()
    {
        // 1. 先下载热更脚本
        yield return LoadFromWeb();

        // 2. 再初始化 Lua
        luaEnv = new LuaEnv();
        luaEnv.AddLoader((ref string filePath) =>
        {
           
            string path = @"D:\HotFix\" + filePath + ".lua.txt";

            if (!File.Exists(path))
            {
                return null; 
            }

            return System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(path));
        });

        luaEnv.DoString("require'shoot'");
        luaLoaded = true;
    }
    private void OnApplicationQuit()
    {
        DisposeLuaEnv();
    }
    private void OnDestroy()
    {
        DisposeLuaEnv();
    }
    private void DisposeLuaEnv()
    {
        if (_disposed || luaEnv == null) return;
        _disposed = true;
        try
        {
            // 先撤销热更，再释放 LuaEnv
            luaEnv.DoString("Cleanup()");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Lua Cleanup 失败: " + e.Message);
        }
        luaEnv.Dispose();
        luaEnv = null;
    }

private IEnumerator LoadFromWeb()
    {
        string url = "http://localhost/AssetBundles/Shoot.lua.txt";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("下载 Lua 失败: " + request.error);
                yield break;
            }
            Directory.CreateDirectory(@"D:\HotFix");
            File.WriteAllText(@"D:\HotFix\shoot.lua.txt", request.downloadHandler.text);
        }
    }
}