using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonChange : MonoBehaviour
{
    [SerializeField] private Sprite firstSprite;
    [SerializeField] private Sprite secondSprite;

    private Button _button;
    private bool _isSecondActive = false;

    private void Awake()
    {
        _button = GetComponent<Button>();
        // Сразу ставим первую картинку при старте
        if (firstSprite != null)
            _button.image.sprite = firstSprite;
    }

    public void ToggleSprite()
    {
        _isSecondActive = !_isSecondActive; // Меняем состояние на противоположное
        _button.image.sprite = _isSecondActive ? secondSprite : firstSprite;
    }
}
