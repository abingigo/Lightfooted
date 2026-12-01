using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class VictoryConfetti : MonoBehaviour
{
        void Start()
            {
            AudioSource wowAudio = gameObject.AddComponent<AudioSource>();
            wowAudio.playOnAwake = false;
            wowAudio.volume = 0.4f;
            AudioClip wowSound = Resources.Load<AudioClip>("anime-wow-sound-effect");
            Debug.Log("WOW sound loaded: " + (wowSound != null));
            wowAudio.PlayOneShot(wowSound);

        Canvas.ForceUpdateCanvases();
        RectTransform panel = GetComponent<RectTransform>();
        for (int i = 0; i < 60; i++)
        {
            GameObject paper = new GameObject("Paper", typeof(RectTransform), typeof(Image));
            paper.transform.SetParent(transform, false);

            RectTransform paperRect = paper.GetComponent<RectTransform>();
            paperRect.anchorMin = paperRect.anchorMax = new Vector2(0.5f, 0.5f);
            paperRect.sizeDelta = new Vector2(Random.Range(4f, 8f), Random.Range(8f, 14f));

            bool left = i % 2 == 0;
            float x = panel.rect.width * 0.45f;
            if (left) x = -x;
            paperRect.anchoredPosition = new Vector2(x, -panel.rect.height * 0.35f);
            paperRect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            Image paperImage = paper.GetComponent<Image>();
            paperImage.color = Color.HSVToRGB(Random.value, 0.65f, 1f);
            paperImage.raycastTarget = false;

            float speedX = Random.Range(120f, 300f);
            if (!left) speedX = -speedX;

            Vector2 speed = new Vector2(speedX, Random.Range(400f, 650f));
            StartCoroutine(MovePaper(paperRect, paperImage, speed));
        }
    }

    IEnumerator MovePaper(RectTransform paper, Image paperImage, Vector2 speed)
    {
        float spin = Random.Range(-360f, 360f);
        Color color = paperImage.color;

        for (float time = 0f; time < 3f; time += Time.unscaledDeltaTime)
        {
            float dt = Time.unscaledDeltaTime;

            speed.y-= 500f * dt;
            paper.anchoredPosition += speed * dt;
            paper.Rotate(0f, 0f, spin * dt);

            if (time > 2f)
            {
                color.a = 3f - time;
                paperImage.color = color;
            }

            yield return null;
        }

        Destroy(paper.gameObject);
    }
}