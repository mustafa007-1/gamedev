using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a blurred copy of the last game frame behind the pause menu. UIManager calls
/// Capture at the end of the frame the game pauses in, and Release on resume. If the
/// capture fails, the image stays hidden and the page's dim layer is shown alone.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class PauseBackdrop : MonoBehaviour
{
    [Tooltip("How many times the frame is halved. More is blurrier")]
    [Range(1, 6)]
    public int downsampleSteps = 4;

    private RawImage image;
    private RenderTexture result;

    private RawImage Image
    {
        get
        {
            if (image == null)
            {
                image = GetComponent<RawImage>();
            }
            return image;
        }
    }

    /// <summary>Grabs the screen. Call only at the end of a frame.</summary>
    public void Capture()
    {
        Release();
        Texture2D shot = null;
        try
        {
            shot = ScreenCapture.CaptureScreenshotAsTexture();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("PauseBackdrop: screen capture failed, showing the dim layer only. " + exception.Message);
        }
        if (shot == null)
        {
            return;
        }
        try
        {
            result = Blur(shot);
        }
        finally
        {
            Destroy(shot);
        }
        Image.texture = result;
        Image.enabled = true;
    }

    private RenderTexture Blur(Texture source)
    {
        RenderTexture previousActive = RenderTexture.active;
        int width = source.width;
        int height = source.height;
        Texture input = source;
        RenderTexture current = null;

        for (int i = 0; i < downsampleSteps && width > 8 && height > 8; i++)
        {
            width /= 2;
            height /= 2;
            current = Step(input, current, width, height);
            input = current;
        }
        // Two bilinear steps back up smooth out the blocks of the smallest copy.
        for (int i = 0; i < 2 && current != null && width * 2 <= source.width; i++)
        {
            width *= 2;
            height *= 2;
            current = Step(input, current, width, height);
            input = current;
        }

        var blurred = new RenderTexture(width, height, 0);
        blurred.filterMode = FilterMode.Bilinear;
        Graphics.Blit(input, blurred);
        if (current != null)
        {
            RenderTexture.ReleaseTemporary(current);
        }
        RenderTexture.active = previousActive;
        return blurred;
    }

    private static RenderTexture Step(Texture input, RenderTexture toRelease, int width, int height)
    {
        RenderTexture next = RenderTexture.GetTemporary(width, height, 0);
        next.filterMode = FilterMode.Bilinear;
        Graphics.Blit(input, next);
        if (toRelease != null)
        {
            RenderTexture.ReleaseTemporary(toRelease);
        }
        return next;
    }

    /// <summary>Hides the image and frees the blurred frame.</summary>
    public void Release()
    {
        if (Image != null)
        {
            Image.texture = null;
            Image.enabled = false;
        }
        if (result != null)
        {
            result.Release();
            Destroy(result);
            result = null;
        }
    }

    private void OnDestroy()
    {
        if (result != null)
        {
            result.Release();
            Destroy(result);
            result = null;
        }
    }
}
