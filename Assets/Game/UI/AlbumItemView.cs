using UnityEngine;
using UnityEngine.UI;
using System.IO;

namespace Game.Album
{
    [DisallowMultipleComponent]
    public class AlbumItemView : MonoBehaviour
    {
        [SerializeField, Tooltip("用于显示照片的 Image 组件")]
        private Image photoImage;

        // 记录动态生成的贴图和精灵，用于后续销毁
        private Texture2D loadedTexture;
        private Sprite generatedSprite;

        /// <summary>
        /// 根据文件路径加载并显示图片
        /// </summary>
        public void Setup(string filePath)
        {
            if (!File.Exists(filePath)) return;

            // 1. 读取硬盘中的图片字节
            byte[] fileData = File.ReadAllBytes(filePath);

            // 2. 加载到 Texture2D
            loadedTexture = new Texture2D(2, 2);
            loadedTexture.LoadImage(fileData);

            // 3. 转换为 UI Sprite
            generatedSprite = Sprite.Create(
                loadedTexture,
                new Rect(0, 0, loadedTexture.width, loadedTexture.height),
                new Vector2(0.5f, 0.5f)
            );

            photoImage.sprite = generatedSprite;
        }

        /// <summary>
        /// 当这个 UI 节点被销毁时，必须手动释放内存
        /// </summary>
        private void OnDestroy()
        {
            if (photoImage != null) photoImage.sprite = null;
            if (generatedSprite != null) Destroy(generatedSprite);
            if (loadedTexture != null) Destroy(loadedTexture);
        }
    }
}