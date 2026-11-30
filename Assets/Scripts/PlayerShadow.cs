using System.Collections;
using UnityEngine;

public class PlayerShadow : MonoBehaviour
{
    public SpriteRenderer playerSprite;
    public float shadowGap = 0.03f;
    public float shadowTime = 0.2f;

     PlayerController player;
    float nextShadow;

    void Awake()
    {
        player = GetComponent<PlayerController>();
    }

    void LateUpdate()
    {
        if ((!player.isDashing && player.IsGrounded) || Time.timeScale == 0f)

        {
            nextShadow = 0f;
            return;
        }

        if (Time.time >= nextShadow)
        {
            MakeShadow();
            nextShadow = Time.time + shadowGap;
        }
    }

    void MakeShadow()
    {
        GameObject shadow = new GameObject("Shadow");
        shadow.layer = playerSprite.gameObject.layer;
        shadow.transform.position = playerSprite.transform.position;
        shadow.transform.rotation = playerSprite.transform.rotation;
        shadow.transform.localScale = playerSprite.transform.lossyScale;

        SpriteRenderer shadowSprite = shadow.AddComponent<SpriteRenderer>();
        shadowSprite.sprite = playerSprite.sprite;
        shadowSprite.sharedMaterial = playerSprite.sharedMaterial;
        shadowSprite.flipX = playerSprite.flipX;
        shadowSprite.flipY = playerSprite.flipY;
        shadowSprite.sortingLayerID = playerSprite.sortingLayerID;
        shadowSprite.sortingOrder = playerSprite.sortingOrder - 1;

        Color color = playerSprite.color;
        color.a = 0.4f;
        shadowSprite.color = color;

        StartCoroutine(FadeShadow(shadowSprite));
    }

    IEnumerator FadeShadow(SpriteRenderer shadowSprite)
    {
        Color color = shadowSprite.color;

        for (float time = 0f; time < shadowTime; time += Time.deltaTime)
        {
            color.a = 0.4f * (1f - time / shadowTime);

            
            shadowSprite.color = color;
            yield return null;
        }

        Destroy(shadowSprite.gameObject);
    }
}