using UnityEngine;

/// <summary>
/// 在尚未配置正式 Sprite 时生成一个临时像素猫，便于验证移动。
/// 一旦 SpriteRenderer 已有 Sprite，本组件不会覆盖正式美术。
/// </summary>
[DisallowMultipleComponent]
public sealed class CatPlaceholderView : MonoBehaviour
{
    [SerializeField] private Color placeholderColor = new Color(1f, 0.65f, 0.25f, 1f);
    [SerializeField, Min(1f)] private float pixelsPerUnit = 8f;
    [SerializeField] private int sortingOrder = 10;

    private Texture2D generatedTexture;
    private Sprite generatedSprite;

    private void Awake()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        if (spriteRenderer.sprite != null)
        {
            return;
        }

        generatedTexture = CreatePlaceholderTexture();
        generatedSprite = Sprite.Create(
            generatedTexture,
            new Rect(0f, 0f, generatedTexture.width, generatedTexture.height),
            new Vector2(0.5f, 0f),
            Mathf.Max(1f, pixelsPerUnit));
        generatedSprite.name = "运行时测试猫";

        spriteRenderer.sprite = generatedSprite;
        spriteRenderer.color = placeholderColor;
        spriteRenderer.sortingOrder = sortingOrder;
    }

    private static Texture2D CreatePlaceholderTexture()
    {
        const int width = 16;
        const int height = 12;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "运行时测试猫纹理",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float bodyX = (x - 6.5f) / 6f;
                float bodyY = (y - 4f) / 3.5f;
                bool isBody = bodyX * bodyX + bodyY * bodyY <= 1f;

                float headX = x - 11f;
                float headY = y - 7f;
                bool isHead = headX * headX + headY * headY <= 10f;

                bool isLeftEar = y >= 9 && x >= 8 && x <= 10 && y - 9 >= Mathf.Abs(x - 9);
                bool isRightEar = y >= 9 && x >= 12 && x <= 14 && y - 9 >= Mathf.Abs(x - 13);
                bool isTail = x <= 3 && y >= 5 && y <= 7 && x + y >= 7;

                pixels[y * width + x] =
                    isBody || isHead || isLeftEar || isRightEar || isTail
                        ? Color.white
                        : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);
        return texture;
    }

    private void OnDestroy()
    {
        if (generatedSprite != null)
        {
            Destroy(generatedSprite);
        }

        if (generatedTexture != null)
        {
            Destroy(generatedTexture);
        }
    }
}
