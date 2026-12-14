using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class ScreenTransition : MonoBehaviour
{
    [SerializeField] RawImage overlay;

    static readonly int ProgressID = Shader.PropertyToID("_Progress");

    RenderTexture snapshot;
    bool isPlaying;

    void Awake()
    {
        overlay.gameObject.SetActive(false);
    }

    // 今の画面を撮って返す
    public async UniTask<RenderTexture> CaptureAsync()
    {
       await UniTask.WaitForEndOfFrame(this);

        //画面と同じ大きさの RenderTexture を用意する
        if (snapshot == null || snapshot.width != Screen.width ||
        snapshot.height != Screen.height)
        {
            if (snapshot != null) snapshot.Release();
            snapshot = new RenderTexture(Screen.width, Screen.height, 0);
        }

        //今の画面を snapshot に写す
        ScreenCapture.CaptureScreenshotIntoRenderTexture(snapshot);
        return snapshot;
    }

    public async UniTask Play(Material material, float duration,
     Action switchScreen, Action<Material, float> onUpdate = null,
     Texture liveTexture = null)
    {
        if(isPlaying) return;
        isPlaying = true;
        
        Texture source;
        if(liveTexture != null)
        {
            // 毎フレーム描かれている絵をそのまま使う（カメラが描いた絵は上下が正しい）
            source = liveTexture;
            overlay.uvRect = new Rect(0,0,1,1);  
        }
        else
        {
            // 今の画面を1回だけ撮る（DirectX などでは上下逆なので、反転して表示する）
            source = await CaptureAsync();
            overlay.uvRect = SystemInfo.graphicsUVStartsAtTop
              ? new Rect(0, 1, 1, -1)
              : new Rect(0, 0, 1, 1);
        }
        

        // 3. 次の画面に切り替える
        switchScreen();

        // 4. 撮った絵を全面に重ねて、_Progress を 0 → 1 に進める
        Material instance = material != null ? new Material(material) : null;
        overlay.texture = source;
        overlay.material = instance;
        overlay.gameObject.SetActive(true);

        float time = 0;
        while(time < duration)
        {
            float t = time / duration;
            if(instance != null) instance.SetFloat(ProgressID, t);
            onUpdate?.Invoke(instance, t);

            time += Time.unscaledDeltaTime;
            await UniTask.Yield();
        }

  　　　// 最後に必ず 1 にして、終わりの絵を1フレーム見せる   ← 追加
         if(instance != null) instance.SetFloat(ProgressID, 1);
        onUpdate?.Invoke(instance, 1);
        await UniTask.Yield();

        // 5. 重ねた絵を消して片付ける
        overlay.gameObject.SetActive(false);
        overlay.material = null;
        if(instance != null) Destroy(instance);
        isPlaying = false;
    }

    void OnDestroy()
    {
        if(snapshot != null) snapshot.Release();
    }
}
