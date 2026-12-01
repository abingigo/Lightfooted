using UnityEngine;

public sealed class CoinSpin : MonoBehaviour
{
    [Tooltip("Full turns per second around the vertical axis.")]
    [SerializeField] float turnsPerSecond = 0.5f;

    void Update() => transform.Rotate(0f, turnsPerSecond * 360f * Time.deltaTime, 0f, Space.Self);
}
