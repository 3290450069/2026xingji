using System.IO;
using UnityEngine;

public static class AssetBundleBGMLoader
{
    private static AssetBundle audioBundle;
    private static AudioClip cachedClip;
    private static GameObject bgmGo;
    private static AudioSource source;

    private static AudioClip GetClip()
    {
        if (cachedClip != null)
            return cachedClip;

        string bundlePath = Path.Combine(Application.streamingAssetsPath, "audio");
        if (!File.Exists(bundlePath))
        {
            Debug.LogError("[BGM] 未找到 StreamingAssets/audio，请先打包并复制 AB");
            return null;
        }

        if (audioBundle == null)
            audioBundle = AssetBundle.LoadFromFile(bundlePath);

        if (audioBundle == null)
        {
            Debug.LogError("[BGM] audio 包加载失败");
            return null;
        }

        cachedClip = audioBundle.LoadAsset<AudioClip>("BGM");
        if (cachedClip == null)
            Debug.LogError("[BGM] 包内找不到 AudioClip：BGM");

        return cachedClip;
    }

    public static void PlayBGM()
    {
        AudioClip clip = GetClip();
        if (clip == null)
            return;

        if (source == null)
        {
            bgmGo = new GameObject("BGMManager");
            Object.DontDestroyOnLoad(bgmGo);
            source = bgmGo.AddComponent<AudioSource>();
            source.loop = true;
            source.volume = 0.5f;
            source.playOnAwake = false;
        }

        if (source.isPlaying && source.clip == clip)
            return;

        source.clip = clip;
        source.Play();
        Debug.Log("[BGM] 已从 AssetBundle 播放");
    }

    public static void StopBGM()
    {
        if (source != null)
            source.Stop();
    }

    public static void SetVolume(float volume)
    {
        if (source != null)
            source.volume = volume;
    }
}