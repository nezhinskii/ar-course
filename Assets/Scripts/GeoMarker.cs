using UnityEngine;

[System.Serializable]
public class MarkerData
{
    public double Latitude;
    public double Longitude;
    public string Timestamp;
}

public class GeoMarker : MonoBehaviour
{
    public MarkerData Data;

    private Animator _animator;
    private const string ANIM_STATE_NAME = "PlayAnimation";

    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        if (_animator == null)
        {
            return;
        }
    }

    public void PlayAnimationOnce()
    {
        _animator.Play(ANIM_STATE_NAME, 0, 0f);
    }
}