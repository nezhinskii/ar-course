using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using System;
using System.IO;
using UnityEngine.Rendering;
using System.Threading;
using Unity.Collections;

public class ARPhotoCapture : MonoBehaviour
{
    private Camera arCamera;

    private void Awake()
    {
        arCamera = Camera.main;
    }

    public IEnumerator Capture(Action onComplete = null)
    {
        yield return new WaitForEndOfFrame();
        int width = Screen.width;
        int height = Screen.height;
        RenderTexture rt = new RenderTexture(width, height, 24);
        arCamera.targetTexture = rt;
        var currentRt = RenderTexture.active;
        RenderTexture.active = rt;
        arCamera.Render();
        Texture2D image = new Texture2D(width, height);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        arCamera.targetTexture = null;
        RenderTexture.active = currentRt;
        Destroy(rt);
        byte[] bytes = image.EncodeToPNG();
        Destroy(image);
#if UNITY_ANDROID && !UNITY_EDITOR
        string filename = "AR_Snake_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";
        NativeGallery.SaveImageToGallery(bytes, "AR Snake", filename);
        Debug.Log("Saved: " + filename);
#else
        string filePath = Path.Combine(Application.persistentDataPath, "AR_Snake_Test.png");
        File.WriteAllBytes(filePath, bytes);
        Debug.Log("Saved: " + filePath);
#endif
        yield return new WaitForSeconds(2f);
        onComplete?.Invoke();
    }
}