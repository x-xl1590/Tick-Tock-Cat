using UnityEngine;
using UnityEngine.UI;
using System.Collections;

[RequireComponent(typeof(Image))]
public class SpriteAnimationUI : MonoBehaviour
{
    [SerializeField] private Sprite[] sprites;   // 拖入序列帧
    [SerializeField] private float frameRate = 30f; // 每秒播放帧数
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool loop = true;

    private Image image;
    private int currentIndex;
    private Coroutine playCoroutine;

    private void Awake() => image = GetComponent<Image>();

    private void Start()
    {
        if (playOnStart) Play();
    }

    public void Play()
    {
        if (playCoroutine != null) StopCoroutine(playCoroutine);
        playCoroutine = StartCoroutine(PlayAnimation());
    }

    public void Stop()
    {
        if (playCoroutine != null)
        {
            StopCoroutine(playCoroutine);
            playCoroutine = null;
        }
    }

    private IEnumerator PlayAnimation()
    {
        var wait = new WaitForSeconds(1f / frameRate);
        while (true)
        {
            if (sprites.Length == 0) yield break;
            image.sprite = sprites[currentIndex];
            currentIndex++;
            if (currentIndex >= sprites.Length)
            {
                if (loop) currentIndex = 0;
                else yield break;
            }
            yield return wait;
        }
    }
}