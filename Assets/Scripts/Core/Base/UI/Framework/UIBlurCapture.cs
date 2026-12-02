using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

public static class UIBlurCapture
{
    public static async UniTask<RenderTexture> CaptureAsync(
        MonoBehaviour runner,
        Material blurMaterial,
        int downsample = 2,
        int iterations = 3,
        float radius = 1.5f)
    {
        if (runner == null)
        {
            throw new ArgumentNullException(nameof(runner));
        }

        if (blurMaterial == null ||
            blurMaterial.shader == null ||
            !blurMaterial.shader.isSupported ||
            blurMaterial.passCount < 2)
        {
            throw new InvalidOperationException("请配置有效的 UI Blur 材质。");
        }

        var cancellationToken = runner.GetCancellationTokenOnDestroy();

        await UniTask.WaitForEndOfFrame(
            runner,
            cancellationToken,
            cancelImmediately: true);

        cancellationToken.ThrowIfCancellationRequested();

        RenderTexture screenshot = null;
        RenderTexture result = null;
        RenderTexture ping = null;
        Material material = null;

        var previousActive = RenderTexture.active;

        try
        {
            int width = Mathf.Max(1, Screen.width);
            int height = Mathf.Max(1, Screen.height);

            downsample = Mathf.Clamp(downsample, 1, 4);
            iterations = Mathf.Clamp(iterations, 1, 8);
            radius = Mathf.Max(0.1f, radius);

            int blurWidth = Mathf.Max(1, width / downsample);
            int blurHeight = Mathf.Max(1, height / downsample);

            screenshot = CreateTexture(width, height, "UI Screenshot");
            result = CreateTexture(blurWidth, blurHeight, "UI Blur Result");
            ping = CreateTexture(blurWidth, blurHeight, "UI Blur Ping");

            material = new Material(blurMaterial)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            material.SetFloat("_Radius", radius);

            ScreenCapture.CaptureScreenshotIntoRenderTexture(screenshot);
            Graphics.Blit(screenshot, result);

            for (int i = 0; i < iterations; i++)
            {
                Graphics.Blit(result, ping, material, 0);
                Graphics.Blit(ping, result, material, 1);
            }

            var output = result;
            result = null;
            return output;
        }
        finally
        {
            RenderTexture.active = previousActive;

            Release(screenshot);
            Release(ping);
            Release(result);

            if (material != null)
            {
                Object.Destroy(material);
            }
        }
    }

    public static void Release(RenderTexture texture)
    {
        if (texture == null)
        {
            return;
        }

        texture.Release();
        Object.Destroy(texture);
    }

    private static RenderTexture CreateTexture(int width, int height, string textureName)
    {
        var texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
        {
            name = textureName,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            antiAliasing = 1,
            useMipMap = false,
            autoGenerateMips = false
        };

        if (!texture.Create())
        {
            Object.Destroy(texture);
            throw new InvalidOperationException($"创建 {textureName} 失败。");
        }

        return texture;
    }
}
