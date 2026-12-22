using UnityEngine;
using UnityEngine.UI;

// 누를 때 정한 효과음을 내는 버튼
[RequireComponent(typeof(Button))]
public sealed class ButtonSound : MonoBehaviour
{
    [SerializeField] private Sound _sound;

    private void OnEnable()
    {
        GetComponent<Button>().onClick.AddListener(Play);
    }

    private void OnDisable()
    {
        GetComponent<Button>().onClick.RemoveListener(Play);
    }

    private void Play()
    {
        SoundPlayer.Play(_sound);
    }
}
